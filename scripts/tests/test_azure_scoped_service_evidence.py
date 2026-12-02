from dataclasses import replace
from datetime import datetime, timedelta, timezone
import unittest
from uuid import UUID

from scripts.integration.azure_scoped_service_evidence import (
    EvidenceScope, Feed, FeedWindow, TelemetryRow, correlate_managed_identity_activity,
)


def uid(value):
    return UUID(int=value)


SCOPE = EvidenceScope(uid(1), uid(8), uid(2))
OTHER_TENANT = replace(SCOPE, tenant_id=uid(3))
OTHER_WORKSPACE = replace(SCOPE, workspace_id=uid(4))
OTHER_PROJECT = replace(SCOPE, project_id=uid(5))
PRINCIPAL = uid(6)
BASE = "/subscriptions/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa/resourceGroups/test/providers/"
ML = BASE + "Microsoft.MachineLearningServices/workspaces/workspace"
AI = BASE + "Microsoft.CognitiveServices/accounts/foundry"
NOW = datetime(2026, 11, 30, 20, tzinfo=timezone.utc)
BEFORE = NOW - timedelta(minutes=20)


class TelemetryTests(unittest.TestCase):
    def setUp(self):
        self.activity = TelemetryRow(SCOPE, Feed.AZURE_ACTIVITY, "activity", NOW, PRINCIPAL, AI)
        self.sign_in = TelemetryRow(SCOPE, Feed.MANAGED_IDENTITY, "token", NOW - timedelta(minutes=3),
                                    PRINCIPAL, AI.lower())
        self.windows = [FeedWindow(SCOPE, feed, BEFORE, NOW, True) for feed in Feed]

    def assess(self, rows, windows=None):
        return correlate_managed_identity_activity(SCOPE, self.windows if windows is None else windows,
                                                   rows, start=BEFORE, end=NOW)

    def test_only_exact_scope_identity_target_and_time_correlate_and_duplicates_collapse(self):
        result = self.assess([self.activity, self.activity, self.sign_in, self.sign_in,
                              replace(self.sign_in, source_record_id="foreign", scope=OTHER_TENANT),
                              replace(self.sign_in, source_record_id="project", scope=OTHER_PROJECT),
                              replace(self.sign_in, source_record_id="workspace", scope=OTHER_WORKSPACE),
                              replace(self.sign_in, source_record_id="elsewhere", target_arm_id=ML),
                              replace(self.sign_in, source_record_id="different-principal", principal_id=uid(20)),
                              replace(self.sign_in, source_record_id="old", occurred_at=BEFORE)])
        self.assertEqual(len(result.correlations), 1)
        self.assertEqual((result.correlations[0].activity_record_id, result.correlations[0].identity_record_id),
                         ("activity", "token"))
        self.assertEqual(result.missing_or_partial_feeds, ())
        self.assertIn("no causation or compromise", result.limitation)

    def test_missing_retention_unresolved_target_and_conflicting_record_fail_closed(self):
        result = self.assess([self.activity, self.sign_in,
                              replace(self.sign_in, occurred_at=NOW + timedelta(minutes=1)),
                              replace(self.sign_in, source_record_id="missing", target_arm_id=None)],
                             [self.windows[0], replace(self.windows[1], retained_from=NOW - timedelta(minutes=4)),
                              replace(self.windows[1], scope=OTHER_PROJECT), self.windows[2]])
        self.assertEqual(result.correlations, ())
        self.assertEqual(result.missing_or_partial_feeds, (Feed.MANAGED_IDENTITY,))
        self.assertEqual(result.unresolved_or_conflicting_records, 2)


    def test_resource_diagnostics_do_not_substitute_for_identity_or_activity(self):
        diagnostic = replace(self.activity, feed=Feed.RESOURCE_DIAGNOSTICS)
        result = self.assess([diagnostic, self.sign_in], self.windows[:2])
        self.assertEqual(result.correlations, ())
        self.assertEqual(result.missing_or_partial_feeds, (Feed.RESOURCE_DIAGNOSTICS,))

    def test_conflicting_coverage_cannot_hide_a_reported_diagnostic_gap(self):
        incomplete = replace(self.windows[2], complete=False, retained_from=NOW - timedelta(minutes=1))
        result = self.assess([self.activity, self.sign_in], [*self.windows, incomplete])
        self.assertEqual(len(result.correlations), 1)
        self.assertEqual(result.missing_or_partial_feeds, (Feed.RESOURCE_DIAGNOSTICS,))


if __name__ == "__main__":
    unittest.main()
