"""Read-only reference adapter for Azure Machine Configuration baseline evidence.

Inputs are facts already resolved by a trusted, entitled, project-scoped reader.
These DTOs do not authenticate Azure records or confer product authority. There
is no collector, endpoint, execution, state transition or Azure SDK here.
"""
from __future__ import annotations

from dataclasses import dataclass, field
from datetime import datetime, timedelta
from enum import Enum
from typing import Mapping, Sequence
from uuid import UUID

from scripts.integration.fnd014_isolated_dry_run import (
    DryRunAuthorization, RemediationStep, simulate_remediation,
)
from scripts.integration.fnd015_rollback_planner import (
    RollbackPlanningDecision, plan_rollout_and_rollback,
)
from scripts.integration.fnd016_isolated_recovery_rehearsal import remediation_steps_sha256


class Eligibility(Enum):
    ELIGIBLE = "eligible"
    AUDIT_ONLY = "configured-audit-only"
    NOT_APPLICABLE = "not-applicable"
    RECALCULATION_REQUIRED = "recalculation-required"
    BLOCKED = "blocked"
    UNKNOWN = "unknown"


class Compliance(Enum):
    COMPLIANT = "compliant"
    NONCOMPLIANT = "noncompliant"
    UNKNOWN = "unknown"


class TaskStatus(Enum):
    SUCCEEDED = "succeeded-for-machine"
    FAILED = "failed-for-machine"
    PENDING = "pending-for-machine"


class EffectiveMode(Enum):
    REMEDIATE = "remediate"
    AUDIT = "audit"
    DISABLED = "disabled"


class RestorationStatus(Enum):
    PASSED = "passed"
    FAILED = "failed"
    INCONCLUSIVE = "inconclusive"


@dataclass(frozen=True)
class MachineTarget:
    tenant_id: str
    project_id: str
    assignment_id: str
    machine_id: str


@dataclass(frozen=True)
class SettingTarget(MachineTarget):
    setting_id: str

    @property
    def machine(self) -> MachineTarget:
        return MachineTarget(self.tenant_id, self.project_id, self.assignment_id, self.machine_id)


@dataclass(frozen=True)
class PolicyFacts:
    target: SettingTarget
    revision: str
    effective_at: datetime
    platform: str
    effect: str | None
    mode: str | None
    remediation_locations: tuple[str, ...] | None
    machine_location: str | None
    existing_machine: bool | None
    applies: bool | None
    supported: bool | None
    prerequisites_met: bool | None
    desired_value: str | None = field(repr=False)
    evidence_ref: str
    # None means the scoped history confirms no location edit requiring recalculation.
    locations_changed_at: datetime | None = None


@dataclass(frozen=True)
class MachineTask:
    """Per-machine deployment result, not the task's aggregate job status."""
    target: MachineTarget
    revision: str
    processed_at: datetime
    status: TaskStatus
    evidence_ref: str


@dataclass(frozen=True)
class GuestSettingReport:
    target: SettingTarget
    revision: str
    snapshot_ref: str
    evidence_ref: str
    observed_at: datetime
    # None is a positively observed absence. No report represents missing evidence.
    value: str | None = field(repr=False)


@dataclass(frozen=True)
class Assessment:
    eligibility: Eligibility
    reason: str
    compliance: Compliance


def _text(value: object) -> bool:
    return isinstance(value, str) and bool(value.strip())


def _time(value: datetime) -> bool:
    return isinstance(value, datetime) and value.utcoffset() is not None


def _fresh(observed: datetime, after: datetime, now: datetime, max_age: timedelta) -> bool:
    return (_time(observed) and _time(after) and _time(now)
            and max_age > timedelta(0) and after < observed <= now
            and now - observed <= max_age)


def _target_valid(target: SettingTarget) -> bool:
    return all(_text(value) for value in (target.tenant_id, target.project_id,
        target.assignment_id, target.machine_id, target.setting_id))


def _task_is_current(facts: PolicyFacts, task: MachineTask | None,
                     floor: datetime, now: datetime) -> bool:
    return (task is not None and task.target == facts.target.machine
            and task.revision == facts.revision and _text(task.evidence_ref)
            and isinstance(task.status, TaskStatus) and _time(task.processed_at)
            and floor < task.processed_at <= now)


