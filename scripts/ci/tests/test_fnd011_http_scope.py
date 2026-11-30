import importlib.util
from pathlib import Path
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

    def test_unknown_diff_keeps_sql(self):
        for git_outputs in ([None], [b"wrong parent"], [_BASE.encode(), None],
                            [_BASE.encode(), _HEAD, None], [_BASE.encode(), _HEAD, b""]):
            with self.subTest(git_outputs=git_outputs), patch.object(_SCOPE, "_git", side_effect=git_outputs):
                self.assertTrue(_SCOPE.requires_http(_BASE))
