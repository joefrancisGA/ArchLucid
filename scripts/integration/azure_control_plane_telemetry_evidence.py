"""Read-only reference adapter for control-plane and managed-identity telemetry (#8239).

Activity Log, Entra sign-in/audit, and resource diagnostic rows are pre-resolved by an
entitled reader. This module correlates them offline; it is not a SIEM and does not
call Azure. Evidence plane semantics align with ArchLucid.Core EvidenceAuthority.EvidencePlane.
"""
from __future__ import annotations

from dataclasses import dataclass
from datetime import datetime, timedelta, timezone
from enum import Enum
from typing import Mapping, Sequence
from uuid import UUID


class EvidencePlane(Enum):
    CONTROL_PLANE = "control-plane"
    DATA_PLANE = "data-plane"
    UNKNOWN = "unknown"


class WorkloadKind(Enum):
    PORTAL = "portal"
    ENTRA_AUTH_METHODS = "entra-authentication-methods"
    DEVTEST_LABS = "devtest-labs"
    SITE_RECOVERY = "site-recovery"
    AI_WORKLOAD = "ai-workload"


class TelemetrySource(Enum):
    ACTIVITY_LOG = "activity-log"
    ENTRA_MI_SIGNIN = "entra-managed-identity-sign-in"
    ENTRA_MI_AUDIT = "entra-managed-identity-audit"
    RESOURCE_DIAGNOSTIC = "resource-diagnostic"


class ChannelCoverage(Enum):
    AUTHORIZED = "authorized"
    MISSING = "missing"
    UNAVAILABLE = "unavailable"
    RETENTION_GAP = "retention-gap"
    UNAUTHORIZED = "unauthorized"
    STALE = "stale"
    CONFLICTING_EVENTS = "conflicting-events"
    CONFLICTING_RETENTION = "conflicting-retention"


class CorrelationConclusion(Enum):
    CORRELATED = "correlated"
    PARTIAL = "partial"
    UNRESOLVED_TARGET = "unresolved-target"
    INSUFFICIENT_EVIDENCE = "insufficient-evidence"


REQUIRED_SOURCES: Mapping[WorkloadKind, tuple[TelemetrySource, ...]] = {
    WorkloadKind.PORTAL: (TelemetrySource.ACTIVITY_LOG,),
    WorkloadKind.ENTRA_AUTH_METHODS: (
        TelemetrySource.ENTRA_MI_AUDIT,
        TelemetrySource.ENTRA_MI_SIGNIN,
    ),
    WorkloadKind.DEVTEST_LABS: (
        TelemetrySource.ACTIVITY_LOG,
        TelemetrySource.RESOURCE_DIAGNOSTIC,
    ),
    WorkloadKind.SITE_RECOVERY: (
        TelemetrySource.ACTIVITY_LOG,
        TelemetrySource.RESOURCE_DIAGNOSTIC,
    ),
    WorkloadKind.AI_WORKLOAD: (
        TelemetrySource.ACTIVITY_LOG,
        TelemetrySource.RESOURCE_DIAGNOSTIC,
        TelemetrySource.ENTRA_MI_SIGNIN,
    ),
}


@dataclass(frozen=True)
class ProjectScope:
    tenant_id: str
    project_id: str


@dataclass(frozen=True)
class TelemetryTarget:
    scope: ProjectScope
    workload_kind: WorkloadKind
    resource_id: str | None
    evidence_ref: str


@dataclass(frozen=True)
class TelemetryEvent:
    scope: ProjectScope
    source: TelemetrySource
    plane: EvidencePlane
    target_resource_id: str | None
    event_id: str
    observed_at: datetime
    evidence_ref: str
    authorized: bool = True
    # Provider-reported anomaly flag; advisory text never sets this.
    anomaly_observed: bool | None = None


@dataclass(frozen=True)
class RetentionWindow:
    scope: ProjectScope
    source: TelemetrySource
    earliest_available_at: datetime | None
    observed_at: datetime
    evidence_ref: str


@dataclass(frozen=True)
class AdvisoryCompromiseLead:
    advisory_id: str
    alleged_workload_kinds: tuple[WorkloadKind, ...]
    independently_verified: bool


@dataclass(frozen=True)
class SourceChannelStatus:
    source: TelemetrySource
    coverage: ChannelCoverage


