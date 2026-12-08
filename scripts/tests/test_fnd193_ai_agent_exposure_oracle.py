#!/usr/bin/env python3
"""FND-193: ai-agent-exposure-regression-cases.json schema smoke aligned with C# harness fixture kinds."""

import json
import unittest
from pathlib import Path


CASES_PATH = Path("tests/assurance/fnd193/ai-agent-exposure-regression-cases.json")

ALLOWED_KINDS = {
    "privilegeEngineReadReach",
    "privilegeEngineNoRole",
    "privilegeEngineRetrievalWrite",
    "storageOnlyClassifier",
    "retrievalStoreWriteMatcher",
    "retrievalStoreReadOnlyMatcher",
    "retrievalStoreLinkedBackingWriteMatcher",
    "retrievalStoreUnlinkedBackingWriteMatcher",
    "declaredInfluenceExpired",
    "declaredInfluenceActiveGraphEdge",
    "declaredInfluenceNoAssertionGraph",
    "privilegeEngineDeclaredInfluence",
    "capabilityEngineAiEgress",
    "aiEgressMatcherPrivateSql",
    "capabilityEngineHonestCopy",
}


class Fnd193AiAgentExposureOracleSmokeTests(unittest.TestCase):
    def test_rejects_unsupported_schema_version(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        document["schemaVersion"] = 99

        with self.assertRaises(AssertionError):
            _assert_schema(document)

    def test_schema_and_fixture_kinds_match_harness(self) -> None:
        document = json.loads(CASES_PATH.read_text(encoding="utf-8"))
        _assert_schema(document)
        self.assertIsInstance(document["cases"], list)
        self.assertGreater(len(document["cases"]), 0)

        ids: set[str] = set()
        for case_row in document["cases"]:
            case_id = case_row["id"]
            self.assertIsInstance(case_id, str)
            self.assertTrue(case_id.strip())
            self.assertNotIn(case_id, ids, msg=f"Duplicate oracle id '{case_id}'")
            ids.add(case_id)
            kind = case_row["fixture"]["kind"]
            self.assertIn(kind, ALLOWED_KINDS, msg=f"Undocumented fixture kind '{kind}'")

        self.assertEqual(len(ids), len(document["cases"]))


def _assert_schema(document: object) -> None:
    if not isinstance(document, dict):
        raise AssertionError("document must be an object")
    version = document.get("schemaVersion")
    if version != 1:
        raise AssertionError(f"unsupported schemaVersion {version!r}")


if __name__ == "__main__":
    unittest.main()