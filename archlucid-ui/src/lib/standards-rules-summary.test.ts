import { describe, expect, it } from "vitest";

import {
  STANDARDS_RULES_EVIDENCE_COVERAGE_NOT_IN_SCOPE,
  buildStandardsRulesSummary,
} from "@/lib/standards-rules-summary";

describe("buildStandardsRulesSummary", () => {
  it("does not show 0% evidence coverage when no rules are in scope", () => {
    const summary = buildStandardsRulesSummary([]);

    expect(summary.evidenceCoverageLabel).toBe(STANDARDS_RULES_EVIDENCE_COVERAGE_NOT_IN_SCOPE);
  });

  it("counts evidence independently of linked findings and rounds their coverage", () => {
    const row = {
      ruleName: "Document recovery plan",
      standardFramework: "Reliability",
      category: "Operations",
      severity: "Info",
      enforcementMode: "Advisory",
      sourcePolicyPack: "Example",
      sourcePolicyPackHref: null,
      sourcePolicyPackProvenanceLabel: null,
      linkedFindingsLabel: null,
      linkedFindingsHref: null,
      evidenceHref: null,
    };
    const summary = buildStandardsRulesSummary([
      { ...row, ruleKey: "with-evidence", evidenceHref: "/evidence/example" },
      { ...row, ruleKey: "with-finding-1", linkedFindingsHref: "/findings/first" },
      { ...row, ruleKey: "with-finding-2", linkedFindingsHref: "/findings/second" },
    ]);

    expect(summary.rulesWithLinkedFindings).toBe(2);
    expect(summary.evidencedRules).toBe(1);
    expect(summary.evidenceCoverageLabel).toBe("33%");
  });
});