@dataclass(frozen=True)
class TelemetryCorrelationAssessment:
    conclusion: CorrelationConclusion
    control_plane_event_count: int
    data_plane_event_count: int
    duplicates_suppressed: int
    channel_statuses: tuple[SourceChannelStatus, ...]
    anomaly_observed: bool
    advisory_compromise_inferred: bool
    reason: str
    conflicting_event_ids: int = 0


def _scope_match(left: ProjectScope, right: ProjectScope) -> bool:
    return left.tenant_id == right.tenant_id and left.project_id == right.project_id


def _fresh(observed_at: datetime, now: datetime, max_age: timedelta) -> bool:
    if observed_at.utcoffset() is None or now.utcoffset() is None:
        return False

    return timedelta(0) <= now - observed_at <= max_age


def _text(value: str | None) -> bool:
    return bool(value and value.strip())


def target_is_resolved(target: TelemetryTarget) -> bool:
    return _text(target.resource_id) and _text(target.evidence_ref)


def _reconcile_events(
    events: Sequence[TelemetryEvent],
    target: TelemetryTarget | None = None,
) -> tuple[tuple[TelemetryEvent, ...], int, dict[TelemetrySource, int]]:
    grouped: dict[tuple[str, str, TelemetrySource, str], list[TelemetryEvent]] = {}
    for event in events:
        if not _text(event.event_id) or (target is not None and not _scope_match(event.scope, target.scope)):
            continue
        key = (event.scope.tenant_id, event.scope.project_id, event.source, event.event_id)
        grouped.setdefault(key, []).append(event)

    accepted: list[TelemetryEvent] = []
    suppressed = 0
    conflicts: dict[TelemetrySource, int] = {}
    for group in grouped.values():
        # Reconcile within the project before filtering down to the resource. A
        # second copy with another target (or none) still invalidates the ID.
        if target is not None and not any(_event_matches_target(event, target) for event in group):
            continue
        representative = group[0]
        if any(event != representative for event in group[1:]):
            source = representative.source
            conflicts[source] = conflicts.get(source, 0) + 1
            continue
        accepted.append(representative)
        suppressed += len(group) - 1

    return tuple(accepted), suppressed, conflicts


def deduplicate_events(events: Sequence[TelemetryEvent]) -> tuple[TelemetryEvent, int]:
    """Return uncontested rows and the number of redundant copies removed from them."""
    accepted, suppressed, _ = _reconcile_events(events)
    return accepted, suppressed


def _event_matches_target(event: TelemetryEvent, target: TelemetryTarget) -> bool:
    if not _scope_match(event.scope, target.scope):
        return False

    return event.target_resource_id is not None and event.target_resource_id == target.resource_id


def _retention_boundary(
    retention_windows: Sequence[RetentionWindow],
    scope: ProjectScope,
    source: TelemetrySource,
    *,
    now: datetime,
    max_age: timedelta,
) -> tuple[datetime | None, ChannelCoverage | None]:
    matching = [
        window for window in retention_windows
        if _scope_match(window.scope, scope) and window.source is source
    ]
    if not matching:
        return None, ChannelCoverage.UNAVAILABLE

    current = [window for window in matching if _fresh(window.observed_at, now, max_age)]
    if not current:
        return None, ChannelCoverage.STALE

    boundaries: set[datetime] = set()
    unusable = False
    for window in current:
        earliest = window.earliest_available_at
        if earliest is None or earliest.utcoffset() is None or earliest > window.observed_at:
            unusable = True
            continue
        boundaries.add(earliest.astimezone(timezone.utc))

    if len(boundaries) > 1:
        return None, ChannelCoverage.CONFLICTING_RETENTION
    if unusable or not boundaries:
        return None, ChannelCoverage.UNAVAILABLE
    return next(iter(boundaries)), None


def assess_source_coverage(
    target: TelemetryTarget,
    source: TelemetrySource,
    scoped_events: Sequence[TelemetryEvent],
    retention_windows: Sequence[RetentionWindow],
    *,
    now: datetime,
    max_age: timedelta,
    conflicting_events: bool = False,
) -> ChannelCoverage:
    matches = [event for event in scoped_events if event.source is source]
    earliest, retention_problem = _retention_boundary(
        retention_windows, target.scope, source, now=now, max_age=max_age,
    )
    if retention_problem is ChannelCoverage.CONFLICTING_RETENTION:
        return retention_problem
    if conflicting_events:
        return ChannelCoverage.CONFLICTING_EVENTS
    if not matches:
        return ChannelCoverage.MISSING

    # Any uncontested unauthorized row makes the channel unauthorized.
    if any(not event.authorized for event in matches):
        return ChannelCoverage.UNAUTHORIZED
    if retention_problem is not None:
        return retention_problem
    if earliest is None:
        return ChannelCoverage.UNAVAILABLE

    # A known retention boundary explains an old event more precisely than freshness alone.
    if any(event.observed_at.utcoffset() is not None and event.observed_at < earliest for event in matches):
        return ChannelCoverage.RETENTION_GAP

    if not any(_fresh(event.observed_at, now, max_age) for event in matches):
        return ChannelCoverage.STALE

    return ChannelCoverage.AUTHORIZED


