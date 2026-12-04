"""Offline acceptance specification. Not a product comparator or evidence producer."""

import unittest
from dataclasses import dataclass, replace


@dataclass(frozen=True)
class Scope:
    tenant: str = "tenant-a"
    workspace: str = "workspace-a"
    project: str = "project-a"
    product: str = "SecureNow"
    boundary: str = "reviewed-boundary-v1"


@dataclass(frozen=True)
class Projection:
    score: str = "score-v1"
    policy: str = "policy-v1"
    identity: str = "identity-v1"
    criticality: str = "criticality-v1"
    coverage_semantics: str = "coverage-v1"


@dataclass(frozen=True)
class Support:
    scenario: str
    asset: str
    severity: str
    path: str


@dataclass(frozen=True)
class Observation:
    capture: str
    effective_day: int
    sealed_pin: str
    complete: bool = True
    supports: tuple[Support, ...] = ()
    scope: Scope = Scope()
    projection: Projection = Projection()


def group_exposures(observation):
    """One exact scenario/asset per observation, with all distinct path citations."""
    groups = {}
    for support in observation.supports:
        key = (support.scenario, support.asset)
        severity, paths = groups.setdefault(key, (support.severity, set()))
        if severity != support.severity:
            return None
        paths.add(support.path)
    return {key: (severity, frozenset(paths)) for key, (severity, paths) in groups.items()}


def classify_pair(accepted, observed):
    """Model the agreement in the acceptance document, without producing a delta."""
    if accepted.scope != observed.scope:
        return "incomparable_scope"
    if accepted.projection != observed.projection:
        return "incomparable_projection"

    before = group_exposures(accepted)
    after = group_exposures(observed)
    if accepted.capture == observed.capture:
        # The sealed pin represents canonical bytes, not the order of deliveries.
        same = (accepted.sealed_pin, accepted.effective_day, accepted.complete, before) == (
            observed.sealed_pin, observed.effective_day, observed.complete, after
        ) and (before is not None or accepted.supports == observed.supports)
        return "duplicate" if same else "integrity_conflict"
    if not accepted.complete or not observed.complete or before is None or after is None:
        return "unknown"
    if observed.effective_day <= accepted.effective_day:
        return "no_forward_transition"
    return "comparison_eligible"


class PostureBaselineAcceptanceTests(unittest.TestCase):
    first_path = Support("exposure-a", "asset-a", "high", "path-one")
    second_path = replace(first_path, path="path-two")
    base = Observation("capture-1", 1, "sealed-pin-1", supports=(first_path,))
    later = Observation("capture-2", 2, "sealed-pin-2", supports=(first_path, second_path))

    def test_duplicate_capture_delivery_is_not_a_second_observation(self):
        replay = replace(self.later, supports=(self.second_path, self.first_path, self.first_path))
        self.assertEqual("duplicate", classify_pair(self.later, replay))
        self.assertEqual({("exposure-a", "asset-a"): ("high", {"path-one", "path-two"})},
                         group_exposures(replay))

    def test_conflicting_content_under_the_same_capture_key_is_never_a_replacement(self):
        for conflict in (replace(self.base, sealed_pin="another-pin"),
                         replace(self.base, effective_day=4),
                         replace(self.base, complete=False),
                         replace(self.base, supports=())):
            with self.subTest(conflict=conflict):
                self.assertEqual("integrity_conflict", classify_pair(self.base, conflict))

    def test_each_projection_axis_can_make_unchanged_inventory_incomparable(self):
        for axis in ("score", "policy", "identity", "criticality", "coverage_semantics"):
            for observation in (self.base, replace(self.later, supports=self.base.supports)):
                with self.subTest(axis=axis, capture=observation.capture):
                    projected = replace(observation, projection=replace(observation.projection, **{axis: "v2"}))
                    self.assertEqual("incomparable_projection", classify_pair(self.base, projected))

    def test_scope_axes_are_not_cross_compared_even_for_the_same_capture(self):
        for axis in ("tenant", "workspace", "project", "product", "boundary"):
            with self.subTest(axis=axis):
                wrong_scope = replace(self.base, scope=replace(self.base.scope, **{axis: "foreign"}))
                self.assertEqual("incomparable_scope", classify_pair(self.base, wrong_scope))

    def test_partial_empty_inventory_and_conflicting_support_are_not_recovery(self):
        absent_but_partial = replace(self.later, complete=False, supports=())
        conflicting = replace(self.later, supports=(self.first_path, replace(self.second_path, severity="low")))
        self.assertEqual("unknown", classify_pair(self.base, absent_but_partial))
        self.assertEqual("unknown", classify_pair(self.base, conflicting))
        self.assertEqual("unknown", classify_pair(replace(self.base, complete=False), self.later))

    def test_late_older_capture_or_equal_effective_time_does_not_advance_the_baseline(self):
        for day in (0, 1):
            with self.subTest(day=day):
                self.assertEqual("no_forward_transition",
                                 classify_pair(self.base, replace(self.later, effective_day=day)))

    def test_overlapping_paths_do_not_add_exposures_but_distinct_assets_and_scenarios_do(self):
        other_asset = replace(self.first_path, asset="asset-b")
        other_scenario = replace(self.first_path, scenario="exposure-b")
        observed = replace(self.later, supports=(*self.later.supports, other_asset, other_scenario))
        self.assertEqual("comparison_eligible", classify_pair(self.base, observed))
        self.assertEqual({("exposure-a", "asset-a"): ("high", {"path-one", "path-two"}),
                          ("exposure-a", "asset-b"): ("high", {"path-one"}),
                          ("exposure-b", "asset-a"): ("high", {"path-one"})}, group_exposures(observed))

    def test_complete_empty_later_capture_is_eligible_but_does_not_reset_the_baseline(self):
        complete_empty = replace(self.later, supports=())
        self.assertEqual("comparison_eligible", classify_pair(self.base, complete_empty))
        self.assertEqual({("exposure-a", "asset-a"): ("high", {"path-one"})}, group_exposures(self.base))
