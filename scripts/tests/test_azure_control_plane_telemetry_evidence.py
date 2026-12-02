"""Deterministic #8239 regressions for control-plane and managed-identity telemetry."""
from __future__ import annotations

from dataclasses import replace
from datetime import datetime, timedelta, timezone
import unittest

from scripts.integration.azure_control_plane_telemetry_evidence import (
    AdvisoryCompromiseLead,
    ChannelCoverage,
    CorrelationConclusion,
    EvidencePlane,
    ProjectScope,
    RetentionWindow,
    TelemetryEvent,
    TelemetrySource,
    TelemetryTarget,
    WorkloadKind,
    correlate_advisory_compromise_lead,
    correlate_telemetry_evidence,
    deduplicate_events,
    scope_is_authorized,
)

TENANT = "cd2284f3-9ff0-42bf-97a2-2a8f1821f94f"
OTHER_TENANT = "dee9f3ec-9b53-412f-9893-5a5a89079650"
PROJECT = "project-1"
RESOURCE = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.DevTestLab/labs/lab1"
T0 = datetime(2026, 11, 27, 12, tzinfo=timezone.utc)
MAX_AGE = timedelta(hours=24)
SCOPE = ProjectScope(TENANT, PROJECT)


def target(*, resource_id: str | None = RESOURCE) -> TelemetryTarget:
    return TelemetryTarget(SCOPE, WorkloadKind.DEVTEST_LABS, resource_id, "target-evidence-1")


def activity(event_id: str, *, at: datetime | None = None, **kwargs) -> TelemetryEvent:
    return TelemetryEvent(
        SCOPE,
        TelemetrySource.ACTIVITY_LOG,
        EvidencePlane.CONTROL_PLANE,
        RESOURCE,
        event_id,
        at or T0,
        "activity-evidence",
        **kwargs,
    )


def diagnostic(event_id: str, *, at: datetime | None = None, **kwargs) -> TelemetryEvent:
    return TelemetryEvent(
        SCOPE,
        TelemetrySource.RESOURCE_DIAGNOSTIC,
        EvidencePlane.DATA_PLANE,
        RESOURCE,
        event_id,
        at or T0,
        "diag-evidence",
        **kwargs,
    )


def retention(source: TelemetrySource, earliest: datetime | None = None) -> RetentionWindow:
    return RetentionWindow(SCOPE, source, earliest, T0, "retention-evidence")


