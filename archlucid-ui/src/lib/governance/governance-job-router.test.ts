import { describe, expect, it } from "vitest";

import { DECISION_REGISTER_CANONICAL_PATH } from "@/lib/decision-register-evidence-copy";
import { GOVERNANCE_FINDINGS_CANONICAL_PATH } from "@/lib/governance/governance-findings-evidence-copy";
import {
  GOVERNANCE_JOB_APPROVE_GOVERNANCE,
  GOVERNANCE_JOB_ASSIGNED_TO_ME_FINDINGS,
  GOVERNANCE_JOB_RECORD_DECISIONS,
  GOVERNANCE_JOB_ROUTER_HEADING,
  GOVERNANCE_JOB_TRIAGE_FINDINGS,
  buildGovernanceJobRouterOptions,
  getGovernanceJobRouter,
  type GovernanceJobId,
} from "@/lib/governance/governance-job-router";
import { SECURENOW_GOVERNANCE_JOB_RECORD_DECISIONS_WHEN_TO_USE } from "@/lib/product-line/securenow-governance-assigned-to-me-copy";
import { GOVERNANCE_APPROVAL_QUEUE_PATH, GOVERNANCE_ASSIGNED_TO_ME_FINDINGS_PATH } from "@/lib/governance/governance-route-paths";

describe("governance-job-router (TB-2199 / TB-2230)", () => {
  it("buildGovernanceJobRouterOptions returns the approval ↔ findings ↔ assigned ↔ decisions quad", () => {
    const options = buildGovernanceJobRouterOptions();

    expect(options).toHaveLength(4);
    expect(options[0]).toEqual(GOVERNANCE_JOB_APPROVE_GOVERNANCE);
    expect(options[1]).toEqual(GOVERNANCE_JOB_TRIAGE_FINDINGS);
    expect(options[2]).toMatchObject({
      ...GOVERNANCE_JOB_ASSIGNED_TO_ME_FINDINGS,
      whenToUse: GOVERNANCE_JOB_ASSIGNED_TO_ME_FINDINGS.whenToUse,
    });
    expect(options[3]).toMatchObject({
      ...GOVERNANCE_JOB_RECORD_DECISIONS,
      whenToUse: GOVERNANCE_JOB_RECORD_DECISIONS.whenToUse,
    });
  });

  it("getGovernanceJobRouter returns heading and options", () => {
    const router = getGovernanceJobRouter();

    expect(router.heading).toBe(GOVERNANCE_JOB_ROUTER_HEADING);
    expect(router.heading).toBe("What are you here to do?");
    expect(router.options).toEqual(buildGovernanceJobRouterOptions());
  });

  it("points each job at its canonical governance home", () => {
    expect(GOVERNANCE_JOB_APPROVE_GOVERNANCE.id).toBe("approve-governance");
    expect(GOVERNANCE_JOB_APPROVE_GOVERNANCE.href).toBe(GOVERNANCE_APPROVAL_QUEUE_PATH);
    expect(GOVERNANCE_JOB_APPROVE_GOVERNANCE.href).toBe("/governance/approval-queue");

    expect(GOVERNANCE_JOB_TRIAGE_FINDINGS.id).toBe("triage-findings");
    expect(GOVERNANCE_JOB_TRIAGE_FINDINGS.href).toBe(GOVERNANCE_FINDINGS_CANONICAL_PATH);
    expect(GOVERNANCE_JOB_TRIAGE_FINDINGS.href).toBe("/governance/findings");

    expect(GOVERNANCE_JOB_ASSIGNED_TO_ME_FINDINGS.id).toBe("assigned-to-me-findings");
    expect(GOVERNANCE_JOB_ASSIGNED_TO_ME_FINDINGS.href).toBe(GOVERNANCE_ASSIGNED_TO_ME_FINDINGS_PATH);
    expect(GOVERNANCE_ASSIGNED_TO_ME_FINDINGS_PATH).toMatch(/\/assigned-to-me(\/|$)/);

    expect(GOVERNANCE_JOB_RECORD_DECISIONS.id).toBe("record-decisions");
    expect(GOVERNANCE_JOB_RECORD_DECISIONS.href).toBe(DECISION_REGISTER_CANONICAL_PATH);
    expect(GOVERNANCE_JOB_RECORD_DECISIONS.href).toBe("/governance/decision-register");
  });

  it("keeps non-empty labels and when-to-use copy with buyer nouns", () => {
    const options = buildGovernanceJobRouterOptions();

    for (const option of options) {
      expect(option.label.trim().length).toBeGreaterThan(4);
      expect(option.whenToUse.trim().length).toBeGreaterThan(20);
    }

    const corpus = options
      .map((option) => `${option.label}\n${option.whenToUse}`)
      .join("\n")
      .toLowerCase();

    expect(corpus).toContain("approv");
    expect(corpus).toContain("finding");
    expect(corpus).not.toContain("risk");
    expect(corpus).toContain("decision");
    expect(corpus).toContain("approval");
    expect(corpus).toMatch(/submit|review/);
  });

  it("exposes a closed GovernanceJobId union via option ids", () => {
    const ids: GovernanceJobId[] = buildGovernanceJobRouterOptions().map((option) => option.id);

    expect(ids).toEqual([
      "approve-governance",
      "triage-findings",
      "assigned-to-me-findings",
      "record-decisions",
    ]);
  });

  it("uses SecureNow copy for assigned-to-me and decision-register jobs only", () => {
    const secureNowOptions = buildGovernanceJobRouterOptions("security");
    const architectureOptions = buildGovernanceJobRouterOptions("architecture");

    expect(secureNowOptions[2]?.whenToUse).toContain("across issues");
    expect(secureNowOptions[2]?.whenToUse).not.toContain("workspace");
    expect(secureNowOptions[3]?.whenToUse).toBe(SECURENOW_GOVERNANCE_JOB_RECORD_DECISIONS_WHEN_TO_USE);

    expect(architectureOptions[2]?.whenToUse).toBe(GOVERNANCE_JOB_ASSIGNED_TO_ME_FINDINGS.whenToUse);
    expect(architectureOptions[3]?.whenToUse).toBe(GOVERNANCE_JOB_RECORD_DECISIONS.whenToUse);
  });
});
