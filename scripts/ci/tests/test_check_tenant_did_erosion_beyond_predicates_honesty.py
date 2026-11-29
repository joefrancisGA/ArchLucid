"""Regression tests for the tenant-isolation buyer claim guard."""

from __future__ import annotations

import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "scripts" / "ci"))

import check_tenant_did_erosion_beyond_predicates_honesty as guard


class TenantClassificationHonestyTests(unittest.TestCase):
    def test_legacy_scan_misses_adr_citation_attached_to_wrong_claim(self):
        rel = Path("docs/go-to-market/WHAT_NOT_TO_PROMISE.md")
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            target = root / rel
            target.parent.mkdir(parents=True)
            target.write_text("SQL RLS protects production (ADR 0037).\n", encoding="utf-8")
            violations = guard.tenant_did_erosion_beyond_predicates_honesty_violations(root)
            self.assertTrue(any(f"{rel}:1: TB-1419" in violation for violation in violations))

    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.rel = Path("copy.md")

    def scan(self, copy: str) -> list[str]:
        (self.root / self.rel).write_text(copy, encoding="utf-8")
        return guard.scan_classification_claims(self.root, self.rel)

    def test_rejects_unsupported_positive_claims(self):
        unsafe = (
            "SQL RLS protects production (ADR 0037).",
            "Production uses SQL row-level security.",
            "SQL RLS is deployed in production.",
            "SQL RLS is a deployed control.",
            "Tenant isolation is enforced by SQL RLS.",
            "SQL RLS is required defense in depth.",
            "SESSION_CONTEXT enforces tenant isolation.",
            "`WHERE TenantId = @scope` is the paying-client boundary.",
            "`WHERE TenantId` proves tenant isolation.",
            "Scope threading guarantees cross-tenant isolation.",
            "Blob key prefixes are structural controls.",
            "Workspace/project labels establish the tenant boundary.",
            "The demo scope pin is structural isolation.",
            "Demo pin structurally isolates tenants.",
        )
        for copy in unsafe:
            with self.subTest(copy=copy):
                actual = self.scan(f"# Claims\n\n{copy}\n")
                self.assertEqual(len(actual), 1, actual)
                self.assertTrue(actual[0].startswith("copy.md:3: TB-1419 / M-255:"))
        # A warning's presence elsewhere is not enough.
        self.assertEqual(len(self.scan("Do not oversell. SQL RLS protects production.")), 1)
        self.assertEqual(len(self.scan("“SQL RLS protects production”")), 1)

    def test_preserves_correct_copy_and_explicit_examples(self):
        safe = (
            "Production uses database-per-tenant SQL catalog routing.\n"
            "Scope threading and repository predicates are defense in depth.\n"
            "SQL RLS is not deployed in production.\n"
            "Do not say “SQL RLS protects production.”\n"
            "Treat “WHERE TenantId = tenant boundary” as a review finding.\n"
            "| Question | Answer |\n| --- | --- |\n"
            "| Is SQL RLS required in production? | No. |\n"
            "\n"
            "| Safe wording | Too-strong claim |\n| --- | --- |\n"
            "| Demo pinning is a convention | “Demo pin is structural isolation.” |\n"
        )
        self.assertEqual(self.scan(safe), [])

    def test_table_exemption_applies_only_to_explicit_example_column(self):
        report = self.scan(
            "| Safe wording | Do not promise |\n| --- | --- |\n"
            "| SQL RLS protects production. | SQL RLS protects production. |\n"
            "\n| Status | Claim |\n| --- | --- |\n"
            "| Current | “WHERE TenantId = boundary.” |\n"
        )
        self.assertEqual([line.split(":")[1] for line in report], ["3", "7"])

    def test_existing_legacy_checks_remain_active(self):
        (self.root / self.rel).write_text(
            "Architecture tests alone guarantee isolation.\n",
            encoding="utf-8",
        )
        self.assertEqual(len(guard.scan_doc_claims(self.root, self.rel)), 1)

    def test_missing_classification_source_fails(self):
        self.assertIn("missing TB-1419", guard.scan_classification_claims(self.root, self.rel)[0])

    def test_all_classification_sources_activate_strict_mode(self):
        from detect_buyer_surface_changes import path_matches_buyer_surface

        for rel in guard.CLASSIFICATION_DOCS_TO_SCAN:
            with self.subTest(rel=rel):
                self.assertTrue(path_matches_buyer_surface(rel.as_posix()))
