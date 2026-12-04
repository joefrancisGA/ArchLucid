import json
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from inventory_retained_enum_reports import expected_projects, inventory


class RetainedEnumInventoryTests(unittest.TestCase):
    def test_distinguishes_diagnostics_clean_reports_missing_reports_and_wrong_markers(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            solution = root / "Fixture.sln"
            names = ["ArchLucid.One", "ArchLucid.Two", "ArchLucid.Three", "ArchLucid.Four"]
            solution.write_text(
                "".join(f'\"{name}\\{name}.csproj\"\n' for name in names + ["ArchLucid.One.Tests"]),
                encoding="utf-8",
            )
            self.assertEqual(expected_projects(solution), set(names))

            def create(report_name, marker, *rest):
                rows = [{"ruleId": "ENUM000", "message": {"text": f"Enum boundary analyzer executed for '{marker}'"}}, *rest]
                (root / f"{report_name}-release.sarif").write_text(
                    json.dumps({"runs": [{"results": rows}]}),
                    encoding="utf-8",
                )

            create("ArchLucid.One", "ArchLucid.One", {"ruleId": "ENUM001", "locations": [{"region": {"startLine": 5}}]})
            create("ArchLucid.Two", "ArchLucid.Two")
            create("ArchLucid.Four", "ArchLucid.One")
            output = inventory(expected_projects(solution), root)
            self.assertEqual(output["ArchLucid.One"]["reports"][0]["findings"][0]["rule"], "ENUM001")
            self.assertEqual(output["ArchLucid.Two"]["reports"][0]["findings"], [])
            self.assertEqual(output["ArchLucid.Three"]["state"], "missing")
            self.assertIsNone(output["ArchLucid.Four"]["reports"][0]["findings"])
