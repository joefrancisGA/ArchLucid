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
    workspace_id: UUID
    project_id: UUID


def _valid_scope(scope: EvidenceScope) -> bool:
    return all(isinstance(value, UUID) and value.int != 0
               for value in (scope.tenant_id, scope.workspace_id, scope.project_id))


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


class Feed(Enum):
    AZURE_ACTIVITY = "azure-activity-management-plane"
    MANAGED_IDENTITY = "entra-managed-identity-token-plane"
    RESOURCE_DIAGNOSTICS = "resource-diagnostics"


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
    partial = set()
    for window in windows:
        if (window.scope != scope or not isinstance(window.feed, Feed)
                or not _valid_time(window.retained_from) or not _valid_time(window.covered_through)
                or not window.retained_from <= window.covered_through):
            continue
        if window.complete is True and window.retained_from <= start <= end <= window.covered_through:
            coverage.add(window.feed)
        elif window.complete is not True and window.retained_from <= end and start <= window.covered_through:
            partial.add(window.feed)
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
        if feed is Feed.RESOURCE_DIAGNOSTICS:
            continue  # Source coverage only; these rows do not identify either side of the pair.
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
                               tuple(feed for feed in Feed if feed not in coverage or feed in partial), unresolved)
