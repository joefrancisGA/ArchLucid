"""Unit tests for the cutting-edge and agent-readiness pairing guard."""

from __future__ import annotations

import importlib.util
import tempfile
import unittest
from pathlib import Path


def _load():
    path = Path(__file__).resolve().parent.parent / "assert_securenow_cutting_edge_agent_readiness_paired.py"
    spec = importlib.util.spec_from_file_location("assert_securenow_cutting_edge_agent_readiness_paired", path)
    if spec is None or spec.loader is None:
        raise RuntimeError("Could not load assert_securenow_cutting_edge_agent_readiness_paired.py")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


class AssertSecureNowCuttingEdgeAgentReadinessPairedTests(unittest.TestCase):
    def test_skips_test_files_and_paired_passes(self) -> None:
        module = _load()
        with tempfile.TemporaryDirectory() as tmp:
            ui_src = Path(tmp)
            paired = ui_src / "app" / "demo" / "Paired.tsx"
            paired.parent.mkdir(parents=True)
            paired.write_text(
                "<SecureNowCuttingEdgeSubstrateAuto />\n<SecureNowAgentReadinessSubstrateAuto />",
                encoding="utf-8",
            )
            ce_only = ui_src / "pages" / "CeOnly.tsx"
            ce_only.parent.mkdir(parents=True)
            ce_only.write_text("<SecureNowCuttingEdgeSubstrateAuto />", encoding="utf-8")
            test_only = ui_src / "pages" / "CeOnly.test.tsx"
            test_only.write_text("<SecureNowCuttingEdgeSubstrateAuto />", encoding="utf-8")
            errors = module.collect_cutting_edge_without_agent_readiness(ui_src)
            self.assertEqual(errors, ["pages/CeOnly.tsx"])

    def test_repo_root_pairing_passes(self) -> None:
        module = _load()
        repo_root = Path(__file__).resolve().parents[3]
        ui_src = repo_root / "archlucid-ui" / "src"
        self.assertEqual(module.collect_cutting_edge_without_agent_readiness(ui_src), [])


if __name__ == "__main__":
    unittest.main()
