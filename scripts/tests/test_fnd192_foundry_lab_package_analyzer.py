#!/usr/bin/env python3
"""Unit tests for analyze_fnd192_foundry_lab_package.py."""
from __future__ import annotations

import json
import sys
import tempfile
import unittest
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "scripts" / "assurance"))

from analyze_fnd192_foundry_lab_package import analyze_package  # noqa: E402


def _make_zip(tmp_dir: Path, resources: list[dict], forensic: list[dict] | None = None) -> Path:
    zip_path = tmp_dir / "package.zip"
    with zipfile.ZipFile(zip_path, "w") as archive:
        archive.writestr("resources.json", json.dumps(resources))
        if forensic is not None:
            archive.writestr("arm-resource-documents.json", json.dumps(forensic))
    return zip_path


class Fnd192FoundryLabPackageAnalyzerTests(unittest.TestCase):
    def test_detects_foundry_project_and_tool_controls(self) -> None:
        project_id = (
            "/subscriptions/sub/resourceGroups/rg/providers/"
            "Microsoft.CognitiveServices/accounts/foundry1/projects/proj1"
        )
        resources = [
            {
                "resourceType": "Microsoft.CognitiveServices/accounts/projects",
                "resourceId": project_id,
                "name": "proj1",
            },
        ]
        forensic = [
            {
                "resourceId": project_id,
                "resourceType": "Microsoft.CognitiveServices/accounts/projects",
                "status": "Succeeded",
                "document": json.dumps(
                    {
                        "properties": {
                            "toolControls": {
                                "allowedTools": [{"type": "mcp", "serverUrl": "https://example.test/mcp"}],
                            },
                        },
                    },
                ),
            },
        ]

        with tempfile.TemporaryDirectory() as tmp:
            zip_path = _make_zip(Path(tmp), resources, forensic)
            report = analyze_package(package_zip=zip_path, package_dir=None)

        self.assertTrue(report["resourcesJsonIncludesFoundryChild"])
        self.assertTrue(report["resourcesJsonIncludesProjectType"])
        self.assertEqual(report["recordTemplate"]["forensicJsonIncludesToolControls"], "yes")
        self.assertTrue(report["companionFndTrigger"])

    def test_no_foundry_rows_reports_not_applicable(self) -> None:
        resources = [
            {
                "resourceType": "Microsoft.CognitiveServices/accounts",
                "resourceId": "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/cog1",
                "name": "cog1",
            },
        ]

        with tempfile.TemporaryDirectory() as tmp:
            zip_path = _make_zip(Path(tmp), resources, [])
            report = analyze_package(package_zip=zip_path, package_dir=None)

        self.assertFalse(report["resourcesJsonIncludesFoundryChild"])
        self.assertEqual(report["recordTemplate"]["forensicJsonIncludesToolControls"], "not_applicable")
        self.assertFalse(report["companionFndTrigger"])


if __name__ == "__main__":
    unittest.main()