class ControlPlaneTelemetryEvidenceTests(unittest.TestCase):
    def test_unresolved_target(self):
        result = correlate_telemetry_evidence(
            target(resource_id=None),
            (),
            (),
            now=T0 + timedelta(hours=1),
            max_age=MAX_AGE,
        )
        self.assertIs(CorrelationConclusion.UNRESOLVED_TARGET, result.conclusion)

    def test_missing_diagnostics_partial_correlation(self):
        events = (activity("a1"),)
        windows = (
            retention(TelemetrySource.ACTIVITY_LOG, T0 - timedelta(days=30)),
            retention(TelemetrySource.RESOURCE_DIAGNOSTIC, T0 - timedelta(days=30)),
        )
        result = correlate_telemetry_evidence(
            target(),
            events,
            windows,
            now=T0 + timedelta(hours=1),
            max_age=MAX_AGE,
        )
        self.assertIs(CorrelationConclusion.PARTIAL, result.conclusion)
        self.assertEqual(1, result.control_plane_event_count)
        self.assertEqual(0, result.data_plane_event_count)
        diag = next(s for s in result.channel_statuses if s.source is TelemetrySource.RESOURCE_DIAGNOSTIC)
        self.assertIs(ChannelCoverage.MISSING, diag.coverage)

    def test_duplicate_events_suppressed(self):
        events = (
            activity("dup"),
            activity("dup"),
            diagnostic("d1"),
        )
        deduped, suppressed = deduplicate_events(events)
        self.assertEqual(2, len(deduped))
        self.assertEqual(1, suppressed)

    def test_conflicting_copies_cannot_contribute_coverage_or_anomalies(self):
        original = activity("contested")
        windows = (
            retention(TelemetrySource.ACTIVITY_LOG, T0 - timedelta(days=30)),
            retention(TelemetrySource.RESOURCE_DIAGNOSTIC, T0 - timedelta(days=30)),
        )
        for changed in (
            replace(original, anomaly_observed=True),
            replace(original, authorized=False, anomaly_observed=True),
            replace(original, observed_at=T0 - timedelta(seconds=1), anomaly_observed=True),
        ):
            with self.subTest(changed=changed):
                for copies in ((original, original, changed), (changed, original, original)):
                    result = correlate_telemetry_evidence(
                        target(), (*copies, diagnostic("d1")), windows, now=T0, max_age=MAX_AGE,
                    )
                    self.assertIs(CorrelationConclusion.PARTIAL, result.conclusion)
                    self.assertEqual("conflicting-telemetry-evidence", result.reason)
                    self.assertIs(ChannelCoverage.CONFLICTING_EVENTS, result.channel_statuses[0].coverage)
                    self.assertEqual(1, result.conflicting_event_ids)
                    self.assertEqual(0, result.control_plane_event_count)
                    self.assertEqual(1, result.data_plane_event_count)
                    self.assertFalse(result.anomaly_observed)
                    self.assertEqual(((), 0), deduplicate_events(copies))

    def test_event_id_conflicts_are_detected_before_filtering_to_the_target(self):
        original = activity("contested", anomaly_observed=True)
        windows = (retention(TelemetrySource.ACTIVITY_LOG, T0 - timedelta(days=30)),)
        for other in (RESOURCE + "-elsewhere", None):
            with self.subTest(other_target=other):
                copy = replace(original, target_resource_id=other, anomaly_observed=False)
                results = [
                    correlate_telemetry_evidence(target(), events, windows, now=T0, max_age=MAX_AGE)
                    for events in ((original, copy), (copy, original))
                ]
                self.assertEqual(*results)
                self.assertIs(ChannelCoverage.CONFLICTING_EVENTS, results[0].channel_statuses[0].coverage)
                self.assertEqual(1, results[0].conflicting_event_ids)
                self.assertEqual(0, results[0].control_plane_event_count)
                self.assertFalse(results[0].anomaly_observed)

    def test_reused_ids_in_other_scopes_or_sources_do_not_create_conflicts(self):
        original = activity("reused")
        sibling = diagnostic("reused")
        windows = (
            retention(TelemetrySource.ACTIVITY_LOG, T0 - timedelta(days=30)),
            retention(TelemetrySource.RESOURCE_DIAGNOSTIC, T0 - timedelta(days=30)),
        )
        result = correlate_telemetry_evidence(
            target(),
            (original, sibling,
             replace(original, scope=replace(SCOPE, tenant_id=OTHER_TENANT), anomaly_observed=True),
             replace(original, scope=replace(SCOPE, project_id="another"), anomaly_observed=True)),
            windows, now=T0, max_age=MAX_AGE,
        )
        self.assertIs(CorrelationConclusion.CORRELATED, result.conclusion)
        self.assertEqual(0, result.conflicting_event_ids)
        self.assertEqual(1, result.control_plane_event_count)
        self.assertEqual(1, result.data_plane_event_count)
        self.assertFalse(result.anomaly_observed)

    def test_conflicting_current_retention_boundaries_are_order_independent(self):
        event = activity("a1", at=T0 - timedelta(hours=1))
        early = retention(TelemetrySource.ACTIVITY_LOG, T0 - timedelta(days=30))
        late = replace(early, earliest_available_at=T0 - timedelta(minutes=30), evidence_ref="another")
        diag_window = retention(TelemetrySource.RESOURCE_DIAGNOSTIC, T0 - timedelta(days=30))
        for observations in ((early, late), (late, early)):
            result = correlate_telemetry_evidence(
                target(), (event, diagnostic("d1")), (*observations, diag_window), now=T0, max_age=MAX_AGE,
            )
            self.assertIs(CorrelationConclusion.PARTIAL, result.conclusion)
            self.assertEqual("conflicting-telemetry-evidence", result.reason)
            self.assertIs(ChannelCoverage.CONFLICTING_RETENTION, result.channel_statuses[0].coverage)
            self.assertIs(ChannelCoverage.AUTHORIZED, result.channel_statuses[1].coverage)

    def test_equivalent_current_boundaries_do_not_conflict_with_old_or_foreign_records(self):
        oldest = T0 - timedelta(days=30)
        current = retention(TelemetrySource.ACTIVITY_LOG, oldest)
        agreeing = replace(current, earliest_available_at=oldest.astimezone(timezone(timedelta(hours=1))),
                            observed_at=T0 - timedelta(minutes=10), evidence_ref="another")
        stale = replace(current, earliest_available_at=oldest - timedelta(days=1),
                        observed_at=T0 - timedelta(days=2))
        foreign = replace(current, scope=replace(SCOPE, project_id="another"), earliest_available_at=T0)
        diag_window = retention(TelemetrySource.RESOURCE_DIAGNOSTIC, T0 - timedelta(days=30))
        windows = (stale, foreign, current, agreeing, diag_window)
        for order in (windows, tuple(reversed(windows))):
            result = correlate_telemetry_evidence(
                target(), (activity("a1"), diagnostic("d1")), order, now=T0, max_age=MAX_AGE,
            )
            self.assertIs(CorrelationConclusion.CORRELATED, result.conclusion)
            self.assertIs(ChannelCoverage.AUTHORIZED, result.channel_statuses[0].coverage)

    def test_an_unusable_current_boundary_cannot_be_hidden_by_a_usable_record(self):
        usable = retention(TelemetrySource.ACTIVITY_LOG, T0 - timedelta(days=30))
        unusable = replace(usable, earliest_available_at=None)
        for windows in ((usable, unusable), (unusable, usable)):
            result = correlate_telemetry_evidence(
                target(), (activity("a1"),), windows, now=T0, max_age=MAX_AGE,
            )
            self.assertIs(ChannelCoverage.UNAVAILABLE, result.channel_statuses[0].coverage)

    def test_retention_gap_partial(self):
        events = (
            activity("a1", at=T0 - timedelta(days=40)),
            diagnostic("d1", at=T0),
        )
        windows = (
            retention(TelemetrySource.ACTIVITY_LOG, T0 - timedelta(days=30)),
            retention(TelemetrySource.RESOURCE_DIAGNOSTIC, T0 - timedelta(days=30)),
        )
        result = correlate_telemetry_evidence(
            target(),
            events,
            windows,
            now=T0 + timedelta(hours=1),
            max_age=MAX_AGE,
        )
        activity_status = next(s for s in result.channel_statuses if s.source is TelemetrySource.ACTIVITY_LOG)
        self.assertIs(ChannelCoverage.RETENTION_GAP, activity_status.coverage)
        self.assertIs(CorrelationConclusion.PARTIAL, result.conclusion)

    def test_old_event_inside_retention_is_stale_not_a_retention_gap(self):
        result = correlate_telemetry_evidence(
            target(),
            (activity("inside-retention", at=T0 - timedelta(days=2)), diagnostic("d1")),
            (retention(TelemetrySource.ACTIVITY_LOG, T0 - timedelta(days=30)),
             retention(TelemetrySource.RESOURCE_DIAGNOSTIC, T0 - timedelta(days=30))),
            now=T0,
            max_age=MAX_AGE,
        )
        self.assertIs(ChannelCoverage.STALE, result.channel_statuses[0].coverage)

    def test_unbound_and_future_events_cannot_establish_current_target_coverage(self):
        result = correlate_telemetry_evidence(
            target(),
            (replace(activity("unbound", anomaly_observed=True), target_resource_id=None),
             diagnostic("future", at=T0 + timedelta(minutes=1), anomaly_observed=True)),
            (retention(TelemetrySource.ACTIVITY_LOG, T0 - timedelta(days=30)),
             retention(TelemetrySource.RESOURCE_DIAGNOSTIC, T0 - timedelta(days=30))),
            now=T0,
            max_age=MAX_AGE,
        )
        self.assertIs(CorrelationConclusion.PARTIAL, result.conclusion)
        self.assertIs(ChannelCoverage.MISSING, result.channel_statuses[0].coverage)
        self.assertIs(ChannelCoverage.STALE, result.channel_statuses[1].coverage)
        self.assertEqual(0, result.control_plane_event_count)
        self.assertFalse(result.anomaly_observed)

    def test_retention_metadata_without_a_usable_boundary_is_unavailable(self):
        for earliest in (None, T0.replace(tzinfo=None), T0 + timedelta(minutes=1)):
            with self.subTest(earliest=earliest):
                result = correlate_telemetry_evidence(
                    target(),
                    (activity("a1"),),
                    (retention(TelemetrySource.ACTIVITY_LOG, earliest),),
                    now=T0,
                    max_age=MAX_AGE,
                )
                self.assertIs(ChannelCoverage.UNAVAILABLE, result.channel_statuses[0].coverage)

    def test_correlated_when_all_channels_authorized(self):
        events = (activity("a1"), diagnostic("d1", anomaly_observed=True))
        windows = (
            retention(TelemetrySource.ACTIVITY_LOG, T0 - timedelta(days=30)),
            retention(TelemetrySource.RESOURCE_DIAGNOSTIC, T0 - timedelta(days=30)),
        )
        result = correlate_telemetry_evidence(
            target(),
            events,
            windows,
            now=T0 + timedelta(hours=1),
            max_age=MAX_AGE,
        )
        self.assertIs(CorrelationConclusion.CORRELATED, result.conclusion)
        self.assertTrue(result.anomaly_observed)
        self.assertFalse(result.advisory_compromise_inferred)

    def test_advisory_never_asserts_compromise_without_verified_anomaly(self):
        events = (activity("a1"), diagnostic("d1"))
        windows = (
            retention(TelemetrySource.ACTIVITY_LOG, T0 - timedelta(days=30)),
            retention(TelemetrySource.RESOURCE_DIAGNOSTIC, T0 - timedelta(days=30)),
        )
        assessment = correlate_telemetry_evidence(
            target(),
            events,
            windows,
            now=T0 + timedelta(hours=1),
            max_age=MAX_AGE,
        )
        lead_unverified = AdvisoryCompromiseLead("adv-1", (WorkloadKind.DEVTEST_LABS,), False)
        matched, compromise = correlate_advisory_compromise_lead(target(), assessment, lead_unverified)
        self.assertFalse(matched)
        self.assertFalse(compromise)

        lead_verified_no_anomaly = AdvisoryCompromiseLead("adv-2", (WorkloadKind.DEVTEST_LABS,), True)
        matched2, compromise2 = correlate_advisory_compromise_lead(target(), assessment, lead_verified_no_anomaly)
        self.assertTrue(matched2)
        self.assertFalse(compromise2)

    def test_tenant_scope_isolation(self):
        self.assertTrue(scope_is_authorized(target(), TENANT, PROJECT))
        self.assertFalse(scope_is_authorized(target(), OTHER_TENANT, PROJECT))


if __name__ == "__main__":
    unittest.main()