def correlate_telemetry_evidence(
    target: TelemetryTarget,
    events: Sequence[TelemetryEvent],
    retention_windows: Sequence[RetentionWindow],
    *,
    now: datetime,
    max_age: timedelta,
) -> TelemetryCorrelationAssessment:
    if not target_is_resolved(target):
        return TelemetryCorrelationAssessment(
            CorrelationConclusion.UNRESOLVED_TARGET,
            0,
            0,
            0,
            (),
            False,
            False,
            "target-resource-unresolved",
        )

    unique, suppressed, conflicted = _reconcile_events(events, target)

    control_count = sum(1 for event in unique if event.plane is EvidencePlane.CONTROL_PLANE)
    data_count = sum(1 for event in unique if event.plane is EvidencePlane.DATA_PLANE)

    required = REQUIRED_SOURCES.get(target.workload_kind, ())
    statuses: list[SourceChannelStatus] = []

    for source in required:
        coverage = assess_source_coverage(
            target,
            source,
            unique,
            retention_windows,
            now=now,
            max_age=max_age,
            conflicting_events=source in conflicted,
        )
        statuses.append(SourceChannelStatus(source, coverage))

    anomaly = any(
        event.anomaly_observed is True and event.authorized and _fresh(event.observed_at, now, max_age)
        for event in unique
    )

    authorized_channels = [status for status in statuses if status.coverage is ChannelCoverage.AUTHORIZED]
    missing_or_worse = [
        status
        for status in statuses
        if status.coverage
        not in (ChannelCoverage.AUTHORIZED, ChannelCoverage.MISSING)
    ]

    if not statuses:
        conclusion = CorrelationConclusion.INSUFFICIENT_EVIDENCE
        reason = "no-required-channels-defined"
    elif any(status.coverage in (ChannelCoverage.CONFLICTING_EVENTS, ChannelCoverage.CONFLICTING_RETENTION)
             for status in statuses):
        conclusion = CorrelationConclusion.PARTIAL
        reason = "conflicting-telemetry-evidence"
    elif any(status.coverage is ChannelCoverage.MISSING for status in statuses):
        conclusion = CorrelationConclusion.PARTIAL
        reason = "missing-required-channel"
    elif missing_or_worse:
        conclusion = CorrelationConclusion.PARTIAL
        reason = "retention-or-authorization-gap"
    elif len(authorized_channels) == len(statuses):
        conclusion = CorrelationConclusion.CORRELATED
        reason = "all-required-channels-authorized"
    else:
        conclusion = CorrelationConclusion.INSUFFICIENT_EVIDENCE
        reason = "channel-assessment-incomplete"

    return TelemetryCorrelationAssessment(
        conclusion,
        control_count,
        data_count,
        suppressed,
        tuple(statuses),
        anomaly,
        False,
        reason,
        conflicting_event_ids=sum(conflicted.values()),
    )


def correlate_advisory_compromise_lead(
    target: TelemetryTarget,
    assessment: TelemetryCorrelationAssessment,
    lead: AdvisoryCompromiseLead,
) -> tuple[bool, bool]:
    """Match advisory workload scope only; never assert compromise from advisory text alone."""

    if lead.alleged_workload_kinds and target.workload_kind not in lead.alleged_workload_kinds:
        return False, False

    matched = lead.independently_verified and assessment.conclusion is not CorrelationConclusion.UNRESOLVED_TARGET

    compromise_asserted = matched and assessment.anomaly_observed and lead.independently_verified

    return matched, compromise_asserted


def scope_is_authorized(target: TelemetryTarget, tenant_id: str, project_id: str) -> bool:
    try:
        UUID(tenant_id)
    except (TypeError, ValueError, AttributeError):
        return False

    if not project_id:
        return False

    return _scope_match(target.scope, ProjectScope(tenant_id, project_id))