def _eligibility(facts: PolicyFacts, task: MachineTask | None,
                 current_task: bool) -> tuple[Eligibility, str]:
    effect = facts.effect.strip().casefold() if _text(facts.effect) else None
    mode = facts.mode.strip().casefold() if _text(facts.mode) else None
    if facts.applies is False or mode == "excluded":
        return Eligibility.NOT_APPLICABLE, "outside-scope-exempt-or-excluded"
    if facts.applies is not True:
        return Eligibility.UNKNOWN, "assignment-applicability-unknown"
    # On existing machines location edits don't update the effective assignment,
    # including when the new list is empty or the machine's location was removed.
    if facts.locations_changed_at is not None:
        if type(facts.existing_machine) is not bool:
            return Eligibility.UNKNOWN, "machine-lifecycle-unknown"
        if facts.existing_machine and not (current_task and task.status is TaskStatus.SUCCEEDED):
            return Eligibility.RECALCULATION_REQUIRED, "current-location-change-not-recalculated"
    if effect == "auditifnotexists" or mode == "audit":
        return Eligibility.AUDIT_ONLY, "effect-or-setting-audits"
    locations = facts.remediation_locations
    if locations == ():
        return Eligibility.AUDIT_ONLY, "no-remediation-locations"
    if not isinstance(locations, tuple) or not all(_text(location) for location in locations):
        return Eligibility.UNKNOWN, "remediation-locations-unknown"
    if not _text(facts.machine_location):
        return Eligibility.UNKNOWN, "machine-location-unknown"
    if facts.machine_location.strip().casefold() not in {
            location.strip().casefold() for location in locations}:
        return Eligibility.AUDIT_ONLY, "location-not-targeted"
    if effect != "deployifnotexists" or mode != "remediate":
        return Eligibility.UNKNOWN, "effect-or-setting-mode-unknown"
    if not _text(facts.platform) or facts.platform.strip().casefold() not in {"windows", "linux"}:
        return Eligibility.UNKNOWN, "platform-unknown-or-unmodeled"
    if facts.supported is False or facts.prerequisites_met is False:
        return Eligibility.BLOCKED, "setting-unsupported-or-prerequisites-unmet"
    if facts.supported is not True or facts.prerequisites_met is not True:
        return Eligibility.UNKNOWN, "support-or-prerequisites-unknown"
    if type(facts.existing_machine) is not bool:
        return Eligibility.UNKNOWN, "machine-lifecycle-unknown"
    if facts.existing_machine:
        if task is None:
            return Eligibility.AUDIT_ONLY, "existing-machine-needs-remediation-task"
        if not current_task:
            return Eligibility.UNKNOWN, "no-current-scoped-machine-task-evidence"
        if task.status is not TaskStatus.SUCCEEDED:
            return Eligibility.BLOCKED, "machine-task-did-not-succeed"
    return Eligibility.ELIGIBLE, "controls-permit-remediation"


def _report_current(facts: PolicyFacts, report: GuestSettingReport | None,
                    floor: datetime, now: datetime, max_age: timedelta) -> bool:
    return (report is not None and report.target == facts.target
            and report.revision == facts.revision
            and _text(report.snapshot_ref) and _text(report.evidence_ref)
            and (report.value is None or isinstance(report.value, str))
            and _fresh(report.observed_at, floor, now, max_age))


def assess_setting(facts: PolicyFacts, *, task: MachineTask | None,
                   report: GuestSettingReport | None, now: datetime,
                   max_age: timedelta) -> Assessment:
    """Assess configured eligibility separately from a current guest setting read."""
    times = (facts.effective_at,) if facts.locations_changed_at is None else (
        facts.effective_at, facts.locations_changed_at)
    if (not _target_valid(facts.target) or not _text(facts.revision)
            or not _text(facts.evidence_ref) or not _time(now) or any(not _time(time) or time > now for time in times)):
        return Assessment(Eligibility.UNKNOWN, "invalid-policy-evidence", Compliance.UNKNOWN)
    floor = max(times)
    current_task = _task_is_current(facts, task, floor, now)
    eligibility, reason = _eligibility(facts, task, current_task)
    if facts.existing_machine is True and current_task and task.status is TaskStatus.SUCCEEDED:
        floor = task.processed_at
    compliance = Compliance.UNKNOWN
    if (facts.applies is True and eligibility is not Eligibility.NOT_APPLICABLE
            and isinstance(facts.desired_value, str)
            and _report_current(facts, report, floor, now, max_age)):
        compliance = (Compliance.COMPLIANT if report.value == facts.desired_value
                      else Compliance.NONCOMPLIANT)
    return Assessment(eligibility, reason, compliance)


@dataclass(frozen=True)
class ProposedChange:
    facts: PolicyFacts
    task: MachineTask | None
    before: GuestSettingReport


