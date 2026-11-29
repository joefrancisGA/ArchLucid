"""Deterministic #8236 regressions using Microsoft Learn and FND-007/008/015."""
from dataclasses import replace
from datetime import datetime, timedelta, timezone
import json
from pathlib import Path
import unittest

from jsonschema import Draft202012Validator, FormatChecker

from scripts.integration.azure_machine_baseline_remediation import (
    Compliance, EffectiveMode, Eligibility, GuestSettingReport, MachineTask,
    PolicyFacts, ProposedChange, RestorationAttempt, RestorationObservation,
    RestorationStatus, SettingTarget, TaskStatus, assess_setting,
    propose_machine_baseline_remediation, verify_machine_baseline_restoration,
)
from scripts.integration.fnd014_isolated_dry_run import DryRunAuthorization
from scripts.integration.fnd015_rollback_planner import RollbackPlanningDecision

TENANT = "cd2284f3-9ff0-42bf-97a2-2a8f1821f94f"
OTHER_TENANT = "dee9f3ec-9b53-412f-9893-5a5a89079650"
PROPOSAL = "ebd0b52e-1969-4f09-8c53-a6dd5cb9e4ef"
PROJECT = "project-1"
T0 = datetime(2026, 11, 27, 12, tzinfo=timezone.utc)
MINUTE = timedelta(minutes=1)
MAX_AGE = 10 * MINUTE
TARGET = SettingTarget(TENANT, PROJECT, "assignment-1", "azure-vm-1", "windows-setting")
LINUX = replace(TARGET, machine_id="arc-server-1", setting_id="linux-setting")
POLICY = PolicyFacts(TARGET, "revision-1", T0, "Windows", "DeployIfNotExists",
                     "Remediate", ("eastus",), "EASTUS", True, True, True, True, "desired",
                     "policy-facts-1")
LINUX_POLICY = replace(POLICY, target=LINUX, platform="Linux", existing_machine=False)
TASK = MachineTask(TARGET.machine, POLICY.revision, T0 + MINUTE, TaskStatus.SUCCEEDED, "task-result-1")
PRIOR = GuestSettingReport(TARGET, POLICY.revision, "prior-capture", "prior-windows",
                           T0 + 2 * MINUTE, "private-prior-value")
LINUX_PRIOR = replace(PRIOR, target=LINUX, evidence_ref="prior-linux", value=None)
SIM_DECISION = DryRunAuthorization("planner", TENANT, PROJECT, PROPOSAL,
                                  "remediation.simulate", True, "simulation-decision-1")
PLAN_DECISION = RollbackPlanningDecision(True, "remediation.plan", TENANT, PROPOSAL,
                                         "planning-decision-1")
SCHEMAS = Path(__file__).resolve().parents[2] / "schemas"


