import { act, fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { PolicyPackWorkspaceAttachPreviewDialog } from "@/components/policy/PolicyPackWorkspaceAttachPreviewDialog";
import { dryRunPolicyPack } from "@/lib/api";
import type { PolicyPackWorkspaceSelectionItem } from "@/types/policy-packs";
import type { PolicyPackDryRunResponse } from "@/types/policy-pack-dry-run";

vi.mock("@/lib/api", async (importOriginal) => ({
  ...await importOriginal<typeof import("@/lib/api")>(),
  dryRunPolicyPack: vi.fn(),
}));

const source: PolicyPackWorkspaceSelectionItem = {
  assignmentId: "assignment-a",
  policyPackId: "pack-a",
  name: "First pack",
  description: "",
  packType: "ProjectCustom",
  currentVersion: "1",
  isEnabled: true,
  isGloballyActive: true,
  isOrganizationRequired: false,
};
const other: PolicyPackWorkspaceSelectionItem = {
  ...source, assignmentId: "assignment-b", policyPackId: "pack-b", name: "Second pack",
};
const response = {
  page: 1, returnedRuns: 1, totalRequestedRuns: 1,
  deltaCounts: { evaluated: 1, wouldBlock: 1, wouldAllow: 0, runMissing: 0 },
} as PolicyPackDryRunResponse;
const staleHeadline = "Simulation would block one or more reviews";
const props = { nextEnabled: false, onOpenChange: vi.fn(), onConfirm: vi.fn(async () => {}) };

describe("workspace policy pack preview session", () => {
  it("discards a completed dry-run when the operator cancels and opens another pack", async () => {
    vi.mocked(dryRunPolicyPack).mockResolvedValueOnce(response);
    const view = render(<PolicyPackWorkspaceAttachPreviewDialog {...props} open item={source} />);
    fireEvent.click(screen.getByRole("button", { name: "Run impact preview" }));
    expect(await screen.findByText(staleHeadline)).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Cancel" }));
    view.rerender(<PolicyPackWorkspaceAttachPreviewDialog {...props} open={false} item={null} />);
    view.rerender(<PolicyPackWorkspaceAttachPreviewDialog {...props} open item={other} />);

    expect(screen.getByText("Second pack")).toBeInTheDocument();
    expect(screen.queryByText(staleHeadline)).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Run impact preview" })).toBeEnabled();
  });

  it("does not render a pending preview response under a different open assignment", async () => {
    const pending = Promise.withResolvers<PolicyPackDryRunResponse>();
    vi.mocked(dryRunPolicyPack).mockReturnValueOnce(pending.promise);
    const view = render(<PolicyPackWorkspaceAttachPreviewDialog {...props} open item={source} />);
    fireEvent.click(screen.getByRole("button", { name: "Run impact preview" }));
    view.rerender(<PolicyPackWorkspaceAttachPreviewDialog {...props} open item={other} />);
    await act(async () => pending.resolve(response));

    expect(screen.getByText("Second pack")).toBeInTheDocument();
    expect(screen.queryByText(staleHeadline)).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Run impact preview" })).toBeEnabled();
  });
});