@dataclass(frozen=True)
class MachineBaselinePlan:
    tenant_id: str
    project_id: str
    proposal_id: str
    planner_id: str
    source_snapshot_ref: str
    assignment_id: str
    # Store with scoped evidence, not in the proposal text or logs.
    restoration_targets: tuple[tuple[SettingTarget, RemediationStep], ...] = field(repr=False)
    proposal: dict[str, object]
    rollout_plan: Mapping[str, object]
    planned_at: datetime

    @property
    def inverse_steps_sha256(self) -> str:
        return remediation_steps_sha256(tuple(step for _, step in self.restoration_targets))


def _uuid(value: str) -> bool:
    try:
        return str(UUID(value)) == value and UUID(value).int != 0
    except (TypeError, ValueError, AttributeError):
        return False


def propose_machine_baseline_remediation(
    changes: Sequence[ProposedChange], *, tenant_id: str, project_id: str,
    planner_id: str, proposal_id: str, finding_refs: Sequence[str],
    deployment_policy_ref: str, simulation_decision: DryRunAuthorization,
    planning_decision: RollbackPlanningDecision, now: datetime, max_age: timedelta,
) -> MachineBaselinePlan | None:
    """Produce an inert FND-007 proposal only from an allowed, complete plan."""
    if (not _uuid(tenant_id) or not _uuid(proposal_id) or not _text(project_id)
            or not _text(planner_id) or not _text(deployment_policy_ref)
            or not finding_refs or any(not _text(ref) for ref in finding_refs)
            or not 0 < len(changes) <= 100):
        return None
    before_snapshot = changes[0].before.snapshot_ref
    policy = (changes[0].facts.target.assignment_id, changes[0].facts.revision)
    evidence_refs = set()
    source: dict[str, dict[str, str]] = {}
    targets: dict[tuple[str, str], SettingTarget] = {}
    steps: list[RemediationStep] = []
    for change in changes:
        facts, before = change.facts, change.before
        target = facts.target
        key = (target.machine_id, target.setting_id)
        if ((target.tenant_id, target.project_id) != (tenant_id, project_id)
                or (target.assignment_id, facts.revision) != policy
                or key in targets or before.snapshot_ref != before_snapshot):
            return None
        assessment = assess_setting(facts, task=change.task, report=before,
                                    now=now, max_age=max_age)
        if (assessment.eligibility is not Eligibility.ELIGIBLE
                or assessment.compliance is not Compliance.NONCOMPLIANT):
            return None
        targets[key] = target
        properties = source.setdefault(target.machine_id, {})
        if before.value is not None:
            properties[target.setting_id] = before.value
        steps.append(RemediationStep("set-property", *key, before.value, facts.desired_value))
        evidence_refs.update((facts.evidence_ref, before.evidence_ref))
        if facts.existing_machine is True and change.task is not None:
            evidence_refs.add(change.task.evidence_ref)
    steps.sort(key=lambda step: (step.resource_id, step.key))
    evidence = sorted(evidence_refs)
    dry_run = simulate_remediation(source, steps, principal_id=planner_id,
        tenant_id=tenant_id, project_id=project_id, proposal_id=proposal_id,
        decision=simulation_decision)
    rollout = plan_rollout_and_rollback(dry_run, tenant_id=tenant_id,
        proposal_id=proposal_id, evidence_refs=evidence,
        deployment_policy_ref=deployment_policy_ref, decision=planning_decision)
    if rollout.status != "planned" or rollout.document is None:
        return None
    restoration_targets = tuple((targets[(step.resource_id, step.key)], step)
                                for step in rollout.inverse_steps)
    proposal = {
        "schemaVersion": "1.0.0", "proposalId": proposal_id, "tenantId": tenant_id,
        "findingRefs": sorted(set(finding_refs)), "evidenceRefs": evidence,
        "proposalStatus": "proposed", "changeType": "policy",
        "affectedResources": sorted(source),
        "sourceSnapshotRef": before_snapshot,
        "preconditions": [
            "Recheck assignment scope, prerequisites and current per-machine deployment results.",
            "Resolve the scoped prior values and recheck the approved plan before any external change.",
        ],
        "blastRadius": {"assessment": "unknown", "dependentResources": [],
                        "notes": "Only the listed setting targets were modeled; review dependencies separately."},
        "expectedOutcome": "Targeted guest settings converge to the reviewed baseline values.",
        "rollbackPlan": {
            "strategy": "manual",
            "steps": [
                "Stop enforcement for the affected settings and verify effective assignments; "
                "recalculate existing machines after a remediation-location change.",
                "Separately restore each captured prior value (including verified absence) "
                "using the scoped inverse plan associated with this proposal.",
            ],
            "limitations": "Stopping policy remediation does not restore OS configuration.",
        },
        "verificationPlan": [
            "Read later guest-setting results independently of Azure task completion.",
            "After rollback, independently check enforcement stopped and every prior setting was restored.",
        ],
    }
    return MachineBaselinePlan(tenant_id, project_id, proposal_id, planner_id,
                               before_snapshot, policy[0], restoration_targets, proposal,
                               rollout.document, now)


