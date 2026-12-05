"""Verify the persisted consequences of one customer-initiated retry in disposable SQL."""

import json
import os
import re
import signal
import time
import uuid


def exercise(*, exchange, sql, application, start_worker, browser, error, finish_process,
             scenario="recover", api_application=None, restart_api=None):
    if scenario not in ("recover", "cancel", "publish", "restart"):
        raise ValueError("Unknown review retry scenario")
    if (scenario == "publish" and not api_application) or (scenario == "restart" and restart_api is None):
        raise ValueError("Missing review retry scenario configuration")
    if any(not re.fullmatch(r"[A-Za-z0-9.]{1,100}", label) for label in (application, api_application or application)):
        raise ValueError("Invalid fixture application label")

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

    def held_worker():
        return observe(f"""
            SELECT COUNT(*) FROM sys.dm_exec_requests r JOIN sys.dm_exec_sessions s ON s.session_id = r.session_id
            WHERE s.program_name = N'{application}' AND r.database_id = DB_ID() AND r.wait_type = N'WAITFOR';
        """) == "1"

    def hold(target, predicate):
        nonlocal gate
        sql("CREATE TABLE dbo.E2eReviewRetryGate (GateId int PRIMARY KEY, Released bit NOT NULL); "
            "INSERT dbo.E2eReviewRetryGate VALUES (1, 0);")
        gate = True
        sql(f"""
            CREATE TRIGGER dbo.E2eReviewRetryGateTrigger ON {target} AFTER INSERT, UPDATE AS
            BEGIN
              SET NOCOUNT ON;
              IF APP_NAME() = N'{application}' AND EXISTS (SELECT 1 FROM inserted WHERE {key} AND {predicate})
              BEGIN
                DECLARE @deadline datetime2 = DATEADD(second, 50, SYSUTCDATETIME());
                WHILE EXISTS (SELECT 1 FROM dbo.E2eReviewRetryGate WITH (READCOMMITTEDLOCK)
                              WHERE GateId = 1 AND Released = 0)
                BEGIN
                  IF SYSUTCDATETIME() >= @deadline THROW 51003, 'Disposable retry gate expired', 1;
                  WAITFOR DELAY '00:00:00.200';
                END;
              END;
            END;
        """)

    def release():
        sql("UPDATE dbo.E2eReviewRetryGate SET Released = 1 WHERE GateId = 1;")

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
    gate = False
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
        if scenario == "cancel":
            hold("dbo.AnalysisStageRecovery", "Pipeline = N'authority' AND Stage = N'seal_and_publish' AND State = N'running'")
        elif scenario == "publish":
            # dbo.Runs is a synonym in migrated catalogs. The trigger belongs on the physical review table.
            hold("dbo.Reviews", "LegacyRunStatus = N'Committed' AND GoldenManifestId IS NOT NULL AND RetryCount = 1")
        elif scenario == "restart":
            finish_process(worker)
            worker = None
            hold("dbo.AnalysisStageRecovery", "Pipeline = N'authority' AND Stage = N'graph' AND State = N'running'")
        receipt("failed", {"runId": run_id})

        if scenario == "restart":
            accepted = exchange / "retry-accepted"
            wait("browser received retry acceptance", accepted.is_file, 55)
            if uuid.UUID(accepted.read_text().strip()) != uuid.UUID(run_id):
                raise error("the browser did not accept the original review's retry")
            wait("browser retry was durably admitted", lambda: observe(f"""
                SELECT COUNT(*) FROM dbo.AuthorityPipelineWorkOutbox
                WHERE {key} AND OutboxId = '{outbox_id}' AND ManualRetryGeneration = 1
                  AND ProcessedUtc IS NULL AND DeadLetteredUtc IS NULL AND LockedUntilUtc IS NULL;
            """) == "1", 55)
            restart_api()
            worker = start_worker("interrupted-retry-worker")
            wait("retried delivery was leased before Worker restart", held_worker, 85, worker)
            if observe(f"""
                SELECT COUNT(*) FROM dbo.AuthorityPipelineWorkOutbox
                WHERE {key} AND OutboxId = '{outbox_id}' AND ManualRetryGeneration = 1
                  AND ProcessedUtc IS NULL AND DeadLetteredUtc IS NULL AND LockedUntilUtc > SYSUTCDATETIME();
            """) != "1":
                raise error("the interrupted Worker did not own the original retry delivery")
            first_pid = worker.pid
            os.killpg(first_pid, signal.SIGKILL)
            if worker.wait(timeout=7) != -signal.SIGKILL:
                raise error("the retry Worker was not hard-stopped")
            release()
            # The fixture configures a short lease. Let it expire naturally instead of rewriting the delivery.
            worker = start_worker("replacement-retry-worker")
            if worker.pid == first_pid:
                raise error("the replacement retry Worker did not have a distinct PID")
            receipt("restarted", {"runId": run_id})

        if scenario in ("cancel", "publish"):
            wait("Worker held at the publication boundary", held_worker, 110, worker)
            receipt("at-publication", {"runId": run_id})
            sent = exchange / "cancel-sent"
            wait("browser sent the scoped Cancel request", sent.is_file, 15, worker)
            if uuid.UUID(sent.read_text().strip()) != uuid.UUID(run_id):
                raise error("browser sent Cancel for the wrong review")
            if scenario == "publish":
                wait("cancel is waiting on the Worker publication transaction", lambda: observe(f"""
                    SELECT COUNT(*) FROM sys.dm_exec_requests r
                    JOIN sys.dm_exec_sessions a ON a.session_id = r.session_id
                    JOIN sys.dm_exec_sessions w ON w.session_id = r.blocking_session_id
                    WHERE a.program_name = N'{api_application}' AND w.program_name = N'{application}'
                      AND r.wait_type LIKE N'LCK[_]M[_]%';
                """) == "1", 30, worker)
                release()
            else:
                wait("cancel committed while publication was held", lambda: observe(f"""
                    SELECT COUNT(*) FROM dbo.Runs r JOIN dbo.AuthorityPipelineWorkOutbox o ON o.RunId = r.RunId
                    WHERE r.{key} AND r.LegacyRunStatus = N'Failed' AND r.GoldenManifestId IS NULL
                      AND r.LastFailureReason LIKE N'%user_requested%' AND o.OutboxId = '{outbox_id}'
                      AND o.ManualRetryGeneration = 1 AND o.ProcessedUtc IS NOT NULL;
                """) == "1", 35, worker)
                release()
                wait("the released Worker left the publication stage without publishing", lambda: observe(f"""
                    SELECT COUNT(*) FROM dbo.AnalysisStageRecovery WHERE {key}
                      AND Pipeline = N'authority' AND Stage = N'seal_and_publish' AND State IN (N'retry', N'failed');
                """) == "1", 70, worker)
                if observe(f"""
                    SELECT CONCAT(
                      (SELECT COUNT(*) FROM dbo.GoldenManifests WHERE {key}), ':',
                      (SELECT COUNT(*) FROM dbo.Runs WHERE {key} AND GoldenManifestId IS NULL
                        AND RetryCount = 1 AND LastFailureReason LIKE N'%user_requested%'), ':',
                      (SELECT COUNT(*) FROM dbo.GraphSnapshots WHERE {key}), ':',
                      (SELECT COUNT(*) FROM dbo.AuditEvents WHERE {key} AND EventType = N'Run.RetryRequested'), ':',
                      (SELECT COUNT(*) FROM dbo.AnalysisStageRecovery WHERE {key} AND Pipeline = N'authority'
                        AND Stage = N'context_ingestion' AND State = N'succeeded' AND Attempts = 1
                        AND ResultReference = N'{str(uuid.UUID(checkpoint))}'));
                """) != "0:1:1:1:1":
                    raise error("canceled review did not keep its checkpoint and graph without a seal")
                receipt("canceled", {"runId": run_id})
                return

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
        if gate:
            sql("DROP TRIGGER IF EXISTS dbo.E2eReviewRetryGateTrigger; DROP TABLE IF EXISTS dbo.E2eReviewRetryGate;")
