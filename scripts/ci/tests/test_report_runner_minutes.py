import contextlib
import datetime as dt
import importlib.util
import io
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch
from urllib.parse import parse_qs, urlsplit

spec = importlib.util.spec_from_file_location(
    "report_runner_minutes", Path(__file__).resolve().parents[1] / "report_runner_minutes.py"
)
report = importlib.util.module_from_spec(spec)
spec.loader.exec_module(report)
summary_script = Path(__file__).resolve().parents[1] / "summarize_runner_usage.py"


def api_response(payload, status=200, headers="", stderr=""):
    return subprocess.CompletedProcess(
        ["gh"], int(status != 200), f"HTTP/2.0 {status} Test\n{headers}\n{json.dumps(payload)}", stderr
    )


def job_page(total, ids, next_page=False):
    headers = 'Link: <https://example.invalid/?page=2>; rel="next"\n' if next_page else ""
    return api_response({"total_count": total, "jobs": [{"id": job_id} for job_id in ids]}, headers=headers)

class RunnerMinutesTests(unittest.TestCase):
    def test_parallel_jobs_sum_and_round_individually(self):
        job = {"labels": ["ubuntu-latest"], "status": "completed", "conclusion": "success",
               "started_at": "2026-11-26T10:00:00Z", "completed_at": "2026-11-26T10:01:30Z"}
        row = report.summarize([job, job])["ubuntu-latest"]
        self.assertEqual(row["elapsed_minutes"], 3)
        self.assertEqual(row["rounded_minutes"], 4)

    def test_cancellation_and_missing_duration(self):
        jobs = [{"labels": ["self-hosted", "Linux"], "status": "completed", "conclusion": "cancelled",
                 "started_at": "2026-11-26T10:00:00Z", "completed_at": "2026-11-26T10:01:00Z"},
                {"labels": ["self-hosted"], "status": "queued"}]
        row = report.summarize(jobs)["self-hosted"]
        self.assertEqual(row["canceled"], 1)
        self.assertEqual(row["unknown_duration"], 1)
        self.assertEqual(row["elapsed_minutes"], 1)

    def test_reversed_timestamps_are_unknown_but_zero_duration_is_measured(self):
        job = {"labels": ["ubuntu-latest"], "status": "completed", "conclusion": "success",
               "started_at": "2026-11-26T10:01:00Z"}
        row = report.summarize([
            dict(job, completed_at="2026-11-26T10:00:00Z"),
            dict(job, completed_at="2026-11-26T10:01:00Z"),
            dict(job, completed_at="2026-11-26T10:02:00Z"),
        ])["ubuntu-latest"]

        self.assertEqual(row["jobs"], 3)
        self.assertEqual(row["unknown_duration"], 1)
        self.assertEqual(row["elapsed_minutes"], 1)
        self.assertEqual(row["rounded_minutes"], 1)


