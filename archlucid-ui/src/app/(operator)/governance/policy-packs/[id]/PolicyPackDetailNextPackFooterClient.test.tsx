import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, waitFor } from "@testing-library/react";
import type { ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";

import { writeOperatorScopeToStorage } from "@/lib/operator/operator-scope-storage";
import type { PolicyPack } from "@/types/policy-packs";

import { PolicyPackDetailNextPackFooterClient } from "./PolicyPackDetailNextPackFooterClient";

const listPolicyPacks = vi.hoisted(() => vi.fn());

vi.mock("@/lib/api", () => ({
  listPolicyPacks,
}));

vi.mock("next/navigation", () => ({
  usePathname: () => "/compliance/policy-packs/pack-1",
}));

const tenantA = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
const workspaceA = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
const projectA = "cccccccc-cccc-cccc-cccc-cccccccccccc";

function pack(policyPackId: string, name: string, createdUtc: string): PolicyPack {
  return {
    policyPackId,
    tenantId: tenantA,
    workspaceId: workspaceA,
    projectId: projectA,
    name,
    description: "",
    packType: "Custom",
    distributionScope: "Tenant",
    status: "Active",
    createdUtc,
    currentVersion: "1",
  };
}

function renderFooter(ui: ReactNode) {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  });

  return render(<QueryClientProvider client={client}>{ui}</QueryClientProvider>);
}

describe("PolicyPackDetailNextPackFooterClient", () => {
  it("does not update state after unmount when the pack list rejects", async () => {
    writeOperatorScopeToStorage({ tenantId: tenantA, workspaceId: workspaceA, projectId: projectA });
    let rejectList: ((reason: Error) => void) | undefined;
    listPolicyPacks.mockReturnValue(
      new Promise<never>((_resolve, reject) => {
        rejectList = reject;
      }),
    );

    const { unmount } = renderFooter(<PolicyPackDetailNextPackFooterClient policyPackId="pack-1" />);
    unmount();

    expect(rejectList).toBeDefined();
    rejectList?.(new Error("network"));
    await Promise.resolve();
    await Promise.resolve();
  });

  it("renders the next pack in recency order after the current pack", async () => {
    writeOperatorScopeToStorage({ tenantId: tenantA, workspaceId: workspaceA, projectId: projectA });
    listPolicyPacks.mockResolvedValue([
      pack("pack-1", "Current pack", "2026-02-01T00:00:00.000Z"),
      pack("pack-2", "Next pack", "2026-01-01T00:00:00.000Z"),
    ]);

    renderFooter(<PolicyPackDetailNextPackFooterClient policyPackId="pack-1" />);

    expect(await screen.findByTestId("policy-pack-detail-next-pack-footer")).toBeInTheDocument();
    expect(screen.getByText("Next pack")).toBeInTheDocument();
    await waitFor(() => {
      expect(screen.getByTestId("policy-pack-detail-next-pack-action")).toHaveAttribute(
        "href",
        expect.stringContaining("pack-2"),
      );
    });
  });
});
