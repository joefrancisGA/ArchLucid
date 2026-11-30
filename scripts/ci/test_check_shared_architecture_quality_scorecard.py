import importlib.util
import unittest
from pathlib import Path

script = Path(__file__).with_name("check_shared_architecture_quality_scorecard.py")
spec = importlib.util.spec_from_file_location("scorecard", script)
assert spec and spec.loader
mod = importlib.util.module_from_spec(spec)
spec.loader.exec_module(mod)


class SharedArchitectureQualityScorecardTests(unittest.TestCase):
    def test_default_scorecard_valid(self):
        root = Path(__file__).resolve().parents[2]
        payload = __import__("json").loads(
            (root / "config/engineering/shared_architecture_quality_scorecard.v1.json").read_text(encoding="utf-8")
        )
        self.assertEqual(mod.validate(payload), [])


if __name__ == "__main__":
    unittest.main()
