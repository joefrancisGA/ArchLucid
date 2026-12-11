import { describe, expect, it } from "vitest";

import {
  formatNsgRemediationVerificationHeadline,
  parseNsgChangeRemediationVerificationVerdict,
} from "@/lib/infra-evidence/nsg-change-remediation-verification-verdict";
import { askExplanationWouldUpgradeNsgVerdict } from "@/lib/infra-evidence/nsg-change-remediation-ask-verdict-guard";

describe("nsg-change-remediation-verification-verdict", () => {
  it("parses shared verdict for SecureNow and ArchLucid surfaces", () => {
    const json = JSON.stringify({
      passed: true,
      nsgChangeRemediationVerification: {
        ruleReadback: "Verified",
        newConnectionsBlocked: "Unknown",
        sessionContainment: "Unknown",
        configurationVerifiedOnly: true,
        summaryLines: ["NSG deny rule readback: verified."],
        missingEvidenceFollowUps: [],
      },
    });

    const verdict = parseNsgChangeRemediationVerificationVerdict(json);
    expect(verdict?.configurationVerifiedOnly).toBe(true);
    expect(formatNsgRemediationVerificationHeadline(verdict!)).toContain(
      "Configuration verified only",
    );
  });

  it("blocks Ask from upgrading session containment", () => {
    const verdict = {
      ruleReadback: "verified",
      newConnectionsBlocked: "verified",
      sessionContainment: "unknown",
      configurationVerifiedOnly: false,
      summaryLines: [],
      missingEvidenceFollowUps: ["need flow logs"],
    } as const;

    expect(askExplanationWouldUpgradeNsgVerdict(verdict, true, false)).toBe(true);
  });
});