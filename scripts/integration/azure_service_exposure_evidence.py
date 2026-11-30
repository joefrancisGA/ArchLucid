"""Read-only reference adapter for SecureNow service exposure evidence (#8238).

Inventory rows and dependency edges are already resolved by an entitled reader.
This module does not query Azure, infer CVE exposure, or add a second collector.
"""
from __future__ import annotations

from dataclasses import dataclass
from datetime import datetime, timedelta
from enum import Enum
from typing import Sequence
from uuid import UUID


class ServiceKind(Enum):
    CASSANDRA = "cassandra"
    AI_FOUNDRY = "ai-foundry"
    MACHINE_LEARNING = "machine-learning"


class NetworkAccessPosture(Enum):
    PUBLIC_OBSERVED = "public-observed"
    PRIVATE_ENDPOINT_OBSERVED = "private-endpoint-observed"
    UNKNOWN = "unknown"


class ReachabilityConclusion(Enum):
    ADJACENT_NETWORK_OBSERVED = "adjacent-network-observed"
    SCOPED_PRIVATE_ONLY = "scoped-private-only"
    PRIVATE_ENDPOINT_DNS_BROKEN = "private-endpoint-dns-broken"
    MISSING_NETWORK_EVIDENCE = "missing-network-evidence"
    NOT_ASSESSED = "not-assessed"


class TelemetryCompleteness(Enum):
    COMPLETE = "complete"
    INCOMPLETE = "incomplete"
    UNKNOWN = "unknown"
    NOT_APPLICABLE = "not-applicable"


@dataclass(frozen=True)
class ProjectScope:
    tenant_id: str
    project_id: str


@dataclass(frozen=True)
class InventoryResource:
    scope: ProjectScope
    resource_id: str
    arm_type: str
    service_kind: ServiceKind
    public_network_access: bool | None
    private_endpoint_configured: bool | None
    managed_identity_ids: tuple[str, ...]
    connected_datastore_ids: tuple[str, ...]
    evidence_ref: str


@dataclass(frozen=True)
class PrivateEndpointDnsEvidence:
    scope: ProjectScope
    target_resource_id: str
    fqdn: str
    resolves_to_private: bool | None
    observed_at: datetime
    evidence_ref: str


@dataclass(frozen=True)
class AdjacentNetworkEvidence:
    scope: ProjectScope
    source_subnet_id: str
    target_resource_id: str
    reachable: bool | None
    observed_at: datetime
    evidence_ref: str


@dataclass(frozen=True)
class CassandraTelemetryEvidence:
    scope: ProjectScope
    cluster_resource_id: str
    logs_enabled: bool | None
    audit_enabled: bool | None
    observed_at: datetime
    evidence_ref: str


@dataclass(frozen=True)
class DependencyEdge:
    scope: ProjectScope
    from_resource_id: str
    to_resource_id: str
    relation: str
    evidence_ref: str


@dataclass(frozen=True)
class AdvisoryExposureLead:
    advisory_id: str
    cve_ids: tuple[str, ...]
    alleged_service_kind: ServiceKind | None
    independently_verified: bool


@dataclass(frozen=True)
class ExposureAssessment:
    network_posture: NetworkAccessPosture
    reachability: ReachabilityConclusion
    telemetry: TelemetryCompleteness
    reason: str
    scoped_dependency_count: int
    cve_exposure_inferred: bool


def _scope_match(left: ProjectScope, right: ProjectScope) -> bool:
    return left.tenant_id == right.tenant_id and left.project_id == right.project_id


def _fresh(observed_at: datetime, now: datetime, max_age: timedelta) -> bool:
    if observed_at.tzinfo is None or now.tzinfo is None:
        return False

    return now - observed_at <= max_age


def assess_network_posture(resource: InventoryResource) -> NetworkAccessPosture:
    if resource.public_network_access is True:
        return NetworkAccessPosture.PUBLIC_OBSERVED

    if resource.private_endpoint_configured is True:
        return NetworkAccessPosture.PRIVATE_ENDPOINT_OBSERVED

    if resource.public_network_access is None and resource.private_endpoint_configured is None:
        return NetworkAccessPosture.UNKNOWN

    return NetworkAccessPosture.UNKNOWN


def assess_private_endpoint_dns(
    resource: InventoryResource,
    dns: PrivateEndpointDnsEvidence | None,
    *,
    now: datetime,
    max_age: timedelta,
) -> ReachabilityConclusion:
    if resource.private_endpoint_configured is not True:
        return ReachabilityConclusion.NOT_ASSESSED

    if dns is None or not _scope_match(dns.scope, resource.scope):
        return ReachabilityConclusion.MISSING_NETWORK_EVIDENCE

    if dns.target_resource_id != resource.resource_id:
        return ReachabilityConclusion.MISSING_NETWORK_EVIDENCE

    if not _fresh(dns.observed_at, now, max_age):
        return ReachabilityConclusion.MISSING_NETWORK_EVIDENCE

    if dns.resolves_to_private is False:
        return ReachabilityConclusion.PRIVATE_ENDPOINT_DNS_BROKEN

    if dns.resolves_to_private is True:
        return ReachabilityConclusion.SCOPED_PRIVATE_ONLY

    return ReachabilityConclusion.MISSING_NETWORK_EVIDENCE


