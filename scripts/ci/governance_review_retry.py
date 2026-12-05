"""Verify the persisted consequences of one customer-initiated retry in disposable SQL."""

import json
import time
import uuid


def exercise(*, exchange, sql, application, start_worker, browser, error, finish_process):
    def wait(label, probe, seconds, worker=None):
        end = time.monotonic() + seconds
        while time.monotonic() < end:
            if browser.poll() is not None or (worker is not None and worker.poll() is not None):
                raise error(f"{label}: browser or Worker exited early")
            value = probe()
            if value:
                return value
            time.sleep(0.4)
        raise error(f"{label} was not observed before its deadline")

    def observe(query):
        return sql("SET NOCOUNT ON; " + query).strip()

    def receipt(name, payload):
        pending = exchange / f"{name}.tmp"
        pending.write_text(json.dumps(payload))
        pending.replace(exchange / f"{name}.json")

    submitted = exchange / "review-id"
    wait("browser submitted the review", submitted.is_file, 240)
    run_id = str(uuid.UUID(submitted.read_text().strip()))
    key = f"RunId = '{run_id}'"
    outbox_id = str(uuid.UUID(wait("one unprocessed initial submission", lambda: observe(f"""
        SELECT CASE WHEN COUNT(*) = 1 AND COUNT(ProcessedUtc) = 0
          AND COUNT(DeadLetteredUtc) = 0 AND COUNT(LockedUntilUtc) = 0
          THEN MIN(CONVERT(varchar(36), OutboxId)) ELSE '' END
        FROM dbo.AuthorityPipelineWorkOutbox WHERE {key};
    """), 30)))

    trigger = "dbo.E2eReviewRetryGraphFault"
    sql(f"""
        CREATE TRIGGER {trigger} ON dbo.AnalysisStageRecovery AFTER INSERT, UPDATE AS
        BEGIN
          SET NOCOUNT ON;
          IF APP_NAME() = N'{application}' AND EXISTS (
            SELECT 1 FROM inserted WHERE {key}
              AND Pipeline = N'authority' AND Stage = N'graph' AND State = N'running'
          )
            THROW 51002, 'Disposable E2E graph-stage fault', 1;
        END;
    """)
    worker = None
    try:
        worker = start_worker("fault-worker")
        wait("initial review failed without a seal", lambda: observe(f"""
            SELECT COUNT(*) FROM dbo.Runs r WHERE r.{key}
              AND r.LegacyRunStatus = N'Failed' AND r.GoldenManifestId IS NULL
              AND EXISTS (SELECT 1 FROM dbo.AuthorityPipelineWorkOutbox o
                WHERE o.RunId = r.RunId AND o.OutboxId = '{outbox_id}' AND o.DeadLetteredUtc IS NOT NULL
                  AND o.AttemptCount = 1 AND o.LastAttemptError LIKE N'%Disposable E2E graph-stage fault%');
        """) == "1", 85, worker)
        checkpoint = observe(f"""
            SELECT ResultReference FROM dbo.AnalysisStageRecovery WHERE {key}
              AND Pipeline = N'authority' AND Stage = N'context_ingestion'
              AND State = N'succeeded' AND Attempts = 1;
        """)
        if not checkpoint or observe(f"SELECT COUNT(*) FROM dbo.GoldenManifests WHERE {key};") != "0":
            raise error("the failed review must retain its checkpoint and have no published seal")
        sql(f"DROP TRIGGER {trigger};")
        trigger = None
        receipt("failed", {"runId": run_id})

        try:
            manifest = wait("the original review publishes a seal after browser retry", lambda: observe(f"""
                SELECT CONVERT(varchar(36), GoldenManifestId) FROM dbo.Runs
                WHERE {key} AND GoldenManifestId IS NOT NULL AND RetryCount = 1;
            """), 115, worker)
        except error:
            # State-only diagnosis from the owned catalog. Never publish review payloads or identifiers.
            summary = observe(f"""
                SELECT CONCAT(CASE WHEN ContextSnapshotId IS NULL THEN 0 ELSE 1 END, ':',
                  RetryCount, ':',
                  (SELECT COUNT(*) FROM dbo.GraphSnapshots WHERE {key}), ':',
                  (SELECT COUNT(*) FROM dbo.GoldenManifests WHERE {key}), ':',
                  (SELECT COUNT(*) FROM dbo.AuditEvents WHERE {key} AND EventType = N'Run.RetryRequested'))
                FROM dbo.Runs WHERE {key};
            """)
            print("review-retry SQL context:retries:graphs:seals:retry-audit=" + summary, flush=True)
            raise
        manifest_id = str(uuid.UUID(manifest))
        wait("original outbox delivery processed by the Worker", lambda: observe(f"""
            SELECT CASE WHEN COUNT(*) = 1 AND COUNT(ProcessedUtc) = 1 AND COUNT(DeadLetteredUtc) = 0
                         AND COUNT(CASE WHEN OutboxId = '{outbox_id}' THEN 1 END) = 1 THEN 1 ELSE 0 END
            FROM dbo.AuthorityPipelineWorkOutbox WHERE {key};
        """) == "1", 15, worker)
        kept = observe(f"""
            SELECT ResultReference FROM dbo.AnalysisStageRecovery WHERE {key}
              AND Pipeline = N'authority' AND Stage = N'context_ingestion'
              AND State = N'succeeded' AND Attempts = 1;
        """)
        counts = observe(f"""
            SELECT CONCAT(
              (SELECT COUNT(*) FROM dbo.Runs WHERE ArchitectureRequestId =
                (SELECT ArchitectureRequestId FROM dbo.Runs WHERE {key})), ':',
              (SELECT COUNT(*) FROM dbo.GraphSnapshots WHERE {key}), ':',
              (SELECT COUNT(*) FROM dbo.GoldenManifests WHERE {key}), ':',
              (SELECT COUNT(*) FROM dbo.AuditEvents WHERE {key} AND EventType = N'Run.RetryRequested'));
        """)
        if kept != checkpoint or counts != "1:1:1:1":
            raise error(f"retry did not keep its checkpoint and exactly one review, graph, seal and retry audit ({counts})")
        receipt("recovered", {"runId": run_id, "manifestId": manifest_id})
    finally:
        if worker is not None:
            finish_process(worker)
        if trigger is not None:
            sql(f"DROP TRIGGER IF EXISTS {trigger};")
