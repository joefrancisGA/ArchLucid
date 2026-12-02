"""Tests for procurement deal-ready freshness summary."""

from __future__ import annotations

import sys
import tempfile
from datetime import date, timedelta
from pathlib import Path

_REPO_ROOT = Path(__file__).resolve().parents[3]
if str(_REPO_ROOT / "scripts" / "ci") not in sys.path:
    sys.path.insert(0, str(_REPO_ROOT / "scripts" / "ci"))

from report_procurement_deal_ready_freshness import build_summary, classify_doc  # noqa: E402


def test_deferred_scope_docs_classified() -> None:
    summary = build_summary(_REPO_ROOT)
    deferred = [row for row in summary["documents"] if row["classification"] == "DEFERRED_SCOPE"]

    assert deferred
    assert all("deferred" in row["detail"].lower() for row in deferred)


def test_required_docs_with_impossible_or_future_dates_are_not_fresh() -> None:
    today = date.today()
    for stamp in ("2026-02-30", (today + timedelta(days=2)).isoformat()):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            doc = root / "required.md"
            doc.write_text(f"**Last reviewed:** {stamp}\n", encoding="utf-8")
            row = classify_doc(root, "required.md", 45, "required")
        assert row["classification"] == "STALE", row
        assert "date" in row["detail"].lower()
