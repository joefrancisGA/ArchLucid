import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import type { EffectivePolicyPackSet, PolicyPack } from "@/types/policy-packs";

import { PolicyPacksMetricStrip } from "./PolicyPacksMetricStrip";
import { POLICY_PACKS_EFFECTIVE_LAYERS_NOT_LOADED_LINE } from "@/lib/policy/policy-packs-workspace-status-copy";

describe("PolicyPacksMetricStrip", () => {
  it("shows not loaded helper when effective set is null even with workspace assignments", () => {
    render(
      <PolicyPacksMetricStrip
        buyerPolishedShell={false}
        packCount={3}
        workspaceAssignmentCount={2}
        effective={null}
        selectedPackSummary={undefined}
      />,
    );

    expect(screen.getByText("Not loaded")).toBeInTheDocument();
    expect(screen.getByTestId("policy-packs-effective-layers-helper")).toHaveTextContent(
      POLICY_PACKS_EFFECTIVE_LAYERS_NOT_LOADED_LINE,
    );
    expect(screen.queryByText("Resolved for current scope")).not.toBeInTheDocument();
  });

  it("shows resolved layer helper when the effective set is loaded", () => {
    const effective: EffectivePolicyPackSet = {
      tenantId: "tenant-1",
      workspaceId: "workspace-1",
      projectId: "project-1",
      packs: [{ policyPackId: "a" } as EffectivePolicyPackSet["packs"][number], { policyPackId: "b" } as EffectivePolicyPackSet["packs"][number]],
    };
    const selectedPackSummary: PolicyPack = {
      policyPackId: "a",
      tenantId: "tenant-1",
      workspaceId: "workspace-1",
      projectId: "project-1",
      name: "Selected pack",
      description: "",
      packType: "ProjectCustom",
      distributionScope: "workspace",
      status: "active",
      createdUtc: "2026-01-01T00:00:00Z",
      activatedUtc: null,
      currentVersion: "1.0.0",
    };

    render(
      <PolicyPacksMetricStrip
        buyerPolishedShell={false}
        packCount={4}
        workspaceAssignmentCount={2}
        effective={effective}
        selectedPackSummary={selectedPackSummary}
      />,
    );

    expect(screen.getByText("2")).toBeInTheDocument();
    expect(screen.getAllByText("Selected pack")).toHaveLength(2);
    expect(screen.getByTestId("policy-packs-effective-layers-helper")).toHaveTextContent(/Resolved for current scope/i);
  });
});
