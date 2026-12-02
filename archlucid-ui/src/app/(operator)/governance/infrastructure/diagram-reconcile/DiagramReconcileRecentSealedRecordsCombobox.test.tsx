import { act, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { useEffectiveOperatorScopeRecord } from "@/hooks/use-effective-operator-scope";
import { loadProjectRunsMergedWithDemoFallback } from "@/lib/operator/operator-run-picker-client";
import type { RunSummary } from "@/types/authority";

import { DiagramReconcileRecentSealedRecordsCombobox } from "./DiagramReconcileRecentSealedRecordsCombobox";

vi.mock("@/hooks/use-effective-operator-scope", () => ({ useEffectiveOperatorScopeRecord: vi.fn() }));
vi.mock("@/lib/operator/operator-run-picker-client", () => ({ loadProjectRunsMergedWithDemoFallback: vi.fn() }));

function scope(projectId: string): ReturnType<typeof useEffectiveOperatorScopeRecord> {
  return { tenantId: "tenant", workspaceId: "workspace", projectId, workspaceLabel: "", projectLabel: "" };
}

function record(runId: string, projectId: string): RunSummary {
  return { runId, projectId, createdUtc: "2026-01-01T00:00:00Z", hasGoldenManifest: true };
}

describe("recent sealed records", () => {
  it("removes the previous scope's options before the new scope finishes loading", async () => {
    const currentScope = vi.mocked(useEffectiveOperatorScopeRecord);
    const loadRuns = vi.mocked(loadProjectRunsMergedWithDemoFallback);
    const next = Promise.withResolvers<Awaited<ReturnType<typeof loadProjectRunsMergedWithDemoFallback>>>();
    currentScope.mockReturnValue(scope("first-project"));
    loadRuns.mockResolvedValueOnce({
      items: [record("previous-record", "first-project")], loadError: false,
    }).mockReturnValueOnce(next.promise);
    const props = { onSelectRunId: vi.fn(), selectedRunId: "" };
    const { rerender } = render(<DiagramReconcileRecentSealedRecordsCombobox {...props} />);

    expect(await screen.findByRole("option", { name: /previous-record/ })).toBeInTheDocument();
    currentScope.mockReturnValue(scope("second-project"));
    rerender(<DiagramReconcileRecentSealedRecordsCombobox {...props} />);

    expect(screen.queryByRole("option", { name: /previous-record/ })).not.toBeInTheDocument();
    await act(async () => next.resolve({ items: [record("new-record", "second-project")], loadError: false }));
    expect(screen.getByRole("option", { name: /new-record/ })).toBeInTheDocument();
  });
});
