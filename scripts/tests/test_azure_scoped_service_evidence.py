from dataclasses import replace
from datetime import datetime, timedelta, timezone
import unittest
from uuid import UUID

from scripts.integration.azure_scoped_service_evidence import (
    DnsResult, EvidenceScope, Feed, FeedWindow, InventoryCapture,
    PrivateDnsObservation, ServiceNetworkRecord, TelemetryRow,
    assess_service_exposure, correlate_managed_identity_activity,
)


def uid(value):
    return UUID(int=value)


SCOPE = EvidenceScope(uid(1), uid(2))
OTHER_TENANT = EvidenceScope(uid(3), uid(2))
OTHER_PROJECT = EvidenceScope(uid(1), uid(4))
CAPTURE_ID = uid(5)
PRINCIPAL = uid(6)
BASE = "/subscriptions/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa/resourceGroups/test/providers/"
ML = BASE + "Microsoft.MachineLearningServices/workspaces/workspace"
AI = BASE + "Microsoft.CognitiveServices/accounts/foundry"
CASSANDRA = BASE + "Microsoft.DocumentDB/cassandraClusters/cass"
PE = BASE + "Microsoft.Network/privateEndpoints/workspace"
SUBNET = BASE + "Microsoft.Network/virtualNetworks/vnet/subnets/client"
OTHER_SUBNET = BASE + "Microsoft.Network/virtualNetworks/vnet/subnets/other"
STORE = BASE + "Microsoft.Storage/storageAccounts/related"
NOW = datetime(2026, 11, 30, 20, tzinfo=timezone.utc)
BEFORE = NOW - timedelta(minutes=20)
CAPTURE = InventoryCapture(SCOPE, CAPTURE_ID, BEFORE, False)


class ExposureTests(unittest.TestCase):
    def assess(self, rid, records, dns=(), capture=CAPTURE):
        return assess_service_exposure(SCOPE, capture, rid, SUBNET, records, dns, as_of=NOW)

    def test_private_endpoint_with_broken_dns_is_not_a_safe_reachability_claim(self):
        row = ServiceNetworkRecord(SCOPE, CAPTURE_ID, ML, public_network_access=False,
                                   approved_private_endpoint_ids=(PE,))
        dns = PrivateDnsObservation(SCOPE, CAPTURE_ID, ML, SUBNET, PE, NOW, DnsResult.NO_ANSWER)
        result = self.assess(ML, [row], [dns])
        self.assertEqual(result.public_configuration, "disabled-in-capture")
        self.assertTrue(result.private_endpoint_configured)
        self.assertIs(result.private_dns, DnsResult.NO_ANSWER)
        self.assertEqual(result.live_reachability, "not-assessed")
        self.assertFalse(result.capture_complete)

    def test_dns_result_is_specific_to_client_scope_capture_and_endpoint(self):
        row = ServiceNetworkRecord(SCOPE, CAPTURE_ID, ML, approved_private_endpoint_ids=(PE,))
        dns = PrivateDnsObservation(SCOPE, CAPTURE_ID, ML, SUBNET, PE, NOW, DnsResult.MATCHED_ENDPOINT)
        for other in (replace(dns, client_subnet_id=OTHER_SUBNET), replace(dns, scope=OTHER_TENANT),
                      replace(dns, scope=OTHER_PROJECT), replace(dns, capture_id=uid(99)),
                      replace(dns, observed_at=NOW + timedelta(seconds=1))):
            self.assertIs(self.assess(ML, [row], [other]).private_dns, DnsResult.UNKNOWN)
        self.assertIs(self.assess(ML, [row], [dns]).private_dns, DnsResult.MATCHED_ENDPOINT)
        self.assertIs(self.assess(ML, [row], [dns, replace(dns, status=DnsResult.WRONG_ENDPOINT)]).private_dns,
                      DnsResult.UNKNOWN)

    def test_cassandra_attachment_is_not_adjacent_network_reachability_and_diagnostics_are_separate(self):
        row = ServiceNetworkRecord(SCOPE, CAPTURE_ID, CASSANDRA, attached_subnet_id=SUBNET,
                                   diagnostic_categories_enabled=("CassandraLogs",))
        result = self.assess(CASSANDRA, [row])
        self.assertEqual(result.cassandra_subnet, SUBNET.lower())
        self.assertEqual(result.diagnostic_gaps, ("CassandraAudit",))
        self.assertEqual(result.public_configuration, "unknown")
        self.assertEqual(result.live_reachability, "not-assessed")
        self.assertIsNone(self.assess(CASSANDRA, [replace(row, diagnostic_categories_enabled=None)]).diagnostic_gaps)

    def test_foundry_kind_scoped_inventory_and_recorded_dependencies(self):
        row = ServiceNetworkRecord(SCOPE, CAPTURE_ID, AI, kind="AIServices",
                                   managed_identities=(PRINCIPAL,), connected_data_stores=(STORE,))
        self.assertIsNone(self.assess(AI, [replace(row, kind="TextAnalytics")]))
        self.assertIsNone(self.assess(AI, [replace(row, scope=OTHER_PROJECT)]))
        self.assertIsNone(self.assess(AI, [row], capture=replace(CAPTURE, scope=OTHER_TENANT)))
        self.assertIsNone(self.assess(AI, [row, replace(row, public_network_access=True)]))
        result = self.assess(AI, [row])
        self.assertEqual((result.family, result.managed_identities, result.connected_data_stores),
                         ("foundry", (PRINCIPAL,), (STORE.lower(),)))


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
                              replace(self.windows[1], scope=OTHER_PROJECT)])
        self.assertEqual(result.correlations, ())
        self.assertEqual(result.missing_or_partial_feeds, (Feed.MANAGED_IDENTITY,))
        self.assertEqual(result.unresolved_or_conflicting_records, 2)


if __name__ == "__main__":
    unittest.main()
