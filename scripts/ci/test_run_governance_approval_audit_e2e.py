import copy
import json
import signal
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest.mock import patch

import governance_review_retry as review_retry
import run_governance_approval_audit_e2e as runner


def passing_report(case="approval"):
    spec, _, prefix, stages = runner.CASES[case]
    return {"suites": [{"file": spec, "suites": [{"specs": [{"tests": [{
        "status": "expected",
        "results": [{"status": "passed", "stdout": [
            {"text": f"{prefix}: {stage}=passed\n"} for stage in stages
        ]}],
    }]}]}]}]}


class RunnerTests(unittest.TestCase):
    def test_accepts_one_completed_case_and_all_proof_stages(self):
        runner.verify_report(passing_report())

    def test_graph_and_sealed_export_require_their_own_proof(self):
        for case in ("graph-complete", "graph-conflict", "sealed-export"):
            runner.verify_report(passing_report(case), case)
            with self.subTest(case=case), self.assertRaises(runner.SetupError):
                runner.verify_report(passing_report(), case)
        with self.assertRaisesRegex(runner.SetupError, "ordered proof stages"):
            runner.verify_report(passing_report("graph-complete"), "graph-conflict")

    def test_worker_requires_its_own_proof(self):
        runner.verify_report(passing_report("worker"), "worker")
        with self.assertRaises(runner.SetupError):
            runner.verify_report(passing_report(), "worker")

    def test_retry_requires_its_own_browser_proof(self):
        runner.verify_report(passing_report("retry"), "retry")
        with self.assertRaises(runner.SetupError):
            runner.verify_report(passing_report("worker"), "retry")

    def test_retry_scenarios_cannot_substitute_for_each_other(self):
        for case in runner.RETRY_SCENARIOS:
            for reported in runner.RETRY_SCENARIOS:
                with self.subTest(case=case, reported=reported):
                    if reported == case:
                        runner.verify_report(passing_report(reported), case)
                    else:
                        with self.assertRaisesRegex(runner.SetupError, "ordered proof stages"):
                            runner.verify_report(passing_report(reported), case)

    def test_cancel_receipt_requires_no_seal_and_original_checkpoint(self):
        run = "9f400d89-59bf-4a13-90d5-03514a2c4877"
        checkpoint = "670a879b-1c63-4cff-8ff7-b844a9314b43"
        outbox = "b0f64a2b-93c2-47af-92cf-c2040d546057"
        process = type("Process", (), {"poll": lambda self: None})()
        for counts in ("0:1:1:1:1", "1:1:1:1:1", "0:1:1:1:0"):
            with self.subTest(counts=counts), tempfile.TemporaryDirectory() as d:
                exchange = Path(d)
                (exchange / "review-id").write_text(run)
                (exchange / "cancel-sent").write_text(run)
                answers = iter((outbox, "", "1", checkpoint, "0", "", "", "", "1", "1", "", "1", counts, ""))
                stopped = []
                kwargs = dict(exchange=exchange, sql=lambda _: next(answers), application="E2eTest",
                              start_worker=lambda _: process, browser=process, error=runner.SetupError,
                              finish_process=stopped.append, scenario="cancel")
                if counts == "0:1:1:1:1":
                    review_retry.exercise(**kwargs)
                    self.assertEqual(json.loads((exchange / "canceled.json").read_text()), {"runId": run})
                else:
                    with self.assertRaisesRegex(runner.SetupError, "without a seal"):
                        review_retry.exercise(**kwargs)
                    self.assertFalse((exchange / "canceled.json").exists())
                self.assertEqual(stopped, [process])
                self.assertIsNone(next(answers, None))

    def test_restart_happens_after_browser_accepts_same_retry_without_rewriting_delivery(self):
        run = "9f400d89-59bf-4a13-90d5-03514a2c4877"
        checkpoint = "670a879b-1c63-4cff-8ff7-b844a9314b43"
        outbox = "b0f64a2b-93c2-47af-92cf-c2040d546057"

        class Process:
            def __init__(self, pid):
                self.pid = pid

            def poll(self):
                return None

            def wait(self, timeout):
                return -signal.SIGKILL

        with tempfile.TemporaryDirectory() as d, patch.object(review_retry.os, "killpg") as kill:
            exchange = Path(d)
            (exchange / "review-id").write_text(run)
            (exchange / "retry-accepted").write_text(run)
            answers = iter((outbox, "", "1", checkpoint, "0", "", "", "", "1", "1", "1", "",
                            checkpoint, "1", checkpoint, "1:1:1:1", ""))
            events, queries = [], []

            def sql(query):
                queries.append(query)
                return next(answers)

            def start_worker(label):
                events.append(label)
                return Process(len(events))

            review_retry.exercise(exchange=exchange, sql=sql, application="E2eTest", start_worker=start_worker,
                                  browser=Process(10), error=runner.SetupError, scenario="restart",
                                  restart_api=lambda: events.append("api-restarted"),
                                  finish_process=lambda proc: events.append(f"stopped-{proc.pid}"))
            kill.assert_called_once_with(4, signal.SIGKILL)
            self.assertEqual(events, ["fault-worker", "stopped-1", "api-restarted", "interrupted-retry-worker",
                                      "replacement-retry-worker", "stopped-5"])
            self.assertEqual(json.loads((exchange / "restarted.json").read_text()), {"runId": run})
            self.assertFalse(any("UPDATE dbo.AuthorityPipelineWorkOutbox" in query for query in queries))
            self.assertIsNone(next(answers, None))

    def test_retry_requires_one_new_seal_and_retry_audit_with_the_same_checkpoint(self):
        run_id = "9f400d89-59bf-4a13-90d5-03514a2c4877"
        manifest_id = "670a879b-1c63-4cff-8ff7-b844a9314b43"
        outbox_id = "b0f64a2b-93c2-47af-92cf-c2040d546057"
        process = type("Process", (), {"poll": lambda self: None})()
        for counts in ("1:1:1:1", "1:1:2:1", "1:1:1:2"):
            with self.subTest(counts=counts), tempfile.TemporaryDirectory() as d:
                exchange = Path(d)
                (exchange / "review-id").write_text(run_id)
                answers = iter((outbox_id, "", "1", "checkpoint", "0", "", manifest_id, "1", "checkpoint", counts))
                stopped = []
                kwargs = dict(exchange=exchange, sql=lambda _: next(answers), application="E2eTest",
                              start_worker=lambda _: process, browser=process, error=runner.SetupError,
                              finish_process=stopped.append)
                if counts == "1:1:1:1":
                    review_retry.exercise(**kwargs)
                    self.assertEqual(json.loads((exchange / "recovered.json").read_text()),
                                     {"runId": run_id, "manifestId": manifest_id})
                else:
                    with self.assertRaisesRegex(runner.SetupError, "exactly one review, graph, seal and retry audit"):
                        review_retry.exercise(**kwargs)
                    self.assertFalse((exchange / "recovered.json").exists())
                self.assertEqual(stopped, [process])

    def test_worker_receipt_requires_a_distinct_replacement_and_one_graph(self):
        run = "9f400d89-59bf-4a13-90d5-03514a2c4877"
        graph = "670a879b-1c63-4cff-8ff7-b844a9314b43"

        class Process:
            def __init__(self, pid):
                self.pid = pid
                self.returncode = None

            def poll(self):
                return self.returncode

            def wait(self, timeout):
                self.returncode = -signal.SIGKILL

        for graph_count in ("1", "2"):
            with self.subTest(graph_count=graph_count), tempfile.TemporaryDirectory() as d:
                path = Path(d)
                (path / "review-id").write_text(run)
                first, second, browser = (Process(value) for value in (101, 102, 103))
                answers = iter(("1", "", "1", "checkpoint", "0", "", "", "1", "checkpoint", graph_count,
                                graph if graph_count == "1" else ""))
                with patch("governance_worker_recovery.os.killpg") as signals:
                    kwargs = {"exchange": path, "sql": lambda _query: next(answers), "application": "E2eTest",
                              "start_worker": lambda label: first if label == "original-worker" else second,
                              "browser": browser, "error": runner.SetupError}
                    if graph_count == "1":
                        runner.recover(**kwargs)
                        self.assertEqual(json.loads((path / "replacement.json").read_text()),
                                         {"runId": run, "graphId": graph})
                    else:
                        with self.assertRaisesRegex(runner.SetupError, "exactly one stored graph"):
                            runner.recover(**kwargs)
                        self.assertFalse((path / "replacement.json").exists())
                    self.assertEqual([call.args for call in signals.call_args_list],
                                     [(101, signal.SIGKILL), (102, signal.SIGKILL)])

    def test_rejects_empty_skipped_flaky_or_unproven_reports(self):
        for status in ("skipped", "flaky", "unexpected"):
            report = passing_report()
            result = report["suites"][0]["suites"][0]["specs"][0]["tests"][0]
            result["status"] = status
            with self.subTest(status=status), self.assertRaises(runner.SetupError):
                runner.verify_report(report)
        with self.assertRaises(runner.SetupError):
            runner.verify_report({})
        for mode in ("missing", "reordered", "duplicate"):
            report = passing_report()
            output = report["suites"][0]["suites"][0]["specs"][0]["tests"][0]["results"][0]["stdout"]
            if mode == "missing":
                output.pop()
            elif mode == "reordered":
                output.reverse()
            else:
                output.append(output[-1])
            with self.subTest(mode=mode), self.assertRaises(runner.SetupError):
                runner.verify_report(report)

    def test_rejects_an_extra_test_or_missing_actual_pass(self):
        report = passing_report()
        tests = report["suites"][0]["suites"][0]["specs"][0]["tests"]
        tests.append(copy.deepcopy(tests[0]))
        with self.assertRaisesRegex(runner.SetupError, "one selected"):
            runner.verify_report(report)
        tests.pop()
        tests[0]["results"][0]["status"] = "skipped"
        with self.assertRaisesRegex(runner.SetupError, "one pass"):
            runner.verify_report(report)

    def test_requires_exactly_one_loopback_binding(self):
        self.assertEqual(runner.owned_sql_port("127.0.0.1:42723"), 42723)
        for binding in ("0.0.0.0:1433", "127.0.0.1:0", "127.0.0.1:99999",
                        "127.0.0.1:1433\n[::]:1433", ""):
            with self.subTest(binding=binding), self.assertRaises(runner.SetupError):
                runner.owned_sql_port(binding)

    def test_only_starts_the_approved_image(self):
        image_id = "sha256:" + "a" * 64
        with patch.object(runner, "command", side_effect=[
            "", image_id + "\nmcr.microsoft.com/mssql/server@" + runner.SQL_DIGEST
        ]):
            self.assertEqual(runner.pinned_sql_image(), image_id)
        with patch.object(runner, "command", side_effect=["", image_id + "\nwrong-digest"]):
            with self.assertRaisesRegex(runner.SetupError, "approved digest"):
                runner.pinned_sql_image()

    def test_remote_docker_context_fails_preflight(self):
        with patch.dict(runner.os.environ, {"DOCKER_CONTEXT": "remote", "DOCKER_HOST": "unix:///local"}):
            with patch.object(runner, "command", return_value="ssh://remote") as command:
                with self.assertRaises(runner.SetupError):
                    runner.local_docker()
                self.assertIn("remote", command.call_args.args[0])

    def test_container_is_removed_even_if_start_times_out(self):
        with tempfile.TemporaryDirectory() as tmp:
            ui = Path(tmp)
            (ui / "node_modules/playwright").mkdir(parents=True)
            (ui / "node_modules/playwright/cli.js").touch()
            chromium = ui / "chromium"
            chromium.touch()
            with (patch.object(runner, "UI", ui),
                  patch.object(runner.shutil, "which", return_value="/bin/test"),
                  patch.object(runner, "local_docker"),
                  patch.object(runner, "pinned_sql_image", return_value="image-id"),
                  patch.object(runner, "remove_sql") as remove,
                  patch.object(runner, "command",
                               side_effect=[str(chromium), "", subprocess.TimeoutExpired("docker", 30)]) as call):
                self.assertEqual(runner.run(ui), 1)
                start = call.call_args_list[-1].args[0]
                remove.assert_called_once_with(start[start.index("--name") + 1])


if __name__ == "__main__":
    unittest.main()
