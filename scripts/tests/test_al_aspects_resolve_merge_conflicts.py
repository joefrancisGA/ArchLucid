#!/usr/bin/env python3
import importlib.util
import json
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MODULE_PATH = ROOT / "scripts/agent/al_aspects_resolve_merge_conflicts.py"

spec = importlib.util.spec_from_file_location("al_aspects_resolve_merge_conflicts", MODULE_PATH)
mod = importlib.util.module_from_spec(spec)
assert spec.loader is not None
spec.loader.exec_module(mod)


class LedgerUnionTests(unittest.TestCase):
    def test_union_appends_branch_only_records(self):
        master = [
            {"baseline": "a" * 40, "blob": "b" * 40, "path": "x.cs", "spans": [[1, 2]], "verified": True},
        ]
        branch = master + [
            {
                "baseline": "c" * 40,
                "blob": "d" * 40,
                "path": "y.cs",
                "spans": [[3, 4]],
                "defect_id": "D-1",
                "verified": True,
            },
        ]
        merged = mod.union_ledger(master, branch)

        self.assertEqual(len(merged), 2)
        self.assertEqual(merged[1]["defect_id"], "D-1")


if __name__ == "__main__":
    unittest.main()