class EligibilityTests(unittest.TestCase):
    def assess(self, facts=POLICY, task=TASK, report=None, now=T0 + 3 * MINUTE):
        return assess_setting(facts, task=task, report=report, now=now, max_age=MAX_AGE)

    def test_audit_effect_and_per_setting_mode_do_not_remediate(self):
        for facts in (replace(POLICY, effect="AuditIfNotExists"), replace(POLICY, mode="Audit")):
            with self.subTest(facts=facts):
                found = self.assess(facts, report=PRIOR)
                self.assertIs(Eligibility.AUDIT_ONLY, found.eligibility)
                self.assertIs(Compliance.NONCOMPLIANT, found.compliance)

    def test_empty_outside_and_missing_locations_are_not_remediation(self):
        for locations, expected in (((), Eligibility.AUDIT_ONLY),
                                    (("westus",), Eligibility.AUDIT_ONLY),
                                    (None, Eligibility.UNKNOWN)):
            with self.subTest(locations=locations):
                self.assertIs(expected, self.assess(
                    replace(POLICY, remediation_locations=locations)).eligibility)

    def test_existing_windows_needs_its_own_task_but_new_arc_linux_does_not(self):
        existing = self.assess(task=None, report=PRIOR)
        self.assertIs(Eligibility.AUDIT_ONLY, existing.eligibility)
        self.assertEqual("existing-machine-needs-remediation-task", existing.reason)
        self.assertIs(Eligibility.ELIGIBLE, self.assess().eligibility)
        new = self.assess(LINUX_POLICY, task=None, report=LINUX_PRIOR)
        self.assertIs(Eligibility.ELIGIBLE, new.eligibility)
        self.assertIs(Compliance.NONCOMPLIANT, new.compliance)

    def test_one_machine_task_can_enable_multiple_settings_but_only_in_remediate_mode(self):
        other = replace(TARGET, setting_id="another-windows-setting")
        facts = replace(POLICY, target=other)
        report = replace(PRIOR, target=other)
        self.assertIs(Eligibility.ELIGIBLE, self.assess(facts, report=report).eligibility)
        self.assertIs(Eligibility.AUDIT_ONLY, self.assess(
            replace(facts, mode="Audit"), report=report).eligibility)

    def test_failed_pending_and_wrong_machine_tasks_do_not_enable_remediation(self):
        for task, expected in (
                (replace(TASK, status=TaskStatus.FAILED), Eligibility.BLOCKED),
                (replace(TASK, status=TaskStatus.PENDING), Eligibility.BLOCKED),
                (replace(TASK, target=LINUX.machine), Eligibility.UNKNOWN),
                (replace(TASK, target=replace(TARGET.machine, tenant_id=OTHER_TENANT)), Eligibility.UNKNOWN),
                (replace(TASK, target=replace(TARGET.machine, assignment_id="other")), Eligibility.UNKNOWN),
                (replace(TASK, processed_at=T0 + 4 * MINUTE), Eligibility.UNKNOWN)):
            with self.subTest(task=task):
                self.assertIs(expected, self.assess(task=task).eligibility)

    def test_location_edit_needs_current_recalculation_for_add_remove_and_empty(self):
        for locations, after in ((("eastus",), Eligibility.ELIGIBLE),
                                  (("westus",), Eligibility.AUDIT_ONLY),
                                  ((), Eligibility.AUDIT_ONLY)):
            with self.subTest(locations=locations):
                facts = replace(POLICY, revision="revision-2", remediation_locations=locations,
                                locations_changed_at=T0 + 2 * MINUTE)
                now = T0 + 5 * MINUTE
                revised = replace(TASK, revision=facts.revision, processed_at=T0 + 3 * MINUTE)
                for task in (None, TASK, replace(TASK, revision=facts.revision),
                             replace(revised, status=TaskStatus.FAILED),
                             replace(revised, status=TaskStatus.PENDING)):
                    self.assertIs(Eligibility.RECALCULATION_REQUIRED,
                                  self.assess(facts, task=task, now=now).eligibility)
                self.assertIs(after, self.assess(facts, task=revised, now=now).eligibility)
                self.assertIs(after, self.assess(
                    replace(facts, existing_machine=False), task=None, now=now).eligibility)

    def test_unknown_facts_do_not_promote_and_exclusions_are_not_audit(self):
        for fields, expected in (
            ({"mode": "Excluded"}, Eligibility.NOT_APPLICABLE),
            ({"applies": False}, Eligibility.NOT_APPLICABLE),
            ({"applies": None}, Eligibility.UNKNOWN),
            ({"effect": None}, Eligibility.UNKNOWN),
            ({"mode": None}, Eligibility.UNKNOWN),
            ({"existing_machine": None}, Eligibility.UNKNOWN),
            ({"machine_location": None}, Eligibility.UNKNOWN),
            ({"platform": "unrecognized"}, Eligibility.UNKNOWN),
            ({"supported": False}, Eligibility.BLOCKED),
            ({"supported": None}, Eligibility.UNKNOWN),
            ({"prerequisites_met": False}, Eligibility.BLOCKED),
            ({"prerequisites_met": "true"}, Eligibility.UNKNOWN),
        ):
            with self.subTest(fields=fields):
                result = self.assess(replace(POLICY, **fields), report=PRIOR)
                self.assertIs(expected, result.eligibility)
                if expected is Eligibility.NOT_APPLICABLE:
                    self.assertIs(Compliance.UNKNOWN, result.compliance)

    def test_task_completion_and_stale_or_absent_reports_never_imply_compliance(self):
        for report in (None, replace(PRIOR, observed_at=T0 + MINUTE),
                       replace(PRIOR, observed_at=T0 + 20 * MINUTE),
                       replace(PRIOR, observed_at=T0.replace(tzinfo=None)),
                       replace(PRIOR, revision="prior-revision"),
                       replace(PRIOR, evidence_ref=""),
                       replace(PRIOR, target=replace(TARGET, project_id="other-project"))):
            with self.subTest(report=report):
                result = self.assess(report=report)
                self.assertIs(Eligibility.ELIGIBLE, result.eligibility)
                self.assertIs(Compliance.UNKNOWN, result.compliance)
        self.assertIs(Compliance.UNKNOWN,
                      self.assess(report=PRIOR, now=T0 + 13 * MINUTE).compliance)
        self.assertIs(Compliance.NONCOMPLIANT, self.assess(report=PRIOR).compliance)
        self.assertIs(Compliance.COMPLIANT, self.assess(
            report=replace(PRIOR, value=POLICY.desired_value)).compliance)


