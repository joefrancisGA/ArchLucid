import { render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { FindingInspectPolicyRuleCallout } from "./FindingInspectPolicyRuleCallout";

const { curatedMetadata } = vi.hoisted(() => ({
  curatedMetadata: JSON.stringify({
    schemaVersion: 1,
    kind: "archlucid.policyPack.curatedRules.v1",
    pack: { name: "Security Architecture Baseline", version: "1.0.0" },
    rules: [
      {
        id: "sec-base-001",
        title: "Deny public ingress",
        description: "Internet-facing ingress must use private endpoints or approved WAF patterns.",
        severity: "High",
        remediationGuidance: "Replace public load balancers with private ingress.",
        evidenceHints: [],
        frameworkMappings: [],
      },
    ],
  }),
}));

vi.mock("@/lib/api/policy-governance-api", () => ({
  getEffectivePolicyPacks: vi.fn(async () => ({
    tenantId: "tenant-1",
    workspaceId: "workspace-1",
    projectId: "project-1",
    packs: [
      {
        policyPackId: "other-pack",
        name: "Different policy pack",
        version: "1.0.0",
        packType: "Platform",
        contentJson: JSON.stringify({
          metadata: {
            "pack.curatedRules.v1": curatedMetadata.replace(
              "Internet-facing ingress must use private endpoints or approved WAF patterns.",
              "Public ingress is allowed with logging.",
            ),
          },
        }),
      },
      {
        policyPackId: "sec-pack",
        name: "Security Architecture Baseline",
        version: "1.0.0",
        packType: "Platform",
        contentJson: JSON.stringify({
          complianceRuleKeys: ["sec-base-001"],
          complianceRuleIds: [],
          alertRuleIds: [],
          compositeAlertRuleIds: [],
          advisoryDefaults: {},
          metadata: { "pack.curatedRules.v1": curatedMetadata },
        }),
      },
    ],
  })),
}));

describe("FindingInspectPolicyRuleCallout", () => {
  it("renders rule id and retrieved rule text prominently", async () => {
    render(
      <FindingInspectPolicyRuleCallout
        pack={{
          packId: "sec-pack",
          packName: "Security Architecture Baseline",
          href: "/governance/policy-packs?packId=sec-pack",
        }}
        policy={{
          ruleId: "sec-base-001",
          ruleLabel: "Deny public ingress",
          href: "/governance/policy-packs?ruleId=sec-base-001",
        }}
      />,
    );

    expect(screen.getByTestId("finding-inspect-policy-violation-tag")).toHaveTextContent(
      "Policy pack: Security Architecture Baseline",
    );

    await waitFor(() => {
      expect(screen.getByTestId("finding-inspect-policy-rule-id")).toHaveTextContent("sec-base-001");
      expect(screen.getByTestId("finding-inspect-policy-rule-text")).toHaveTextContent(
        "Internet-facing ingress must use private endpoints or approved WAF patterns.",
      );
    });
  });

  it("does not substitute rule text when the cited pack is unavailable", async () => {
    render(
      <FindingInspectPolicyRuleCallout
        pack={{
          packId: "absent-pack",
          packName: "Missing pack",
          href: "/governance/policy-packs?packId=absent-pack",
        }}
        policy={{
          ruleId: "sec-base-001",
          ruleLabel: "Deny public ingress",
          href: "/governance/policy-packs?ruleId=sec-base-001",
        }}
      />,
    );

    await waitFor(() => {
      expect(screen.queryByText("Loading policy pack rule text…")).not.toBeInTheDocument();
    });

    // Fallback note is rendered separately (role="note"); assert against that element.
    expect(screen.getByRole("note")).toHaveTextContent(/Curated rule text was not stored/i);

    // When the cited pack is unavailable, show curated-text honesty instead of inventing rule prose.
    expect(screen.getByTestId("finding-inspect-policy-rule-text")).toHaveTextContent(
      /Curated rule text was not stored on the effective policy pack/i,
    );
  });

  it("labels missing pack name and curated rule text on fallback preview (P-02, P-03)", async () => {
    render(
      <FindingInspectPolicyRuleCallout
        pack={null}
        policy={{
          ruleId: "sec-base-001",
          ruleLabel: "Deny public ingress",
          href: "/governance/policy-packs?ruleId=sec-base-001",
        }}
      />,
    );

    expect(screen.getByTestId("finding-inspect-policy-violation-tag")).toHaveTextContent(
      "Policy pack name was not stored.",
    );

    await waitFor(() => {
      expect(screen.getByText(/Curated rule text was not stored on the effective policy pack for this finding/)).toBeInTheDocument();
    });
  });
});
