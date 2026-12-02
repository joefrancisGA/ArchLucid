import { act, render, screen } from "@testing-library/react";
import { expect, it, vi } from "vitest";

import type { GovernanceApprovalRequest } from "@/types/governance-workflow";
import { GovernanceApprovalLineageNextRequestFooterClient } from "./GovernanceApprovalLineageNextRequestFooterClient";

const pending = vi.hoisted(() => new Map<string, (rows: GovernanceApprovalRequest[]) => void>());

vi.mock("@/lib/api", () => ({
  listApprovalRequests: (runId: string) => new Promise<GovernanceApprovalRequest[]>((resolve) => {
    pending.set(runId, resolve);
  }),
}));

function queue(runId: string): GovernanceApprovalRequest[] {
  const base = {
    runId,
    manifestVersion: "v1",
    sourceEnvironment: "dev",
    targetEnvironment: "test",
    status: "Pending",
    requestedBy: "example@example.test",
    reviewedBy: null,
    requestComment: null,
    reviewComment: null,
    reviewedUtc: null,
  };
  return [
    { ...base, approvalRequestId: `${runId}-current`, requestedUtc: "2026-10-02T00:00:00Z" },
    { ...base, approvalRequestId: `${runId}-next`, requestedUtc: "2026-10-01T00:00:00Z" },
  ];
}

it("keeps the next request for the current review after an earlier queue response resolves", async () => {
  const view = render(<GovernanceApprovalLineageNextRequestFooterClient runId="first" currentApprovalRequestId="first-current" />);
  view.rerender(<GovernanceApprovalLineageNextRequestFooterClient runId="second" currentApprovalRequestId="second-current" />);

  await act(async () => pending.get("second")!(queue("second")));
  expect(screen.getByRole("link", { name: "Open next lineage" })).toHaveAttribute(
    "href", "/governance/approval-requests/second-next/lineage",
  );

  await act(async () => pending.get("first")!(queue("first")));
  expect(screen.getByRole("link", { name: "Open next lineage" })).toHaveAttribute(
    "href", "/governance/approval-requests/second-next/lineage",
  );
});