class ProposalAndRestorationTests(unittest.TestCase):
    def propose(self, **overrides):
        inputs = {
            "changes": (ProposedChange(POLICY, TASK, PRIOR),
                        ProposedChange(LINUX_POLICY, None, LINUX_PRIOR)),
            "tenant_id": TENANT, "project_id": PROJECT, "planner_id": "planner",
            "proposal_id": PROPOSAL, "finding_refs": ("finding-1",),
            "deployment_policy_ref": "policy-ref-1", "simulation_decision": SIM_DECISION,
            "planning_decision": PLAN_DECISION, "now": T0 + 3 * MINUTE, "max_age": MAX_AGE,
        }
        return propose_machine_baseline_remediation(**(inputs | overrides))

    def setUp(self):
        self.plan = self.propose()
        self.assertIsNotNone(self.plan)
        self.attempt = RestorationAttempt(TENANT, PROJECT, PROPOSAL, "restore-1",
            TARGET.assignment_id, "execution-capture", self.plan.inverse_steps_sha256,
            "executor", "restorer", T0 + 4 * MINUTE)
        self.windows = RestorationObservation(TARGET, "restore-1", "rollback-capture",
            "rollback-windows", "independent-reader", T0 + 5 * MINUTE,
            EffectiveMode.AUDIT, PRIOR.value)
        self.linux = replace(self.windows, target=LINUX, evidence_ref="rollback-linux",
                             effective_mode=EffectiveMode.DISABLED, value=None)

    def verify(self, *observations, **kwargs):
        attempt = kwargs.pop("attempt", self.attempt)
        plan = kwargs.pop("plan", self.plan)
        inputs = {"independent_verifier_id": "independent-reader",
                  "now": T0 + 6 * MINUTE, "max_age": MAX_AGE}
        return verify_machine_baseline_restoration(
            plan, attempt, observations, **(inputs | kwargs))

    def test_proposal_validates_against_unchanged_schema_and_retains_actual_inverse(self):
        for value, schema in ((self.plan.proposal, "remediation/proposal"),
                              (self.plan.rollout_plan, "operations/rollout-rollback")):
            validator = Draft202012Validator(json.loads(
                (SCHEMAS / schema / "1.0.0.schema.json").read_text(encoding="utf-8")),
                format_checker=FormatChecker())
            validator.validate(value)
        self.assertEqual("planned", self.plan.rollout_plan["rolloutStatus"])
        doc = self.plan.proposal
        self.assertEqual("proposed", doc["proposalStatus"])
        self.assertEqual([LINUX.machine_id, TARGET.machine_id], doc["affectedResources"])
        self.assertEqual(["policy-facts-1", "prior-linux", "prior-windows", "task-result-1"], doc["evidenceRefs"])
        self.assertNotIn(PRIOR.value, json.dumps(doc))
        self.assertNotIn(PRIOR.value, repr(self.plan))
        self.assertEqual("unknown", doc["blastRadius"]["assessment"])
        steps = dict(self.plan.restoration_targets)
        self.assertEqual(PRIOR.value, steps[TARGET].new_value)
        self.assertEqual("remove-property", steps[LINUX].operation)
        self.assertIsNone(steps[LINUX].new_value)
        self.assertEqual(self.plan, self.propose(changes=(
            ProposedChange(LINUX_POLICY, None, LINUX_PRIOR), ProposedChange(POLICY, TASK, PRIOR))))

    def test_proposal_fails_closed_for_each_scope_decision_and_incomplete_plan(self):
        for overrides in (
            {"planning_decision": replace(PLAN_DECISION, allowed="false")},
            {"planning_decision": replace(PLAN_DECISION, tenant_id=OTHER_TENANT)},
            {"planning_decision": replace(PLAN_DECISION, proposal_id=TENANT)},
            {"simulation_decision": replace(SIM_DECISION, project_id="other")},
            {"simulation_decision": replace(SIM_DECISION, principal_id="other")},
            {"simulation_decision": replace(SIM_DECISION, allowed=False)},
            {"changes": (ProposedChange(replace(POLICY,
                target=replace(TARGET, tenant_id=OTHER_TENANT)), TASK, PRIOR),)},
            {"changes": (ProposedChange(POLICY, TASK, PRIOR), ProposedChange(
                LINUX_POLICY, None, replace(LINUX_PRIOR, snapshot_ref="other")))},
            {"changes": (ProposedChange(POLICY, TASK, PRIOR), ProposedChange(POLICY, TASK, PRIOR))},
            {"changes": (ProposedChange(POLICY, None, PRIOR),)},
            {"changes": (ProposedChange(replace(POLICY, effect="AuditIfNotExists"), TASK, PRIOR),)},
            {"changes": (ProposedChange(LINUX_POLICY, None,
                                       replace(LINUX_PRIOR, value=LINUX_POLICY.desired_value)),)},
            {"now": T0 + 13 * MINUTE},
        ):
            with self.subTest(overrides=overrides):
                self.assertIsNone(self.propose(**overrides))

    def test_stopping_enforcement_without_restoration_is_not_a_pass(self):
        self.assertIs(RestorationStatus.INCONCLUSIVE, self.verify().outcome)
        for observation in (replace(self.windows, value=POLICY.desired_value),
                            replace(self.windows, effective_mode=EffectiveMode.REMEDIATE)):
            self.assertIs(RestorationStatus.FAILED, self.verify(observation, self.linux).outcome)
        self.assertIs(RestorationStatus.INCONCLUSIVE,
                      self.verify(replace(self.windows, effective_mode=None), self.linux).outcome)

    def test_restoration_rejects_replayed_stale_or_non_independent_proof(self):
        for observation in (
            replace(self.windows, snapshot_ref=self.plan.source_snapshot_ref),
            replace(self.windows, snapshot_ref=self.attempt.execution_snapshot_ref),
            replace(self.windows, observed_at=self.attempt.completed_at),
            replace(self.windows, observed_at=T0 + 7 * MINUTE),
            replace(self.windows, verifier_id="restorer"),
            replace(self.windows, attempt_ref="other"),
            replace(self.windows, evidence_ref=""),
            replace(self.windows, target=replace(TARGET, tenant_id=OTHER_TENANT)),
            replace(self.windows, target=replace(TARGET, assignment_id="other")),
            replace(self.windows, target=replace(TARGET, setting_id="other")),
        ):
            with self.subTest(observation=observation):
                self.assertIs(RestorationStatus.INCONCLUSIVE,
                              self.verify(observation, self.linux).outcome)
        for actor in ("planner", "executor", "restorer"):
            self.assertIs(RestorationStatus.INCONCLUSIVE, self.verify(
                replace(self.windows, verifier_id=actor), replace(self.linux, verifier_id=actor),
                independent_verifier_id=actor).outcome)
        self.assertIs(RestorationStatus.INCONCLUSIVE, self.verify(
            self.windows, self.linux, attempt=replace(self.attempt, project_id="other")).outcome)
        self.assertIs(RestorationStatus.INCONCLUSIVE,
                      self.verify(self.windows, self.linux, now=T0 + 16 * MINUTE).outcome)

    def test_rollback_attempt_is_bound_to_the_entire_scoped_inverse_plan(self):
        truncated = replace(self.plan, restoration_targets=self.plan.restoration_targets[:1])
        self.assertIs(RestorationStatus.INCONCLUSIVE,
                      self.verify(self.windows, plan=truncated).outcome)
        for attempt in (replace(self.attempt, inverse_steps_sha256="other"),
                        replace(self.attempt, assignment_id="other"),
                        replace(self.attempt, execution_snapshot_ref=self.plan.source_snapshot_ref)):
            self.assertIs(RestorationStatus.INCONCLUSIVE,
                          self.verify(self.windows, self.linux, attempt=attempt).outcome)
        self.assertIs(RestorationStatus.PASSED, self.verify(self.windows, self.linux).outcome)

    def test_partial_and_ambiguous_proof_never_becomes_verified(self):
        result = self.verify(self.windows)
        self.assertIs(RestorationStatus.INCONCLUSIVE, result.outcome)
        self.assertEqual({TARGET: RestorationStatus.PASSED, LINUX: RestorationStatus.INCONCLUSIVE},
                         dict(result.settings))
        result = self.verify(self.windows, replace(self.linux, value="unrestored"))
        self.assertIs(RestorationStatus.FAILED, result.outcome)
        self.assertIs(RestorationStatus.PASSED, dict(result.settings)[TARGET])
        self.assertIs(RestorationStatus.FAILED, dict(result.settings)[LINUX])
        self.assertIs(RestorationStatus.INCONCLUSIVE,
                      self.verify(self.windows, self.windows, self.linux).outcome)
        self.assertIs(RestorationStatus.PASSED, self.verify(self.windows, self.linux).outcome)


if __name__ == "__main__":
    unittest.main()
