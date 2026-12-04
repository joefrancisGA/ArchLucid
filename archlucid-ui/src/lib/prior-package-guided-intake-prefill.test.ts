import { describe, expect, it } from "vitest";

import {
  derivePriorPackageGuidedIntakePrefill,
  formatPriorPackagePrefillSystemNameLabel,
  PRIOR_PACKAGE_SCOPE_LABEL_WAS_NOT_STORED,
} from "@/lib/prior-package-guided-intake-prefill";

const GENERATED_BRIEF = [
  'Architecture review intake for "ArchLucid".',
  "Evaluate the attached materials for architecture structure, cost, compliance, security, and policy-pack violations.",
  "Treat each upload as architecture evidence unless a more specific category was supplied.",
].join(" ") + "\n\nAttached files:\n- ARCHITECTURE_HANDBOOK.2026.08.06b.docx";

describe("derivePriorPackageGuidedIntakePrefill", () => {
  it("maps a generated quick-start brief onto guided-intake fields", () => {
    const prefill = derivePriorPackageGuidedIntakePrefill({
      systemName: "ArchLucid",
      description: GENERATED_BRIEF,
      draftActors: [],
      inlineRequirements: [],
    });

    expect(prefill).not.toBeNull();
    expect(prefill?.systemName).toBe("ArchLucid");
    expect(prefill?.freeTextIntent).toContain('Architecture review intake for "ArchLucid".');
    expect(prefill?.freeTextIntent).not.toContain("Attached files:");
    expect(prefill?.priorAttachedFileNames).toEqual(["ARCHITECTURE_HANDBOOK.2026.08.06b.docx"]);
    expect(prefill?.businessOutcome).toBe("");
    expect(prefill?.actorSet.actors).toEqual([]);
    expect(prefill?.scopeGateOpen).toBe(true);
    expect(prefill?.scopeBullets.some((bullet) => bullet.value.includes("ArchLucid"))).toBe(true);
    expect(prefill?.scopeBullets.every((bullet) => bullet.source === "inferred")).toBe(true);
  });

  it("splits draft-intake description and business outcome", () => {
    const prefill = derivePriorPackageGuidedIntakePrefill({
      systemName: "Vertex",
      description:
        "Vertex tenant migration with private networking and EU residency goals.\n\nBusiness outcome: Faster onboarding for regulated tenants.",
      draftActors: [
        {
          label: "Primary operator",
          kind: "Human",
          trustOrigin: "Internal",
          contract: "Sync",
          origin: "Asserted",
          confidence: 100,
        },
      ],
    });

    expect(prefill).not.toBeNull();
    expect(prefill?.systemName).toBe("Vertex");
    expect(prefill?.freeTextIntent).toBe(
      "Vertex tenant migration with private networking and EU residency goals.",
    );
    expect(prefill?.businessOutcome).toBe("Faster onboarding for regulated tenants.");
    expect(prefill?.actorSet.actors).toHaveLength(1);
  });

  it("rehydrates legacy guided scope before the attachment and projected outcome sections", () => {
    const prefill = derivePriorPackageGuidedIntakePrefill({
      systemName: "Vertex",
      description: [
        "Vertex tenant migration.",
        "",
        "Operator-confirmed in-scope understanding:",
        "- Also in Scope: EU ingress",
        "",
        "Private gateways only",
        "",
        "Attached files:",
        "- diagram.pdf",
        "",
        "Business outcome: Faster onboarding.",
      ].join("\n"),
      draftActors: [],
    });

    expect(prefill?.freeTextIntent).toBe("Vertex tenant migration.");
    expect(prefill?.priorAttachedFileNames).toEqual(["diagram.pdf"]);
    expect(prefill?.businessOutcome).toBe("Faster onboarding.");
    expect(prefill?.scopeBullets).toEqual([
      expect.objectContaining({
        label: "Also in Scope",
        value: "EU ingress\n\nPrivate gateways only",
        source: "user",
      }),
    ]);
  });

  it("retains operator prose after a nonterminal attachment-heading example", () => {
    const operatorBrief = [
      "We are modernizing the retail API to move off the legacy gateway.",
      "",
      "Attached files:",
      "- earlier-plan.pdf",
      "",
      "Production traffic must stay on the private network while we switch over.",
    ].join("\n");
    const prefill = derivePriorPackageGuidedIntakePrefill({
      systemName: "Retail API",
      description: `${operatorBrief}\n\nOperator-confirmed in-scope understanding:\n- Also in Scope: Gateway cutover`,
      draftActors: [],
    });

    expect(prefill?.freeTextIntent).toBe(operatorBrief);
    expect(prefill?.scopeBullets[0]?.value).toBe("Gateway cutover");
  });

  it("does not copy the first inline requirement into business outcome", () => {
    const prefill = derivePriorPackageGuidedIntakePrefill({
      systemName: "Vertex",
      description: "Vertex tenant migration.",
      inlineRequirements: ["Must support EU residency"],
    });

    expect(prefill?.businessOutcome).toBe("");
  });

  it("omits draft actors with missing provenance fields", () => {
    const prefill = derivePriorPackageGuidedIntakePrefill({
      systemName: "Vertex",
      description: "Vertex tenant migration.",
      draftActors: [
        {
          label: "Primary operator",
          kind: "Human",
          trustOrigin: "Internal",
          contract: "Sync",
        },
      ],
    });

    expect(prefill?.actorSet.actors).toEqual([]);
  });

  it("rehydrates operator-confirmed scope lines from the prior brief", () => {
    const prefill = derivePriorPackageGuidedIntakePrefill({
      systemName: "ArchLucid",
      description: [
        'Architecture review intake for "ArchLucid".',
        "Evaluate the attached materials for architecture structure, cost, compliance, security, and policy-pack violations.",
        "",
        "Operator-confirmed in-scope understanding:",
        "- Primary System or Architecture: ArchLucid",
      ].join("\n"),
      draftActors: [],
    });

    expect(prefill).not.toBeNull();
    expect(prefill?.scopeBullets).toEqual(
      expect.arrayContaining([
        expect.objectContaining({
          label: "Primary System or Architecture",
          value: "ArchLucid",
          source: "user",
        }),
      ]),
    );
  });

  it("labels colon-free persisted scope lines as inferred with scope label omission copy", () => {
    const prefill = derivePriorPackageGuidedIntakePrefill({
      systemName: "ArchLucid",
      description: [
        "Intent text.",
        "",
        "Operator-confirmed in-scope understanding:",
        "- ArchLucid platform boundary",
      ].join("\n"),
      draftActors: [],
    });

    expect(prefill?.scopeBullets).toEqual(
      expect.arrayContaining([
        expect.objectContaining({
          label: PRIOR_PACKAGE_SCOPE_LABEL_WAS_NOT_STORED,
          value: "ArchLucid platform boundary",
          source: "inferred",
        }),
      ]),
    );
  });

  it("labels omitted system name for prior-package prefill UI", () => {
    expect(formatPriorPackagePrefillSystemNameLabel("")).toBe("System name was not stored.");
    expect(formatPriorPackagePrefillSystemNameLabel("Retail API")).toBe("Retail API");
  });

  it("returns null when the request has no description", () => {
    expect(
      derivePriorPackageGuidedIntakePrefill({
        systemName: "ArchLucid",
        description: "",
      }),
    ).toBeNull();
  });
});
