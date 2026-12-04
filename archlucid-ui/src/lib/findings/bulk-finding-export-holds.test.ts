import { describe, expect, it } from "vitest";
import type { QuickDecisionFinding } from "@/lib/quick-decision-finding-from-detail";
import { overlayBulkFindingExportHolds, type ReadFindingExportPage } from "./bulk-finding-export-holds";
import { buildQuickDecisionFindingsCsv, buildRunFindingsItsmJsonExportDocument } from "@/lib/runs/run-findings-itsm-export";

const runId = "00000000-0000-4000-8000-000000000011";
const snapshot = "00000000-0000-4000-8000-000000000022";
const cursor = "00000000-0000-4000-8000-000000000033";
const signal = new AbortController().signal;
const item = (findingId: string, hold: string | null) => ({ findingId, temporalConclusionHold: hold });

function finding(id: string): QuickDecisionFinding {
  return {
    findingId: id, title: id, recommendation: "Verify", severityValue: 1, findingOrder: 1,
    aiReasoning: { wireJson: "{}", reasoningTrace: "" }, isMuted: false, muteReason: null,
    enforcementTier: "PolicyViolation", classification: "DecisionGradeFinding",
  };
}

describe("bulk decision-grade export temporal holds", () => {
  it("uses one scoped request per page, retains later holds, and omits unmatched claims", async () => {
    const source = [finding("ordinary"), finding("held"), finding("missing")];
    const reads: string[] = [];
    const read: ReadFindingExportPage = async query => {
      reads.push(query.toString());
      return query.has("cursorFindingRecordId")
        ? { runId, findingsSnapshotId: snapshot, hasMore: false, items: [item("HELD", "incompatible")] }
        : { runId, findingsSnapshotId: snapshot, hasMore: true, nextCursorSortOrder: 4,
            nextCursorFindingRecordId: cursor, items: [item("ordinary", null), item("held", null)] };
    };
    const result = await overlayBulkFindingExportHolds(runId, source, read, signal);
    expect(reads).toHaveLength(2);
    expect(reads[1]).toContain(`cursorFindingRecordId=${cursor}`);
    expect(result.map(f => f.temporalConclusionHold)).toEqual([null, "incompatible", "unknown"]);
    expect(source[1].temporalConclusionHold).toBeUndefined();
    const csv = buildQuickDecisionFindingsCsv(runId, result);
    expect(csv).toContain("Rows omitted due to insufficient timing evidence: 2");
    expect(csv).toContain("ordinary");
    expect(csv).not.toMatch(/^held,/m);
    expect(csv).not.toMatch(/^missing,/m);
    const json = buildRunFindingsItsmJsonExportDocument(runId, result, "https://example.test");
    expect(json.workItems.map(w => w.findingId)).toEqual(["ordinary"]);
    expect(json.omittedTemporalHoldCount).toBe(2);
  });

  it.each(["other run", "other snapshot", "missing projection", "repeated cursor"])("refuses %s", async what => {
    const rows = [item("ordinary", null)];
    const read: ReadFindingExportPage = async query => ({
      runId: what === "other run" ? snapshot : runId,
      findingsSnapshotId: what === "other snapshot" && query.has("cursorFindingRecordId") ? cursor : snapshot,
      hasMore: true,
      nextCursorSortOrder: 4,
      nextCursorFindingRecordId: cursor,
      items: what === "missing projection" ? [{ findingId: "ordinary" }] : rows,
    });
    await expect(overlayBulkFindingExportHolds(runId, [finding("ordinary")], read, signal)).rejects.toThrow(/scoped findings snapshot/);
  });
});
