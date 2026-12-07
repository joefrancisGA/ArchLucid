#!/usr/bin/env python3
"""FND-134 / FND-135: pinned offline fixture smoke (surfaces + temporal worlds)."""

import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SURFACES_PATH = ROOT / "tests/assurance/fnd135/finding-conclusion-surfaces.json"
WORLDS_PATH = ROOT / "tests/assurance/fnd135/temporal-worlds.json"


class Fnd134Fnd135OfflineAssuranceSmokeTests(unittest.TestCase):
    def test_finding_conclusion_surfaces_fixture(self) -> None:
        rows = json.loads(SURFACES_PATH.read_text(encoding="utf-8"))
        self.assertGreaterEqual(len(rows), 4)
        names: set[str] = set()
        for row in rows:
            name = row["name"]
            self.assertNotIn(name, names)
            names.add(name)
            self.assertIn("expectedCsvRow", row)
            self.assertIn("expectedHold", row)

    def test_temporal_worlds_fixture(self) -> None:
        document = json.loads(WORLDS_PATH.read_text(encoding="utf-8"))
        self.assertEqual(document["schemaVersion"], 1)
        world_ids: set[str] = set()
        for world in document["worlds"]:
            world_id = world["id"]
            self.assertNotIn(world_id, world_ids)
            world_ids.add(world_id)
            self.assertGreater(len(world.get("checkpoints", [])), 0)


if __name__ == "__main__":
    unittest.main()