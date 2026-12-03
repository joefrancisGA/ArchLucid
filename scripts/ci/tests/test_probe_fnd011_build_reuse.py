from pathlib import Path
from tempfile import TemporaryDirectory
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from probe_fnd011_build_reuse import ENTRY_FILES, verify, witness


class ReleaseOutputEvidenceTests(unittest.TestCase):
    def setUp(self):
        tmp = TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        for path in (*ENTRY_FILES, "test-dependency.dll"):
            (self.root / path).write_text(path, encoding="utf-8")
        self.binding = ("a" * 40, "10.0.100", "linux-x64")
        self.manifest = witness(self.root, *self.binding)

    def test_exact_checkout_environment_and_bytes_match(self):
        self.assertEqual(4, verify(self.root, self.manifest, *self.binding))

    def test_wrong_checkout_sdk_or_platform_is_rejected(self):
        for index, change in enumerate(("b" * 40, "10.0.101", "linux-arm64")):
            different = list(self.binding)
            different[index] = change
            with self.subTest(different=different), self.assertRaisesRegex(ValueError, "match"):
                verify(self.root, self.manifest, *different)

    def test_matched_sha_does_not_hide_changed_dependencies(self):
        (self.root / "test-dependency.dll").write_text("changed", encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "changed"):
            verify(self.root, self.manifest, *self.binding)

    def test_missing_host_is_not_reusable(self):
        (self.root / ENTRY_FILES[0]).unlink()
        with self.assertRaisesRegex(ValueError, "entry files"):
            verify(self.root, self.manifest, *self.binding)
