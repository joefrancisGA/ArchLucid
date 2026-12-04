import { describe, expect, it } from "vitest";

import {
  buildArchitectureWorkItemClipboardBody,
  buildArchitectureWorkItemPreview,
  clipboardFormatForItsmProvider,
  pickNativeCreateFindingId,
} from "@/lib/architecture/architecture-work-item-model";
import type { QuickDecisionFinding } from "@/lib/quick-decision-summary-derive";

function finding(partial: Partial<QuickDecisionFinding> & Pick<QuickDecisionFinding, "findingId">): QuickDecisionFinding {
  return {
    title: "Encrypt data at rest",
    recommendation: "Enable storage encryption.",
    severityValue: 3,
    findingOrder: 0,
    aiReasoning: { wireJson: "{}", reasoningTrace: "" },
    isMuted: false,
    muteReason: null,
    enforcementTier: "blocking",
    ...partial,
  };
}

describe("architecture-work-item-model", () => {
  it("builds a shared preview with architecture link and findings", () => {
    const preview = buildArchitectureWorkItemPreview({
      runId: "run-1",
      architectureName: "Payments platform",
      architectureOverview: "Event-driven payments with card tokenization.",
      ownerLabel: "Platform team",
      findings: [finding({ findingId: "f-1" })],
      siteOrigin: "https://app.archlucid.test",
    });

    expect(preview.title).toContain("Payments platform");
    expect(preview.owner).toBe("Platform team");
    expect(preview.findingsIncluded).toHaveLength(1);
    expect(preview.sourceArchitectureLink).toBe("https://app.archlucid.test/architecture/reviews/run-1");
    expect(pickNativeCreateFindingId([finding({ findingId: "f-1", severityValue: 2 }), finding({ findingId: "f-2", severityValue: 4 })])).toBe("f-2");
  });

  it("uses provider-specific clipboard formats after selection", () => {
    const preview = buildArchitectureWorkItemPreview({
      runId: "run-1",
      architectureName: "Payments platform",
      architectureOverview: "Overview",
      ownerLabel: null,
      findings: [],
      siteOrigin: "https://app.archlucid.test",
    });

    const jiraBody = buildArchitectureWorkItemClipboardBody(clipboardFormatForItsmProvider("Jira"), preview);
    const serviceNowBody = buildArchitectureWorkItemClipboardBody(clipboardFormatForItsmProvider("ServiceNow"), preview);

    expect(jiraBody).toContain("h2.");
    expect(serviceNowBody).toContain("Short description:");
    expect(jiraBody).toContain("Severity (highest finding):");
    expect(jiraBody).toContain("*Priority:* Priority was not stored.");
    expect(jiraBody).toContain("* [ArchLucid architecture review|https://app.archlucid.test/architecture/reviews/run-1]");
    expect(serviceNowBody).toContain(preview.sourceArchitectureLink);
  });

  it("keeps missing severity out of work-item priority and labels", () => {
    const missingSeverity = finding({ findingId: "f-missing", severityValue: null });
    const preview = buildArchitectureWorkItemPreview({
      runId: "run-1",
      architectureName: "Payments platform",
      architectureOverview: "Overview",
      ownerLabel: null,
      findings: [missingSeverity],
      siteOrigin: "https://app.archlucid.test",
    });

    expect(preview.highestFindingSeverity).toBe("Severity was not stored.");
    expect(preview.findingsIncluded[0]?.severityLabel).toBe("Severity label was not stored.");
    const body = buildArchitectureWorkItemClipboardBody("markdown", preview);
    expect(body).not.toContain("[Severity label was not stored.]");
    expect(pickNativeCreateFindingId([missingSeverity, finding({ findingId: "f-low", severityValue: 0 })])).toBe(
      "f-low",
    );
  });

  it("labels blank architecture overview and name without inventing defaults (P-09, P-10)", () => {
    const preview = buildArchitectureWorkItemPreview({
      runId: "run-1",
      architectureName: "   ",
      architectureOverview: "",
      ownerLabel: "Platform team",
      findings: [],
      siteOrigin: "https://app.archlucid.test",
    });

    expect(preview.title).toBe("Draft architecture work item — architecture name was not stored.");
    expect(preview.description).toBe("Architecture overview was not stored.");
  });

  it("preserves a stored empty owner and labels a missing owner", () => {
    const missingOwner = buildArchitectureWorkItemPreview({
      runId: "run-1",
      architectureName: "Payments platform",
      architectureOverview: "Overview",
      ownerLabel: null,
      findings: [],
      siteOrigin: "https://app.archlucid.test",
    });
    const emptyOwner = buildArchitectureWorkItemPreview({
      runId: "run-1",
      architectureName: "Payments platform",
      architectureOverview: "Overview",
      ownerLabel: "",
      findings: [],
      siteOrigin: "https://app.archlucid.test",
    });

    expect(missingOwner.owner).toBe("Work item owner was not stored.");
    expect(emptyOwner.owner).toBe("Work item owner was stored empty.");
  });

  it("labels an empty finding title on copied work-item lines", () => {
    const preview = buildArchitectureWorkItemPreview({
      runId: "run-1",
      architectureName: "Payments platform",
      architectureOverview: "Overview",
      ownerLabel: "Platform team",
      findings: [finding({ findingId: "f-empty", title: "  " })],
      siteOrigin: "https://app.archlucid.test",
    });

    expect(preview.findingsIncluded[0]?.title).toBe("Finding title was not stored.");
  });
});
