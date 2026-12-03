import { describe, expect, it } from "vitest";

import {
  buildRemediationSimulatorScoreBreakdownCopy,
  formatRemediationPriorityExplanationSummaryLine,
  formatRemediationPriorityReaderSentence,
  REMEDIATION_PRIORITY_BREAKDOWN_NOT_STORED,
  REMEDIATION_PRIORITY_NO_LEADING_FACTOR,
} from "@/lib/remediation-priority-reader-sentence";

describe("buildRemediationSimulatorScoreBreakdownCopy", () => {
  const baseInput = {
    findingId: "fnd-01",
    generatedAtIso: "2026-12-01T00:00:00.000Z",
    ruleVersion: "IE15-priority-v1",
    explanationSummary: "Rule=IE15-priority-v1; Total=0.4200; Factors=11",
  } as const;

  it("withholds not-stored priority rule honesty from copy payload", () => {
    const withheld = buildRemediationSimulatorScoreBreakdownCopy({
      ...baseInput,
      explanationSummary: "Priority explanation was not stored.",
    });

    expect(withheld.ruleLine).toBeNull();
    expect(withheld.copyPayload).not.toContain("not stored");
    expect(withheld.copyPayload).toBe(
      [
        "Finding ID: fnd-01",
        "Generated: 2026-12-01T00:00:00.000Z",
        "Rule version: IE15-priority-v1",
      ].join("\n"),
    );
  });

  it("appends stored rule line to copy payload", () => {
    const stored = buildRemediationSimulatorScoreBreakdownCopy(baseInput);

    expect(stored.ruleLine).toBe(baseInput.explanationSummary);
    expect(stored.copyPayload.endsWith(baseInput.explanationSummary)).toBe(true);
  });
});

describe("formatRemediationPriorityExplanationSummaryLine", () => {
  it("withholds blank and stored-empty priority rule honesty", () => {
    expect(formatRemediationPriorityExplanationSummaryLine(undefined)).toBeNull();
    expect(formatRemediationPriorityExplanationSummaryLine(null)).toBeNull();
    expect(formatRemediationPriorityExplanationSummaryLine('')).toBeNull();
    expect(formatRemediationPriorityExplanationSummaryLine("   ")).toBeNull();
    expect(formatRemediationPriorityExplanationSummaryLine("Priority explanation was stored empty.")).toBeNull();
  });

  it("returns trimmed rule copy when stored", () => {
    expect(
      formatRemediationPriorityExplanationSummaryLine(
        "  Rule=IE15-priority-v1; Total=0.4200; Factors=11  ",
      ),
    ).toBe("Rule=IE15-priority-v1; Total=0.4200; Factors=11");
  });
});