class CollectorTests(unittest.TestCase):
    def setUp(self):
        self.gh = self.enterContext(patch.object(report.subprocess, "run"))
        self.sleep = self.enterContext(patch.object(report.time, "sleep"))
        self.diagnostics = io.StringIO()
        self.enterContext(contextlib.redirect_stderr(self.diagnostics))

    def test_december_failure_then_67_jobs(self):
        self.gh.side_effect = [
            api_response({"message": "private response secret"}, 502, stderr="secret stderr"),
            job_page(67, range(1, 68)),
        ]
        data = report.run_report("owner/repo", 46551993556)
        self.assertEqual((data["jobs_expected"], data["jobs_collected"]), (67, 67))
        self.assertEqual(data["runner_minutes_by_label"]["unknown"]["jobs"], 67)
        self.assertIn("not billed usage", data["note"])
        self.assertEqual(self.gh.call_count, 2)
        self.assertIn("filter=all&per_page=100&page=1", self.gh.call_args.args[0][-1])
        self.assertEqual(self.gh.call_args_list[0].args, self.gh.call_args_list[1].args)
        self.assertEqual(self.gh.call_args.kwargs["timeout"], 30)
        self.sleep.assert_called_once_with(1)
        self.assertIn("46551993556, page 1: HTTP 502 (attempt 1/3)", self.diagnostics.getvalue())
        self.assertNotIn("secret", self.diagnostics.getvalue())

    def test_retries_only_failed_page_and_honors_retry_after(self):
        self.gh.side_effect = [
            job_page(101, range(1, 101), next_page=True),
            api_response({"message": "limited"}, 429, headers="Retry-After: 4\n"),
            job_page(101, [101]),
        ]
        data = report.run_report("owner/repo", 123)
        self.assertEqual(data["jobs_collected"], 101)
        endpoints = [call.args[0][-1] for call in self.gh.call_args_list]
        self.assertTrue(endpoints[0].endswith("&page=1"))
        self.assertTrue(endpoints[1].endswith("&page=2"))
        self.assertEqual(endpoints[1], endpoints[2])
        self.sleep.assert_called_once_with(4)

    def test_rate_limit_reset_beyond_budget_does_not_retry_early(self):
        self.gh.return_value = api_response(
            {"message": "secret"}, 403, headers="X-RateLimit-Remaining: 0\nX-RateLimit-Reset: 161\n"
        )
        with patch.object(report.time, "time", return_value=100), self.assertRaisesRegex(
            report.CollectionError, "required wait exceeds 60s"
        ):
            report.run_report("owner/repo", 123)
        self.gh.assert_called_once()
        self.sleep.assert_not_called()

    def test_secondary_limit_without_headers_waits_at_least_one_minute(self):
        self.gh.side_effect = [api_response({"message": "secondary rate limit"}, 403), job_page(0, [])]
        self.assertEqual(report.run_report("owner/repo", 123)["jobs_collected"], 0)
        self.sleep.assert_called_once_with(60)

    def test_permanent_statuses_never_retry_or_expose_text(self):
        for status in (401, 403, 404, 422):
            with self.subTest(status=status):
                self.gh.reset_mock()
                self.gh.return_value = api_response({"message": "private"}, status, stderr="secret")
                with self.assertRaisesRegex(report.CollectionError, f"HTTP {status}") as error:
                    report.run_report("owner/repo", 123)
                self.assertNotRegex(str(error.exception), "secret|private")
                self.gh.assert_called_once()
        self.sleep.assert_not_called()

    def test_timeout_and_transport_errors_stop_at_three_attempts(self):
        self.gh.side_effect = [
            subprocess.TimeoutExpired(["gh", "secret"], 30),
            subprocess.CompletedProcess(["gh"], 1, "", "private URL: connection reset by peer"),
            subprocess.CompletedProcess(["gh"], 1, "", "secret upstream detail (HTTP 503)"),
        ]
        with self.assertRaisesRegex(report.CollectionError, r"HTTP 503 \(attempt 3/3\)") as error:
            report.run_report("owner/repo", 123)
        self.assertNotIn("secret", str(error.exception))
        self.assertNotRegex(self.diagnostics.getvalue(), "secret|private")
        self.assertEqual(self.gh.call_count, 3)
        self.assertEqual([call.args[0] for call in self.sleep.call_args_list], [1, 2])

    def test_short_or_duplicate_or_changing_jobs_cannot_be_summarized(self):
        cases = [
            ([job_page(67, range(1, 67))], "expected 67, collected 66"),
            ([job_page(101, range(1, 101), True), job_page(101, [100])], "duplicate item ID 100"),
            ([job_page(101, range(1, 101), True), job_page(102, [101, 102])], "expected count changed"),
        ]
        for responses, error in cases:
            with self.subTest(error=error):
                self.gh.side_effect = responses
                with self.assertRaisesRegex(report.CollectionError, error):
                    report.run_report("owner/repo", 123)
        self.sleep.assert_not_called()

    def test_truncated_or_capped_single_second_discovery_has_no_manifest(self):
        instant = dt.datetime(2026, 11, 30)
        for expected in (2, 1000):
            with self.subTest(expected=expected), tempfile.TemporaryDirectory() as temporary:
                directory = Path(temporary)
                self.gh.return_value = api_response({"total_count": expected, "workflow_runs": [{"id": 123}]})
                with self.assertRaisesRegex(report.CollectionError, "expected 2, collected 1|1000-run API limit"):
                    report.collect_window("owner/repo", instant, directory, until=instant)
                self.assertFalse((directory / "run-ids.txt").exists())

    def test_saturated_ranges_split_into_disjoint_inclusive_utc_seconds(self):
        start = dt.datetime(2026, 11, 30)
        end = start + dt.timedelta(seconds=3)
        capped = api_response({"total_count": 1000, "workflow_runs": []})
        self.gh.side_effect = [
            capped, capped,
            api_response({"total_count": 1, "workflow_runs": [{"id": 9}]}),
            api_response({"total_count": 0, "workflow_runs": []}),
            api_response({"total_count": 1, "workflow_runs": [{"id": 3}]}),
        ]
        self.assertEqual(report.collect_run_ids("owner/repo", start, end), [3, 9])
        dates = ["2026-11-30T00:00:0" + str(i) + "Z" for i in range(4)]
        self.assertEqual(
            [parse_qs(urlsplit(call.args[0][-1]).query)["created"][0] for call in self.gh.call_args_list],
            [f"{dates[i]}..{dates[j]}" for i, j in ((0, 3), (0, 1), (0, 0), (1, 1), (2, 3))],
        )

    def test_duplicate_across_split_windows_withholds_manifest(self):
        self.gh.side_effect = [
            api_response({"total_count": 1000, "workflow_runs": []}),
            api_response({"total_count": 1, "workflow_runs": [{"id": 7}]}),
            api_response({"total_count": 1, "workflow_runs": [{"id": 7}]}),
        ]
        start = dt.datetime(2026, 11, 30)
        with tempfile.TemporaryDirectory() as temporary:
            directory = Path(temporary)
            with self.assertRaisesRegex(report.CollectionError, "duplicate ID across windows: 7"):
                report.collect_window("owner/repo", start, directory, until=start + dt.timedelta(seconds=1))
            self.assertEqual(list(directory.iterdir()), [])

    def test_insufficient_job_budget_keeps_manifest_without_job_calls(self):
        self.gh.side_effect = [
            api_response({"total_count": 2, "workflow_runs": [{"id": 9}, {"id": 8}]}),
            api_response({"resources": {"core": {"remaining": 1}}}),
        ]
        with tempfile.TemporaryDirectory() as temporary:
            directory = Path(temporary)
            with self.assertRaisesRegex(report.CollectionError, "at least 2 requests required, 1 remaining"):
                report.collect_window("owner/repo", dt.datetime(2026, 11, 30), directory)
            self.assertEqual((directory / "run-ids.txt").read_text(), "8\n9\n")
            self.assertFalse(list(directory.glob("*.json")))
            self.assertEqual(self.gh.call_count, 2)
            self.assertEqual(self.gh.call_args.args[0][-1], "rate_limit")

    def test_invalid_rate_limit_response_is_not_assumed_sufficient(self):
        self.gh.return_value = api_response({"resources": {"core": {"remaining": True}}})
        with self.assertRaisesRegex(report.CollectionError, "invalid remaining request count"):
            report.require_job_request_budget(1)

    def test_exhausted_daily_collection_keeps_verified_files_and_manifest(self):
        self.gh.side_effect = [
            api_response({"total_count": 3, "workflow_runs": [{"id": 3}, {"id": 1}, {"id": 2}]}),
            api_response({"resources": {"core": {"remaining": 3}}}),
            job_page(0, []),
            *[api_response({}, 503)] * 3,
        ]
        with tempfile.TemporaryDirectory() as temporary:
            directory = Path(temporary)
            with self.assertRaisesRegex(report.CollectionError, "jobs for run 2"):
                report.collect_window("owner/repo", dt.datetime(2026, 11, 30), directory)
            self.assertEqual((directory / "run-ids.txt").read_text(), "1\n2\n3\n")
            self.assertEqual([path.name for path in directory.glob("*.json")], ["1.json"])
            self.assertEqual(self.gh.call_count, 6)


