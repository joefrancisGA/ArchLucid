import { act, render, screen } from "@testing-library/react";
import { expect, it, vi } from "vitest";

import { FindingInspectNextFindingEvidenceFooterClient } from "./FindingInspectNextFindingEvidenceFooterClient";

const mocked = vi.hoisted(() => ({
  pending: new Map<string, () => void>(),
}));

vi.mock("@/lib/api", () => ({
  getRunDetail: (runId: string) => new Promise((resolve) => {
    mocked.pending.set(runId, () => resolve({ data: { run: { runId } } }));
  }),
}));

vi.mock("@/lib/operator/operator-response-guards", () => ({
  coerceRunDetail: (value: unknown) => ({ ok: true, value }),
}));

vi.mock("@/lib/findings/resolve-next-finding-in-review", () => ({
  resolveNextFindingInReviewForRunDetail: (detail: { run: { runId: string } }) => ({
    title: `Next in ${detail.run.runId}`,
    findingId: "example-next",
    href: `/example/${detail.run.runId}`,
  }),
}));

it("keeps the next-finding link for the current review after an older read resolves", async () => {
  const { rerender } = render(<FindingInspectNextFindingEvidenceFooterClient runId="previous-review" findingId="example-previous" />);
  rerender(<FindingInspectNextFindingEvidenceFooterClient runId="current-review" findingId="example-current" />);

  await act(async () => mocked.pending.get("current-review")!());
  const link = screen.getByRole("link", { name: "Open next evidence trace" });
  expect(link).toHaveAttribute("href", "/example/current-review");

  await act(async () => mocked.pending.get("previous-review")!());
  expect(link).toHaveAttribute("href", "/example/current-review");
});