@dataclass(frozen=True)
class RestorationAttempt:
    tenant_id: str
    project_id: str
    proposal_id: str
    attempt_ref: str
    assignment_id: str
    execution_snapshot_ref: str
    inverse_steps_sha256: str
    change_actor_id: str
    restore_actor_id: str
    completed_at: datetime


@dataclass(frozen=True)
class RestorationObservation:
    target: SettingTarget
    attempt_ref: str
    snapshot_ref: str
    evidence_ref: str
    verifier_id: str
    observed_at: datetime
    effective_mode: EffectiveMode | None
    # None means confirmed absent, never an omitted payload.
    value: str | None = field(repr=False)


@dataclass(frozen=True)
class RestorationResult:
    outcome: RestorationStatus
    settings: tuple[tuple[SettingTarget, RestorationStatus], ...]


def verify_machine_baseline_restoration(
    plan: MachineBaselinePlan, attempt: RestorationAttempt,
    observations: Sequence[RestorationObservation], *, independent_verifier_id: str,
    now: datetime, max_age: timedelta,
) -> RestorationResult:
    """Compare independently observed values to the scoped prior state.

    The caller must resolve the pinned plan, attempt, allowed verifier identity
    and observation provenance, not accept those as declarations over HTTP.
    A local result is not an IE-13 production verification receipt.
    """
    inconclusive = RestorationStatus.INCONCLUSIVE
    if ((attempt.tenant_id, attempt.project_id, attempt.proposal_id, attempt.assignment_id)
            != (plan.tenant_id, plan.project_id, plan.proposal_id, plan.assignment_id)
            or attempt.execution_snapshot_ref == plan.source_snapshot_ref
            or any(not _text(value) for value in (attempt.attempt_ref,
                attempt.execution_snapshot_ref, attempt.change_actor_id,
                attempt.restore_actor_id, independent_verifier_id))
            or independent_verifier_id in {plan.planner_id, attempt.change_actor_id,
                                           attempt.restore_actor_id}
            or not (_time(attempt.completed_at) and _time(plan.planned_at)
                    and _time(now) and plan.planned_at < attempt.completed_at < now)):
        return RestorationResult(inconclusive, ())
    targets = plan.restoration_targets
    if (not targets or len({target for target, _ in targets}) != len(targets)
            or any((target.tenant_id, target.project_id, target.assignment_id,
                    target.machine_id, target.setting_id)
                   != (plan.tenant_id, plan.project_id, plan.assignment_id,
                       step.resource_id, step.key) for target, step in targets)):
        return RestorationResult(inconclusive, ())
    try:
        if attempt.inverse_steps_sha256 != plan.inverse_steps_sha256:
            return RestorationResult(inconclusive, ())
    except ValueError:
        return RestorationResult(inconclusive, ())
    by_target: dict[SettingTarget, list[RestorationObservation]] = {}
    for observation in observations:
        if (observation.target.tenant_id, observation.target.project_id) == (
                plan.tenant_id, plan.project_id):
            by_target.setdefault(observation.target, []).append(observation)
    per_setting = []
    for target, inverse in targets:
        candidates = by_target.get(target, [])
        status = inconclusive
        if len(candidates) == 1:
            observation = candidates[0]
            if (observation.attempt_ref == attempt.attempt_ref
                    and observation.verifier_id == independent_verifier_id
                    and _text(observation.evidence_ref) and _text(observation.snapshot_ref)
                    and observation.snapshot_ref not in {
                        plan.source_snapshot_ref, attempt.execution_snapshot_ref}
                    and _fresh(observation.observed_at, attempt.completed_at, now, max_age)
                    and (observation.value is None or isinstance(observation.value, str))):
                if (observation.value != inverse.new_value
                        or observation.effective_mode is EffectiveMode.REMEDIATE):
                    status = RestorationStatus.FAILED
                elif observation.effective_mode in (EffectiveMode.AUDIT, EffectiveMode.DISABLED):
                    status = RestorationStatus.PASSED
        per_setting.append((target, status))
    statuses = [status for _, status in per_setting]
    if RestorationStatus.FAILED in statuses:
        outcome = RestorationStatus.FAILED
    elif statuses and all(status is RestorationStatus.PASSED for status in statuses):
        outcome = RestorationStatus.PASSED
    else:
        outcome = inconclusive
    return RestorationResult(outcome, tuple(per_setting))
