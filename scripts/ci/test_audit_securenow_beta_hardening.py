import importlib.util
import unittest
from pathlib import Path

script = Path(__file__).with_name("audit_securenow_beta_hardening.py")
spec = importlib.util.spec_from_file_location("audit", script)
assert spec and spec.loader
mod = importlib.util.module_from_spec(spec)
spec.loader.exec_module(mod)


class AuditSecurenowBetaHardeningTests(unittest.TestCase):
    def test_trunk_audit_passes(self):
        errors = mod.audit(Path(__file__).resolve().parents[2])
        self.assertEqual(errors, [])


if __name__ == "__main__":
    unittest.main()
