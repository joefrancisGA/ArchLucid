import { render, screen } from "@testing-library/react";
import type { ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";

import { PolicyPacksActivePackSummaryCard } from "./PolicyPacksActivePackSummaryCard";

vi.mock("next/link", () => ({
  default: ({ href, children }: { href: string; children: ReactNode }) => <a href={href}>{children}</a>,
}));

const workspace = { tenantId: "tenant-1", workspaceId: "workspace-1", projectId: "project-1" };
const catalogSelection = {
  policyPackId: "catalog-pack",
  name: "Catalog-only pack",
  packType: "ProjectCustom",
  currentVersion: "9.0.0",
} as never;

describe("PolicyPacksActivePackSummaryCard", () => {
  it("labels unresolved effective set as not loaded", () => {
    render(
      <PolicyPacksActivePackSummaryCard
        effective={null}
        selectedPack={{
          policyPackId: "pack-1",
          name: "Catalog pack",
          packType: "Regulatory",
          currentVersion: "1.0.0",
        } as never}
        enforcedRuleCount={0}
        canMutatePacks={false}
        onOpenCatalog={() => {}}
      />,
    );

    expect(screen.getByText("Not loaded")).toBeInTheDocument();
    expect(screen.queryByText(/Version/)).not.toBeInTheDocument();
    expect(screen.getByText(/Effective policy pack set not loaded/)).toBeInTheDocument();
    expect(screen.queryByText(/is enabled for this workspace/)).not.toBeInTheDocument();
  });

  it("does not present a registered pack as active when the effective set is empty", () => {
    render(
      <PolicyPacksActivePackSummaryCard
        effective={{ ...workspace, packs: [] }}
        selectedPack={catalogSelection}
        enforcedRuleCount={0}
        canMutatePacks={false}
        onOpenCatalog={() => {}}
      />,
    );

    expect(screen.getByText("No active pack")).toBeInTheDocument();
    expect(screen.queryByText("Catalog-only pack")).not.toBeInTheDocument();
    expect(screen.queryByText(/Version 9\.0\.0/)).not.toBeInTheDocument();
    expect(screen.queryByRole("link", { name: "View pack details" })).not.toBeInTheDocument();
  });

  it("uses the resolved pack's status and metadata rather than the catalog selection", () => {
    render(
      <PolicyPacksActivePackSummaryCard
        effective={{
          ...workspace,
          packs: [{
            policyPackId: "active-pack", name: "Resolved pack", version: "", packType: "BuiltIn", contentJson: "{}",
          }],
        }}
        selectedPack={catalogSelection}
        enforcedRuleCount={2}
        canMutatePacks={false}
        onOpenCatalog={() => {}}
      />,
    );

    expect(screen.getByText("Resolved pack")).toBeInTheDocument();
    expect(screen.getByText("Enabled in workspace")).toBeInTheDocument();
    expect(screen.getByText("Template pack")).toBeInTheDocument();
    expect(screen.getByText("Version not returned")).toBeInTheDocument();
    expect(screen.queryByText(/Version 9\.0\.0/)).not.toBeInTheDocument();
    expect(screen.queryByRole("link", { name: "View pack details" })).not.toBeInTheDocument();
  });

  it("links to the pack shown on the card when the effective set contains several packs", () => {
    render(
      <PolicyPacksActivePackSummaryCard
        effective={{
          ...workspace,
          packs: [
            {
              policyPackId: "demo-enterprise-privacy-pack",
              name: "Enterprise Privacy",
              version: "2.0.0",
              packType: "BuiltIn",
              contentJson: '{"metadata":{"ruleSetId":"enterprise-privacy-v2"}}',
            },
            {
              policyPackId: "demo-healthcare-claims-pack",
              name: "Healthcare Claims",
              version: "3.0.0",
              packType: "BuiltIn",
              contentJson: '{"metadata":{"ruleSetId":"healthcare-claims-v3"}}',
            },
          ],
        }}
        selectedPack={catalogSelection}
        enforcedRuleCount={2}
        canMutatePacks={false}
        onOpenCatalog={() => {}}
      />,
    );

    expect(screen.getByText("Enterprise Privacy")).toBeInTheDocument();
    expect(screen.getByText("Version 2.0.0")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "View pack details" })).toHaveAttribute(
      "href", "/governance/policy-packs/demo-enterprise-privacy-pack",
    );
  });
});
