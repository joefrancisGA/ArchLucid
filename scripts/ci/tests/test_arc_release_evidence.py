import importlib.util
import os
from pathlib import Path
import subprocess
import tempfile
import unittest
from xml.etree import ElementTree as ET


ROOT = Path(__file__).resolve().parents[3]
SPEC = importlib.util.spec_from_file_location("arc_trx", ROOT / "scripts/ci/verify_arc_release_trx.py")
TRX = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TRX)
REHEARSAL = ROOT / "scripts/ci/run_bounded_restart_sql_rehearsal.sh"
DIGEST = "sha256:db9a8fe3098b7e8bbde41106bdc7caee942e97124e5fdb71b872ca208de3092d"


class ArcReleaseEvidenceTests(unittest.TestCase):
    def setUp(self):
        workspace = tempfile.TemporaryDirectory()
        self.addCleanup(workspace.cleanup)
        self.root = Path(workspace.name)

    def trx(self, rows):
        suite = ET.Element("TestRun", xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010")
        for name, outcome in rows:
            ET.SubElement(suite, "UnitTestResult", testName=name, outcome=outcome)
        path = self.root / "result.trx"
        ET.ElementTree(suite).write(path)
        return path

    def test_distinct_expected_results_pass(self):
        path = self.trx([("Suite.Observer(poll: 1)", "Passed"), ("Suite.Observer(poll: 2)", "Passed"),
                         ("Suite.Seal", "Passed")])
        self.assertEqual(3, TRX.verify(path, [".Observer(:2", ".Seal:1"]))

    def test_skipped_missing_or_duplicate_results_fail(self):
        for rows, error in [
            ([], "nonempty"),
            ([("Suite.Observer(1)", "NotExecuted")], "no failures or skips"),
            ([("Suite.Other", "Passed")], "expected 2"),
            ([("Suite.Observer(1)", "Passed")] * 2, "distinct passes"),
        ]:
            with self.subTest(rows=rows), self.assertRaisesRegex(ValueError, error):
                TRX.verify(self.trx(rows), [".Observer(:2"])

    def test_invalid_expected_counts_fail(self):
        path = self.trx([("Suite.Observer(1)", "Passed")])
        for spec in (".Observer:", ".Observer:0", ".Observer:²", ":1", "Observer"):
            with self.subTest(spec=spec), self.assertRaisesRegex(ValueError, "positive count"):
                TRX.verify(path, [spec])

    def run_rehearsal(self, failure=""):
        bin_dir = self.root / "bin"
        bin_dir.mkdir()
        docker = bin_dir / "docker"
        docker.write_text("""#!/usr/bin/env bash
case "$1" in
  pull) [[ "$FAIL_PHASE" != pull ]] || exit 124 ;;
  image) printf '%s\\n' '""" + DIGEST + """' ;;
  run) [[ "$FAIL_PHASE" != container ]] || exit 124 ;;
  port) echo '127.0.0.1:1433' ;;
  exec)
    if [[ "${*: -2:1}" == "-d" && "$FAIL_PHASE" == migration ]]; then
      exit 124
    fi
    ;;
  rm) echo cleanup >> "$TRACE_FILE" ;;
  *) exit 71 ;;
esac
""")
        dotnet = bin_dir / "dotnet"
        dotnet.write_text("""#!/usr/bin/env bash
[[ "${1:-}" == run && -n "${ARCHLUCID_RESTART_REHEARSAL_SQL:-}" ]] || exit 71
[[ "$FAIL_PHASE" != process ]] || exit 124
""")
        for file in (docker, dotnet):
            file.chmod(0o755)
        migrations = self.root / "ArchLucid.Persistence/Migrations"
        migrations.mkdir(parents=True)
        for name in ("439_AnalysisStageRecovery", "440_AnalysisStageRecoveryHistory", "441_AnalysisStageCoverageReason"):
            (migrations / (name + ".sql")).touch()
        trace = self.root / "phases.log"
        env = {**os.environ, "PATH": f"{bin_dir}:{os.environ['PATH']}", "FAIL_PHASE": failure,
               "GITHUB_RUN_ID": "unit", "GITHUB_RUN_ATTEMPT": "1", "TRACE_FILE": str(trace)}
        result = subprocess.run(["bash", REHEARSAL], cwd=self.root, env=env,
                                text=True, capture_output=True, timeout=10, check=False)
        return result, trace

    def test_pull_timeout_does_not_start_container(self):
        result, cleanup = self.run_rehearsal("pull")
        self.assertEqual(124, result.returncode)
        self.assertIn("rehearsal-failed-phase=image-pull exit=124", result.stderr)
        self.assertNotIn("container-start", result.stdout)
        self.assertFalse(cleanup.exists())

    def test_migration_timeout_cleans_up_without_running_process(self):
        result, cleanup = self.run_rehearsal("migration")
        self.assertEqual(124, result.returncode)
        self.assertIn("rehearsal-failed-phase=migration-439_AnalysisStageRecovery exit=124", result.stderr)
        self.assertNotIn("process-rehearsal", result.stdout)
        self.assertEqual("cleanup", cleanup.read_text().strip())

    def test_process_timeout_remains_a_failed_rehearsal(self):
        result, cleanup = self.run_rehearsal("process")
        self.assertEqual(124, result.returncode)
        self.assertIn("rehearsal-failed-phase=process-rehearsal exit=124", result.stderr)
        self.assertNotIn("phase=complete", result.stdout)
        self.assertEqual("cleanup", cleanup.read_text().strip())

    def test_success_records_migrations_and_cleans_up(self):
        result, cleanup = self.run_rehearsal()
        self.assertEqual(0, result.returncode, result.stderr)
        phases = [line.partition("=")[2] for line in result.stdout.splitlines() if line.startswith("rehearsal-phase=")]
        self.assertEqual(["image-pull", "image-validation", "container-start", "sql-readiness", "loopback-binding",
                          "catalog-create", "migration-439_AnalysisStageRecovery", "migration-440_AnalysisStageRecoveryHistory",
                          "migration-441_AnalysisStageCoverageReason", "process-rehearsal", "complete"], phases)
        self.assertEqual("cleanup", cleanup.read_text().strip())


if __name__ == "__main__":
    unittest.main()