describe("formatRemediationPriorityReaderSentence", () => {
  it("names the two strongest recorded factors", () => {
    const breakdown = JSON.stringify([
      { Factor: "InternetExposure", NormalizedValue: 1, WeightedContribution: 0.1, Source: "public" },
      { Factor: "DataSensitivity", NormalizedValue: 0.8, WeightedContribution: 0.08, Source: "customer" },
      { Factor: "Severity", NormalizedValue: 0, WeightedContribution: 0, Source: "unknown" },
    ]);

    expect(formatRemediationPriorityReaderSentence(breakdown)).toBe(
      "Reachable from the internet. Sensitive data.",
    );
  });

  it("reads numeric enum values from the stored breakdown", () => {
    const breakdown = JSON.stringify([
      { factor: 3, normalizedValue: 1, weightedContribution: 0.1, source: "internet" },
      { factor: 8, normalizedValue: 1, weightedContribution: -0.05, source: "active-exception" },
    ]);

    expect(formatRemediationPriorityReaderSentence(breakdown)).toBe(
      "Reachable from the internet. An exception is already in force.",
    );
  });

  it("does not describe compensating controls as a leading cause", () => {
    const breakdown = JSON.stringify([
      { factor: "CompensatingControls", normalizedValue: 1, weightedContribution: 1, source: "recorded" },
      { factor: "BlastRadius", normalizedValue: 0.8, weightedContribution: 0.1, source: "wide" },
    ]);

    expect(formatRemediationPriorityReaderSentence(breakdown)).toBe("Wide blast radius.");
  });

  it("keeps the earlier factor when two contributions tie", () => {
    const breakdown = JSON.stringify([
      { Factor: "Severity", NormalizedValue: 1, WeightedContribution: 0.1, Source: "high" },
      { Factor: "BlastRadius", NormalizedValue: 1, WeightedContribution: 0.1, Source: "wide" },
    ]);

    expect(formatRemediationPriorityReaderSentence(breakdown)).toBe("High severity. Wide blast radius.");
  });

  it("says when the breakdown does not name a leading factor", () => {
    expect(formatRemediationPriorityReaderSentence("[]")).toBe(REMEDIATION_PRIORITY_NO_LEADING_FACTOR);
    expect(formatRemediationPriorityReaderSentence("")).toBe(REMEDIATION_PRIORITY_BREAKDOWN_NOT_STORED);
    expect(formatRemediationPriorityReaderSentence("not-json")).toBe(REMEDIATION_PRIORITY_BREAKDOWN_NOT_STORED);
    expect(
      formatRemediationPriorityReaderSentence(
        JSON.stringify([{ Factor: "Severity", NormalizedValue: 0.5, WeightedContribution: 0.1, Source: "unknown" }]),
      ),
    ).toBe(REMEDIATION_PRIORITY_NO_LEADING_FACTOR);
  });

  it("distinguishes missing rollback metadata from a recorded none rollback", () => {
    const noneRollback = JSON.stringify([
      { Factor: "RemediationRisk", NormalizedValue: 1, WeightedContribution: 0.1, Source: "none" },
    ]);
    const missingRollback = JSON.stringify([
      { Factor: "RemediationRisk", NormalizedValue: 1, WeightedContribution: 0.1, Source: "unknown" },
    ]);

    expect(formatRemediationPriorityReaderSentence(noneRollback)).toBe("No rollback recorded.");
    expect(formatRemediationPriorityReaderSentence(missingRollback)).toBe("Rollback plan was not stored.");
  });

  it("does not put a decimal or a percent sign in the sentence", () => {
    const breakdown = JSON.stringify([
      { Factor: "Exploitability", NormalizedValue: 0.42, WeightedContribution: 0.42, Source: "practical" },
    ]);
    const sentence = formatRemediationPriorityReaderSentence(breakdown);

    expect(sentence).toBe("Practical to exploit.");
    expect(sentence).not.toMatch(/\d/);
    expect(sentence).not.toContain("%");
  });

  it("names the stored rollback sources", () => {
    const noRollback = JSON.stringify([
      { Factor: 10, NormalizedValue: 0.75, WeightedContribution: 0.0375, Source: "no-rollback" },
    ]);
    const rollbackDefined = JSON.stringify([
      { Factor: 10, NormalizedValue: 0.25, WeightedContribution: 0.0125, Source: "rollback-defined" },
    ]);

    expect(formatRemediationPriorityReaderSentence(noRollback)).toBe("No rollback recorded.");
    expect(formatRemediationPriorityReaderSentence(rollbackDefined)).toBe("Rollback plan is recorded.");
  });

  it("names guided and semi-automated remediation", () => {
    const guided = JSON.stringify([
      { Factor: 9, NormalizedValue: 0.5, WeightedContribution: 0.025, Source: "Guided" },
    ]);
    const semiAutomated = JSON.stringify([
      { Factor: 9, NormalizedValue: 0.25, WeightedContribution: 0.0125, Source: "SemiAutomated" },
    ]);

    expect(formatRemediationPriorityReaderSentence(guided)).toBe("Guided remediation.");
    expect(formatRemediationPriorityReaderSentence(semiAutomated)).toBe("Partly automated.");
  });

  it("does not call a low severity finding high severity", () => {
    const low = JSON.stringify([
      { Factor: 0, NormalizedValue: 0.25, WeightedContribution: 0.0375, Source: "low" },
    ]);
    const medium = JSON.stringify([
      { Factor: "Severity", NormalizedValue: 0.5, WeightedContribution: 0.075, Source: "medium" },
    ]);
    const critical = JSON.stringify([
      { Factor: "Severity", NormalizedValue: 1, WeightedContribution: 0.15, Source: "Critical" },
    ]);
    const informational = JSON.stringify([
      { Factor: "Severity", NormalizedValue: 0.1, WeightedContribution: 0.015, Source: "informational" },
    ]);

    expect(formatRemediationPriorityReaderSentence(low)).toBe("Low severity.");
    expect(formatRemediationPriorityReaderSentence(medium)).toBe("Medium severity.");
    expect(formatRemediationPriorityReaderSentence(critical)).toBe("Critical severity.");
    expect(formatRemediationPriorityReaderSentence(informational)).toBe("Informational.");
  });
});
