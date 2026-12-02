"""Deterministic #8238 regressions for Cassandra, AI Foundry, and ML exposure evidence."""
from __future__ import annotations

from datetime import datetime, timedelta, timezone
import unittest

from scripts.integration.azure_service_exposure_evidence import (
    AdjacentNetworkEvidence,
    AdvisoryExposureLead,
    CassandraTelemetryEvidence,
    DependencyEdge,
    InventoryResource,
    NetworkAccessPosture,
    PrivateEndpointDnsEvidence,
    ProjectScope,
    ReachabilityConclusion,
    ServiceKind,
    TelemetryCompleteness,
    assess_service_exposure,
    correlate_advisory_exposure_lead,
    scope_is_authorized,
)

TENANT = "cd2284f3-9ff0-42bf-97a2-2a8f1821f94f"
OTHER_TENANT = "dee9f3ec-9b53-412f-9893-5a5a89079650"
PROJECT = "project-1"
T0 = datetime(2026, 11, 27, 12, tzinfo=timezone.utc)
MAX_AGE = timedelta(minutes=10)
SCOPE = ProjectScope(TENANT, PROJECT)


def cassandra() -> InventoryResource:
    return InventoryResource(
        SCOPE,
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.DocumentDB/cassandraClusters/c1",
        "Microsoft.DocumentDB/cassandraClusters",
        ServiceKind.CASSANDRA,
        False,
        True,
        ("identity-1",),
        ("datastore-1",),
        "inventory-cassandra-1",
    )


def foundry() -> InventoryResource:
    return InventoryResource(
        SCOPE,
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/f1",
        "Microsoft.CognitiveServices/accounts",
        ServiceKind.AI_FOUNDRY,
        True,
        False,
        ("identity-2",),
        ("search-1",),
        "inventory-foundry-1",
    )


class ServiceExposureEvidenceTests(unittest.TestCase):
    def test_private_endpoint_with_broken_dns(self):
        resource = cassandra()
        dns = PrivateEndpointDnsEvidence(
            SCOPE,
            resource.resource_id,
            "c1.privatelink.cassandra.cosmos.azure.com",
            False,
            T0,
            "dns-evidence-1",
        )
        result = assess_service_exposure(resource, dns=dns, now=T0 + timedelta(minutes=2), max_age=MAX_AGE)
        self.assertIs(ReachabilityConclusion.PRIVATE_ENDPOINT_DNS_BROKEN, result.reachability)

    def test_missing_network_evidence_for_foundry_public_surface(self):
        resource = foundry()
        result = assess_service_exposure(resource, now=T0, max_age=MAX_AGE)
        self.assertIs(NetworkAccessPosture.PUBLIC_OBSERVED, result.network_posture)
        self.assertIs(ReachabilityConclusion.MISSING_NETWORK_EVIDENCE, result.reachability)

    def test_scoped_adjacent_reachability_without_cve_inference(self):
        resource = cassandra()
        path = AdjacentNetworkEvidence(
            SCOPE,
            "/subscriptions/sub/.../subnets/workload",
            resource.resource_id,
            True,
            T0,
            "nsg-evidence-1",
        )
        telemetry = CassandraTelemetryEvidence(SCOPE, resource.resource_id, True, True, T0, "telemetry-1")
        edges = (
            DependencyEdge(SCOPE, resource.resource_id, "datastore-1", "datastore", "edge-1"),
            DependencyEdge(SCOPE, resource.resource_id, "identity-1", "identity", "edge-2"),
        )
        result = assess_service_exposure(
            resource,
            adjacent_paths=(path,),
            telemetry=telemetry,
            dependency_edges=edges,
            now=T0 + timedelta(minutes=1),
            max_age=MAX_AGE,
        )
        self.assertIs(ReachabilityConclusion.ADJACENT_NETWORK_OBSERVED, result.reachability)
        self.assertIs(TelemetryCompleteness.COMPLETE, result.telemetry)
        self.assertEqual(2, result.scoped_dependency_count)
        lead = AdvisoryExposureLead("advisory-cve", ("CVE-2025-0001",), ServiceKind.CASSANDRA, True)
        matched, inferred = correlate_advisory_exposure_lead(resource, result, lead)
        self.assertTrue(matched)
        self.assertFalse(inferred)
        self.assertFalse(result.cve_exposure_inferred)

    def test_tenant_scope_isolation(self):
        resource = cassandra()
        self.assertTrue(scope_is_authorized(resource, TENANT, PROJECT))
        self.assertFalse(scope_is_authorized(resource, OTHER_TENANT, PROJECT))


if __name__ == "__main__":
    unittest.main()