def assess_adjacent_cassandra_reachability(
    resource: InventoryResource,
    paths: Sequence[AdjacentNetworkEvidence],
    *,
    now: datetime,
    max_age: timedelta,
) -> ReachabilityConclusion:
    if resource.service_kind is not ServiceKind.CASSANDRA:
        return ReachabilityConclusion.NOT_ASSESSED

    scoped = [
        path
        for path in paths
        if _scope_match(path.scope, resource.scope)
        and path.target_resource_id == resource.resource_id
        and _fresh(path.observed_at, now, max_age)
    ]

    if not scoped:
        return ReachabilityConclusion.MISSING_NETWORK_EVIDENCE

    if any(path.reachable is True for path in scoped):
        return ReachabilityConclusion.ADJACENT_NETWORK_OBSERVED

    if any(path.reachable is None for path in scoped):
        return ReachabilityConclusion.MISSING_NETWORK_EVIDENCE

    return ReachabilityConclusion.SCOPED_PRIVATE_ONLY


def assess_cassandra_telemetry(
    resource: InventoryResource,
    telemetry: CassandraTelemetryEvidence | None,
    *,
    now: datetime,
    max_age: timedelta,
) -> TelemetryCompleteness:
    if resource.service_kind is not ServiceKind.CASSANDRA:
        return TelemetryCompleteness.NOT_APPLICABLE

    if telemetry is None or not _scope_match(telemetry.scope, resource.scope):
        return TelemetryCompleteness.UNKNOWN

    if telemetry.cluster_resource_id != resource.resource_id:
        return TelemetryCompleteness.UNKNOWN

    if not _fresh(telemetry.observed_at, now, max_age):
        return TelemetryCompleteness.UNKNOWN

    if telemetry.logs_enabled is True and telemetry.audit_enabled is True:
        return TelemetryCompleteness.COMPLETE

    if telemetry.logs_enabled is False or telemetry.audit_enabled is False:
        return TelemetryCompleteness.INCOMPLETE

    return TelemetryCompleteness.UNKNOWN


def count_scoped_dependencies(
    resource: InventoryResource,
    edges: Sequence[DependencyEdge],
) -> int:
    allowed = {"identity", "datastore", "dns", "privateendpoint"}

    return sum(
        1
        for edge in edges
        if _scope_match(edge.scope, resource.scope)
        and edge.relation in allowed
        and (
            edge.from_resource_id == resource.resource_id
            or edge.to_resource_id == resource.resource_id
        )
    )


def _merge_cassandra_reachability(
    resource: InventoryResource,
    adjacent: ReachabilityConclusion,
    dns: ReachabilityConclusion,
) -> ReachabilityConclusion:
    if dns is ReachabilityConclusion.PRIVATE_ENDPOINT_DNS_BROKEN:
        return dns

    if adjacent is ReachabilityConclusion.ADJACENT_NETWORK_OBSERVED:
        return adjacent

    if dns is ReachabilityConclusion.SCOPED_PRIVATE_ONLY:
        return dns

    if adjacent is ReachabilityConclusion.MISSING_NETWORK_EVIDENCE:
        return adjacent

    return dns


def assess_service_exposure(
    resource: InventoryResource,
    *,
    dns: PrivateEndpointDnsEvidence | None = None,
    adjacent_paths: Sequence[AdjacentNetworkEvidence] = (),
    telemetry: CassandraTelemetryEvidence | None = None,
    dependency_edges: Sequence[DependencyEdge] = (),
    now: datetime,
    max_age: timedelta,
) -> ExposureAssessment:
    posture = assess_network_posture(resource)
    dns_reach = assess_private_endpoint_dns(resource, dns, now=now, max_age=max_age)

    if resource.service_kind is ServiceKind.CASSANDRA:
        adjacent = assess_adjacent_cassandra_reachability(
            resource, adjacent_paths, now=now, max_age=max_age,
        )
        reachability = _merge_cassandra_reachability(resource, adjacent, dns_reach)
        telem = assess_cassandra_telemetry(resource, telemetry, now=now, max_age=max_age)
        reason = "cassandra-adjacent-and-telemetry"
    elif resource.service_kind in (ServiceKind.AI_FOUNDRY, ServiceKind.MACHINE_LEARNING):
        reachability = dns_reach

        if reachability is ReachabilityConclusion.NOT_ASSESSED and posture is NetworkAccessPosture.PUBLIC_OBSERVED:
            reachability = ReachabilityConclusion.MISSING_NETWORK_EVIDENCE

        telem = TelemetryCompleteness.NOT_APPLICABLE
        reason = "foundry-or-ml-network-only"
    else:
        reachability = ReachabilityConclusion.NOT_ASSESSED
        telem = TelemetryCompleteness.NOT_APPLICABLE
        reason = "unsupported-service-kind"

    return ExposureAssessment(
        posture,
        reachability,
        telem,
        reason,
        count_scoped_dependencies(resource, dependency_edges),
        False,
    )


def correlate_advisory_exposure_lead(
    resource: InventoryResource,
    assessment: ExposureAssessment,
    lead: AdvisoryExposureLead,
) -> tuple[bool, bool]:
    """Match advisory scope only; never infer exposure from CVE text alone."""

    if lead.alleged_service_kind not in (None, resource.service_kind):
        return False, False

    matched = bool(lead.cve_ids) or lead.independently_verified

    return matched, False


def scope_is_authorized(resource: InventoryResource, tenant_id: str, project_id: str) -> bool:
    try:
        UUID(tenant_id)
    except (TypeError, ValueError, AttributeError):
        return False

    if not project_id:
        return False

    return _scope_match(resource.scope, ProjectScope(tenant_id, project_id))
