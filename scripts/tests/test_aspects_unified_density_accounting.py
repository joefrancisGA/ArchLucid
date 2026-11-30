import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def test_unified_accounting_emits_distinct_populations():
    completed = subprocess.run(
        [sys.executable, str(ROOT / "scripts/aspects_unified_density_accounting.py")],
        capture_output=True,
        text=True,
        check=False,
    )
    assert completed.returncode == 0, completed.stderr
    payload = json.loads(completed.stdout)
    assert payload["tracking_issue"] == 7789
    assert payload["populations"]["historical_workbook_900_snapshot"]["unique_loc"] > 0
    assert payload["populations"]["github_review_ledger_subset"]["status"] == "subset_only"
