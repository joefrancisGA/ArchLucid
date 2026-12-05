import importlib.util
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

_SPEC = importlib.util.spec_from_file_location(
    "fnd011_http_scope", Path(__file__).resolve().parents[1] / "fnd011_http_scope.py"
)
assert _SPEC is not None and _SPEC.loader is not None
_SCOPE = importlib.util.module_from_spec(_SPEC)
_SPEC.loader.exec_module(_SCOPE)
_BASE = "a" * 40
_HEAD = b"b" * 40


class Fnd011HttpScopeTests(unittest.TestCase):
    def test_only_markdown_may_omit_sql(self):
        with patch.object(_SCOPE, "_git", side_effect=[_BASE.encode(), _HEAD, b"docs/a.md\0docs/sub/b.md\0"]):
            self.assertFalse(_SCOPE.requires_http(_BASE))

    def test_mixed_or_other_source_still_uses_sql(self):
        for paths in (
            b"docs/a.md\0ArchLucid.Api/Endpoint.cs\0",
            b"docs/a.md\0archlucid-ui/src/lib/api-types/paths.generated.ts\0",
            b"docs/data.json\0",
            b".github/workflows/fnd011-http-openapi-verification.yml\0",
        ):
            with self.subTest(paths=paths), patch.object(_SCOPE, "_git", side_effect=[_BASE.encode(), _HEAD, paths]) as git:
                self.assertTrue(_SCOPE.requires_http(_BASE))
                git.assert_called_with("diff", "--no-renames", "--name-only", "-z", _BASE, "HEAD", "--")

    def test_cli_classifies_real_merge_diffs_and_preserves_legacy_output(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)

            def git(*args):
                return subprocess.check_output(["git", *args], cwd=root, stderr=subprocess.PIPE, text=True).strip()

            def scope(*args):
                return subprocess.check_output([sys.executable, _SPEC.origin, *args], cwd=root, text=True).strip()

            git("init", "-b", "trunk", "-q")
            git("config", "user.email", "ci-test@example.invalid")
            git("config", "user.name", "CI Test")
            git("config", "commit.gpgsign", "false")
            (root / "source.txt").write_text("code\n")
            git("add", ".")
            git("commit", "-qm", "base")
            base = git("rev-parse", "HEAD")
            git("checkout", "-qb", "topic")
            (root / "docs").mkdir()
            (root / "docs" / "delivery.md").write_text("prose\n")
            git("add", "docs")
            git("commit", "-qm", "prose")
            self.assertEqual(scope("--output-key", "run_checks", base), "run_checks=true")

            git("checkout", "-q", "trunk")
            git("merge", "--no-ff", "-qm", "PR merge", "topic")
            self.assertEqual(scope(base), "run_http=false")
            self.assertEqual(scope("--output-key", "run_checks", base), "run_checks=false")
            self.assertEqual(scope("--output-key", "run_checks", "f" * 40), "run_checks=true")

            git("reset", "--hard", base)
            git("checkout", "-q", "topic")
            git("mv", "source.txt", "docs/source.md")
            git("commit", "-qm", "move source into docs")
            git("checkout", "-q", "trunk")
            git("merge", "--no-ff", "-qm", "PR merge", "topic")
            self.assertEqual(scope("--output-key", "run_checks", base), "run_checks=true")

    def test_unknown_diff_keeps_sql(self):
        for git_outputs in ([None], [b"wrong parent"], [_BASE.encode(), None],
                            [_BASE.encode(), _HEAD, None], [_BASE.encode(), _HEAD, b""]):
            with self.subTest(git_outputs=git_outputs), patch.object(_SCOPE, "_git", side_effect=git_outputs):
                self.assertTrue(_SCOPE.requires_http(_BASE))
