import json
import unittest
from pathlib import Path

from jsonschema import Draft202012Validator


REPO = Path(__file__).resolve().parents[2]
SCHEMAS = REPO / "schemas" / "evidence"


def load_schema(name: str) -> dict:
    return json.loads((SCHEMAS / name / "1.0.0.schema.json").read_text(encoding="utf-8"))


class Fnd200EvidenceSchemaTests(unittest.TestCase):
    def test_path_analysis_evidence_fixture_validates(self):
        schema = load_schema("path-analysis-evidence")
        fixture = {
            "schemaVersion": "1.0.0",
            "tenantId": "11111111-1111-1111-1111-111111111111",
            "workspaceId": "22222222-2222-2222-2222-222222222222",
            "projectId": "33333333-3333-3333-3333-333333333333",
            "findingId": "44444444-4444-4444-4444-444444444444",
            "ingressPathIdentity": {
                "pathId": "55555555-5555-5555-5555-555555555555",
                "canonicalHopHashHex": "a" * 64,
                "protocolPortFingerprint": "PublicNetworkAccess|ref",
            },
            "analysisSnapshotId": "66666666-6666-6666-6666-666666666666",
            "observationUtc": "2026-12-10T20:00:00Z",
            "completion": "TrustedComplete",
            "result": "Blocked",
            "evidenceFresh": True,
            "evidenceReferences": ["security-evidence-path:55555555-5555-5555-5555-555555555555"],
        }
        Draft202012Validator(schema).validate(fixture)

    def test_ticket_closure_decision_fixture_validates(self):
        schema = load_schema("ticket-closure-decision")
        fixture = {
            "schemaVersion": "1.0.0",
            "ruleVersion": "1.0.0",
            "findingId": "44444444-4444-4444-4444-444444444444",
            "instanceId": "77777777-7777-7777-7777-777777777777",
            "originalIngressPathIdentity": {
                "pathId": "55555555-5555-5555-5555-555555555555",
                "canonicalHopHashHex": "b" * 64,
            },
            "automaticClosureAllowed": False,
            "denialCode": "analysis_incomplete",
            "operatorMessage": "Analysis incomplete.",
            "decidedUtc": "2026-12-10T20:00:00Z",
        }
        Draft202012Validator(schema).validate(fixture)


if __name__ == "__main__":
    unittest.main()