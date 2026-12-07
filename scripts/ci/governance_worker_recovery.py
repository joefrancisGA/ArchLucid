"""Supervise two real Workers for one browser-admitted run in the runner-owned SQL catalog."""

import json
import os
import signal
import subprocess
import time
import uuid


def recover(*, exchange, sql, application, start_worker, browser, error):
    def wait(label, probe, seconds, worker=None):
        end = time.monotonic() + seconds
        while time.monotonic() < end:
            if browser.poll() is not None or (worker is not None and worker.poll() is not None):
                raise error(f"{label}: browser or Worker exited early")
            result = probe()
            if result:
                return result
            time.sleep(0.3)
        raise error(f"{label} was not observed before its deadline")

    def hard_stop(process):
        if process.poll() is None:
            os.killpg(process.pid, signal.SIGKILL)
        process.wait(timeout=7)

    def observe(query):
        return sql("SET NOCOUNT ON; " + query).strip()

    submitted = exchange / "review-id"
    wait("browser-admitted review", submitted.is_file, 900)
    run_id = str(uuid.UUID(submitted.read_text().strip()))
    predicate = f"RunId = '{run_id}'"
    # The only row in this freshly isolated fixture with this run ID must be
    # pending Authority work, not an inline completion or a previous delivery.
    wait("one pending Authority delivery", lambda: observe(f"""
        SELECT CASE WHEN COUNT(*) = 1 AND COUNT(ProcessedUtc) = 0
          AND COUNT(DeadLetteredUtc) = 0 AND COUNT(LockedUntilUtc) = 0 THEN 1 ELSE 0 END
        FROM dbo.AuthorityPipelineWorkOutbox WHERE {predicate};
    """) == "1", 35)

    trigger = "dbo.E2eRecoveryPauseBeforeGraph"
    # The application tag belongs only to the Workers started by this test.
    # WAITFOR holds the target graph claim transaction without committing it.
    sql(f"""
        CREATE TRIGGER {trigger} ON dbo.AnalysisStageRecovery AFTER INSERT, UPDATE AS
        BEGIN
          SET NOCOUNT ON;
          IF APP_NAME() = N'{application}' AND EXISTS (
            SELECT 1 FROM inserted WHERE {predicate}
              AND Pipeline = N'authority' AND Stage = N'graph' AND State = N'running'
          )
            WAITFOR DELAY '00:01:00';
        END;
    """)
    first = replacement = None
    try:
        first = start_worker("original-worker")
        wait("original Worker waiting in the target graph claim", lambda: observe(f"""
            SELECT COUNT(*) FROM sys.dm_exec_requests r
            INNER JOIN sys.dm_exec_sessions s ON s.session_id = r.session_id
            WHERE s.program_name = N'{application}' AND r.database_id = DB_ID()
              AND r.wait_type = N'WAITFOR';
        """) == "1", 80, first)
        checkpoint = observe(f"""
            SELECT ResultReference FROM dbo.AnalysisStageRecovery WHERE {predicate}
              AND Pipeline = N'authority' AND Stage = N'context_ingestion'
              AND State = N'succeeded' AND Attempts = 1;
        """)
        if not checkpoint or observe(f"SELECT COUNT(*) FROM dbo.GraphSnapshots WHERE {predicate};") != "0":
            raise error("expected a committed ingestion checkpoint and no graph before interruption")
        hard_stop(first)
        if first.returncode != -signal.SIGKILL:
            raise error("the original Worker was not hard-stopped")
        sql(f"DROP TRIGGER {trigger};")
        trigger = None

        sql(f"""
            UPDATE dbo.AuthorityPipelineWorkOutbox SET LockedUntilUtc = SYSUTCDATETIME()
              WHERE {predicate} AND LockedUntilUtc IS NOT NULL
              AND ProcessedUtc IS NULL AND DeadLetteredUtc IS NULL;
            IF @@ROWCOUNT <> 1 THROW 51001, 'Expected one interrupted leased delivery', 1;
        """)
        replacement = start_worker("replacement-worker")
        if replacement.pid == first.pid:
            raise error("the replacement Worker did not have a distinct process ID")
        wait("replacement acknowledgement", lambda: observe(f"""
            SELECT CASE WHEN COUNT(*) = 1 AND COUNT(ProcessedUtc) = 1
              AND COUNT(DeadLetteredUtc) = 0 THEN 1 ELSE 0 END
            FROM dbo.AuthorityPipelineWorkOutbox WHERE {predicate};
        """) == "1", 85, replacement)
        kept = observe(f"""
            SELECT ResultReference FROM dbo.AnalysisStageRecovery WHERE {predicate}
              AND Pipeline = N'authority' AND Stage = N'context_ingestion'
              AND State = N'succeeded' AND Attempts = 1;
        """)
        if kept != checkpoint or observe(f"SELECT COUNT(*) FROM dbo.GraphSnapshots WHERE {predicate};") != "1":
            raise error("replacement did not preserve ingestion and produce exactly one stored graph")
        graph_id = str(uuid.UUID(observe(f"SELECT GraphSnapshotId FROM dbo.GraphSnapshots WHERE {predicate};")))
        receipt = exchange / "replacement.tmp"
        receipt.write_text(json.dumps({"runId": run_id, "graphId": graph_id}))
        receipt.replace(exchange / "replacement.json")
    finally:
        for process in (first, replacement):
            if process is not None:
                hard_stop(process)
        if trigger is not None:
            sql(f"DROP TRIGGER IF EXISTS {trigger};")
