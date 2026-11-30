"""Offline interpretation of already-authorized, normalized Azure observations.

Callers supply scope, provenance, and windows. This module does not authenticate
records, collect data, probe networks, change Azure, or infer compromise.
"""
from __future__ import annotations

from collections import defaultdict
from dataclasses import dataclass
from datetime import datetime, timedelta
from enum import Enum
import re
from typing import Iterable
from uuid import UUID


@dataclass(frozen=True)
class EvidenceScope:
    tenant_id: UUID
    project_id: UUID


def _valid_scope(scope: EvidenceScope) -> bool:
    return (isinstance(scope.tenant_id, UUID) and scope.tenant_id.int != 0
            and isinstance(scope.project_id, UUID) and scope.project_id.int != 0)


def _valid_time(value: datetime) -> bool:
    return isinstance(value, datetime) and value.utcoffset() is not None


_ARM = re.compile(
    r"/subscriptions/[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}"
    r"/resourcegroups/[a-z0-9_.()-]+/providers/[a-z0-9.]+/[a-z0-9]+/[a-z0-9_.()-]+"
    r"(?:/[a-z0-9]+/[a-z0-9_.()-]+)*",
)


def _arm(value: str | None) -> str | None:
    if not isinstance(value, str):
        return None
    normalized = value.lower()
    return normalized if _ARM.fullmatch(normalized) else None


class DnsResult(Enum):
    MATCHED_ENDPOINT = "recorded-correct-private-dns"
    WRONG_ENDPOINT = "recorded-wrong-dns-target"
    NO_ANSWER = "recorded-dns-no-answer"
    UNKNOWN = "unknown"


@dataclass(frozen=True)
class InventoryCapture:
    scope: EvidenceScope
    capture_id: UUID
    captured_at: datetime
    complete: bool


@dataclass(frozen=True)
class ServiceNetworkRecord:
    scope: EvidenceScope
    capture_id: UUID
    resource_id: str
    kind: str | None = None
    public_network_access: bool | None = None
    attached_subnet_id: str | None = None
    approved_private_endpoint_ids: tuple[str, ...] = ()
    diagnostic_categories_enabled: tuple[str, ...] | None = None
    managed_identities: tuple[UUID, ...] = ()
    connected_data_stores: tuple[str, ...] = ()


@dataclass(frozen=True)
class PrivateDnsObservation:
    scope: EvidenceScope
    capture_id: UUID
    service_resource_id: str
    client_subnet_id: str
    endpoint_id: str
    observed_at: datetime
    status: DnsResult


@dataclass(frozen=True)
class ServiceExposure:
    family: str
    public_configuration: str
    private_endpoint_configured: bool | None
    private_dns: DnsResult
    cassandra_subnet: str | None
    diagnostic_gaps: tuple[str, ...] | None
    capture_complete: bool
    captured_at: datetime
    managed_identities: tuple[UUID, ...]
    connected_data_stores: tuple[str, ...]
    live_reachability: str = "not-assessed"


def assess_service_exposure(
    scope: EvidenceScope, capture: InventoryCapture, resource_id: str, client_subnet_id: str,
    network_records: Iterable[ServiceNetworkRecord], dns_records: Iterable[PrivateDnsObservation],
    *, as_of: datetime,
) -> ServiceExposure | None:
    """Read one Azure service in one captured scope. DNS is not connectivity."""
    rid, client = _arm(resource_id), _arm(client_subnet_id)
    if (not _valid_scope(scope) or capture.scope != scope or not isinstance(capture.capture_id, UUID)
            or not capture.capture_id.int or not rid or not client or not _valid_time(as_of)
            or not _valid_time(capture.captured_at) or capture.captured_at > as_of):
        return None
    rows = [r for r in network_records if r.scope == scope and r.capture_id == capture.capture_id
            and _arm(r.resource_id) == rid]
    if len(rows) != 1:
        return None
    record = rows[0]
    parts = rid.split("/")
    resource_type = "/".join(parts[6:8])
    family = {
        "microsoft.documentdb/cassandraclusters": "cassandra",
        "microsoft.machinelearningservices/workspaces": "machine-learning",
    }.get(resource_type)
    if resource_type == "microsoft.cognitiveservices/accounts" and (record.kind or "").lower() == "aiservices":
        family = "foundry"
    if family is None or len(parts) != 9:
        return None
    public = ("enabled-in-capture" if record.public_network_access is True else
              "disabled-in-capture" if record.public_network_access is False else "unknown")
    endpoints = {_arm(e) for e in record.approved_private_endpoint_ids} - {None}
    private = True if endpoints else None
    dns = {r.status for r in dns_records if isinstance(r.status, DnsResult)
           and r.scope == scope and r.capture_id == capture.capture_id
           and _arm(r.service_resource_id) == rid and _arm(r.client_subnet_id) == client
           and _arm(r.endpoint_id) in endpoints and _valid_time(r.observed_at)
           and capture.captured_at <= r.observed_at <= as_of}
    dns_status = next(iter(dns)) if len(dns) == 1 else DnsResult.UNKNOWN
    configured = record.diagnostic_categories_enabled
    gaps = (tuple(k for k in ("CassandraLogs", "CassandraAudit") if k not in configured)
            if family == "cassandra" and configured is not None else None)
    subnet = _arm(record.attached_subnet_id) if family == "cassandra" and record.attached_subnet_id else None
    principals = {p for p in record.managed_identities if isinstance(p, UUID) and p.int}
    stores = {_arm(s) for s in record.connected_data_stores} - {None}
    return ServiceExposure(family, public, private, dns_status, subnet, gaps, capture.complete is True,
                           capture.captured_at, tuple(sorted(principals)), tuple(sorted(stores)))