class SummaryTests(unittest.TestCase):
    def setUp(self):
        self.directory = Path(self.enterContext(tempfile.TemporaryDirectory()))

    def manifest(self, ids):
        (self.directory / "run-ids.txt").write_text(ids, encoding="utf-8")

    def write_run(self, filename, run_id, expected=1, collected=1):
        payload = {
            "run_id": run_id, "jobs_expected": expected, "jobs_collected": collected,
            "runner_minutes_by_label": {"ubuntu-latest": {
                "jobs": 1, "elapsed_minutes": 1.5, "rounded_minutes": 2,
                "canceled": 0, "unknown_duration": 0,
            }},
        }
        (self.directory / filename).write_text(json.dumps(payload), encoding="utf-8")

    def run_summary(self):
        return subprocess.run([sys.executable, str(summary_script), str(self.directory)], capture_output=True, text=True)

    def test_exact_match_prints_utilization_not_billing(self):
        self.manifest("1\n2\n")
        self.write_run("1.json", "1")
        self.write_run("2.json", "2")
        result = self.run_summary()
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertIn("Workflow runs expected: 2. Collected and verified: 2.", result.stdout)
        self.assertIn("Jobs expected: 2. Collected and verified: 2.", result.stdout)
        self.assertIn("| ubuntu-latest | 2 | 3.00 | 4 | 0 | 0 |", result.stdout)
        self.assertIn("Not billed usage or a dollar estimate", result.stdout)

    def test_partial_or_mismatched_data_never_prints_totals(self):
        self.manifest("1\n2\n3\n4\n5\n6\n")
        self.write_run("1.json", "1")
        self.write_run("3.json", "1")
        self.write_run("4.json", "4", expected=2)
        self.write_run("5.json", "5", expected=2, collected=2)
        (self.directory / "6.json").write_text("private JSON", encoding="utf-8")
        self.write_run("secret.json", "9")
        result = self.run_summary()
        self.assertEqual(result.returncode, 1)
        self.assertIn("Workflow runs expected: 6. Collected and verified: 1. Totals withheld.", result.stdout)
        self.assertIn("Missing run reports (1): 2.", result.stdout)
        self.assertIn("Invalid run reports (4): 3, 4, 5, 6.", result.stdout)
        self.assertIn("Unexpected report files: 1.", result.stdout)
        self.assertNotRegex(result.stdout + result.stderr, r"\| Runner label|secret|private|Traceback")

    def test_no_manifest_is_not_a_verified_zero(self):
        for manifest in (None, "1\n1\n", ""):
            with self.subTest(manifest=manifest):
                if manifest is not None:
                    self.manifest(manifest)
                result = self.run_summary()
                self.assertEqual(result.returncode, int(manifest != ""))
                self.assertIn("expected: 0" if manifest == "" else "Expected workflow runs unavailable", result.stdout)


if __name__ == "__main__":
    unittest.main()
