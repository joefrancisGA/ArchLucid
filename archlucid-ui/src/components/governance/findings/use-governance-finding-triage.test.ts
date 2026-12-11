import { act, renderHook } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import type { GovernanceFindingQueueRow } from "@/app/(operator)/governance/findings/governance-finding-queue-row";
import { useGovernanceFindingTriage } from "@/components/governance/findings/use-governance-finding-triage";

function findingRow(findingId: string): GovernanceFindingQueueRow {
  return {
    recordKind: "finding",
    findingId,
    runId: "run-1",
    title: "Gap",
    severity: "High",
    agingDays: 1,
    revisitDueUtc: null,
    policyRuleId: null,
    disposition: "open",
    resourceId: null,
    resourceDisplayName: null,
    insightDensityScore: 50,
  } as GovernanceFindingQueueRow;
}

describe("useGovernanceFindingTriage", () => {
  it("opens triage for a row matched by trimmed finding id", () => {
    const padded = findingRow("  finding-a  ");
    const { result } = renderHook(() => useGovernanceFindingTriage([padded]));

    act(() => {
      result.current.openForRow({ ...padded, findingId: "finding-a" });
    });

    expect(result.current.open).toBe(true);
    expect(result.current.activeRow?.findingId).toBe("  finding-a  ");
    expect(result.current.activeIndex).toBe(0);
  });

  it("does not open triage when the row is not in the displayed finding list", () => {
    const rows = [findingRow("finding-a")];
    const { result } = renderHook(() => useGovernanceFindingTriage(rows));

    act(() => {
      result.current.openForRow(findingRow("finding-missing"));
    });

    expect(result.current.open).toBe(false);
    expect(result.current.activeRow).toBeNull();
  });

  it("close clears open state but keeps the last active row until selection changes", () => {
    const rows = [findingRow("finding-a"), findingRow("finding-b")];
    const { result } = renderHook(() => useGovernanceFindingTriage(rows));

    act(() => {
      result.current.openAtIndex(1);
    });

    expect(result.current.open).toBe(true);
    expect(result.current.activeRow?.findingId).toBe("finding-b");

    act(() => {
      result.current.close();
    });

    expect(result.current.open).toBe(false);
    expect(result.current.activeRow?.findingId).toBe("finding-b");
  });
});