class Feed(Enum):
    AZURE_ACTIVITY = "azure-activity-management-plane"
    MANAGED_IDENTITY = "entra-managed-identity-token-plane"


@dataclass(frozen=True)
class FeedWindow:
    scope: EvidenceScope
    feed: Feed
    retained_from: datetime
    covered_through: datetime
    complete: bool


@dataclass(frozen=True)
class TelemetryRow:
    scope: EvidenceScope
    feed: Feed
    source_record_id: str
    occurred_at: datetime
    principal_id: UUID | None
    target_arm_id: str | None


@dataclass(frozen=True)
class TelemetryCorrelation:
    activity_record_id: str
    identity_record_id: str


@dataclass(frozen=True)
class TelemetryAssessment:
    correlations: tuple[TelemetryCorrelation, ...]
    missing_or_partial_feeds: tuple[Feed, ...]
    unresolved_or_conflicting_records: int
    limitation: str = "Exact scoped identity and target observed near in time; no causation or compromise conclusion."


def correlate_managed_identity_activity(
    scope: EvidenceScope, windows: Iterable[FeedWindow], rows: Iterable[TelemetryRow],
    *, start: datetime, end: datetime, max_delta: timedelta = timedelta(minutes=5),
) -> TelemetryAssessment:
    """Pair feed events by exact identity, exact target, and proximity."""
    if (not _valid_scope(scope) or not _valid_time(start) or not _valid_time(end)
            or start > end or not timedelta(0) <= max_delta <= timedelta(minutes=30)):
        raise ValueError("Invalid scope, interval, or correlation tolerance")
    coverage = set()
    for window in windows:
        if (window.scope == scope and window.complete is True and _valid_time(window.retained_from)
                and _valid_time(window.covered_through) and window.retained_from <= start <= end <= window.covered_through):
            coverage.add(window.feed)
    unique = defaultdict(set)
    unresolved = 0
    for row in rows:
        if row.scope != scope or not _valid_time(row.occurred_at):
            continue
        if not isinstance(row.feed, Feed) or not isinstance(row.source_record_id, str) or not row.source_record_id.strip():
            unresolved += int(start <= row.occurred_at <= end)
            continue
        unique[(row.feed, row.source_record_id)].add(row)
    sign_ins = defaultdict(list)
    operations = []
    for (feed, _), candidates in unique.items():
        if not any(start <= r.occurred_at <= end for r in candidates):
            continue
        if len(candidates) != 1:
            unresolved += 1
            continue
        row = next(iter(candidates))
        target = _arm(row.target_arm_id) if row.target_arm_id else None
        if target is None or not isinstance(row.principal_id, UUID) or not row.principal_id.int:
            unresolved += 1
            continue
        key = (row.principal_id, target)
        if feed is Feed.MANAGED_IDENTITY:
            sign_ins[key].append(row)
        else:
            operations.append((key, row))
    pairs = [
        TelemetryCorrelation(activity.source_record_id, identity.source_record_id)
        for key, activity in operations for identity in sign_ins[key]
        if abs(activity.occurred_at - identity.occurred_at) <= max_delta
    ]
    return TelemetryAssessment(tuple(sorted(pairs, key=lambda p: (p.activity_record_id, p.identity_record_id))),
                               tuple(feed for feed in Feed if feed not in coverage), unresolved)
