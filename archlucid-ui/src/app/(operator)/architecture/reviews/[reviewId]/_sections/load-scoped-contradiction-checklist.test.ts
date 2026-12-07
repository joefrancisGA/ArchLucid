import { beforeEach, describe, expect, it, vi } from "vitest";
import type { RunDetail } from "@/types/authority";

const { get, scope } = vi.hoisted(() => ({ get: vi.fn(), scope: vi.fn() }));
vi.mock("server-only", () => ({}));
vi.mock("@/lib/api/architecture-runs-read-detail-artifacts", () => ({ getRunDetail: get }));
vi.mock("@/lib/server-run-scope", () => ({ resolveServerScopeHeadersForRun: scope }));

import { loadRunDetailGraphContradiction } from "./load-run-detail-graph-contradiction";
import { loadScopedContradictionChecklist } from "./load-scoped-contradiction-checklist";

const runId = "c3064e60-85f6-41af-96d6-e8374e7b60b6";
const project = "b7f265f8-8a2e-4f04-8ffa-f43adac04930";
const inputs = { run: { runId, scopeProjectId: project }, analysisCoverage: { reasonCodes: ["unresolved_evidence_conflict"] } };
const captured = {
  findingId: "report", findingType: "EvidenceContradiction", policyRuleId: "unresolved-evidence-contradiction",
  properties: { "evidenceContradiction.review.v1": JSON.stringify({ schemaVersion: 1, nextStep: "Compare both receipts.",
    observations: [
      { value: "true", source: "a", evidenceReference: "first", provenance: "ObservedFact" },
      { value: "false", source: "b", evidenceReference: "second", provenance: "ObservedFact" },
    ],
  }) },
};

describe("deferred review contradiction hydration", () => {
  beforeEach(() => {
    get.mockReset();
    scope.mockReset();
    scope.mockResolvedValue({ "x-project-id": project });
  });

  it("loads only the scoped contradiction from the existing authenticated review envelope", async () => {
    get.mockResolvedValue({ data: { ...inputs,
      findingsSnapshot: { checklistCoverage: [captured, { findingId: "other", title: "ordinary" }] } } });
    const result = await loadScopedContradictionChecklist(runId, inputs as unknown as RunDetail);
    expect(scope).toHaveBeenCalledExactlyOnceWith(runId);
    expect(get).toHaveBeenCalledExactlyOnceWith(runId, { scopeHeaders: { "x-project-id": project } });
    expect(result.checklistCoverage.map((r) => r.findingId)).toEqual(["report"]);
    expect(result.checklistCoverage[0]?.contradiction?.observations.map((r) => r.value)).toEqual(["true", "false"]);
  });

  it("does not fetch normal summaries or a different effective project", async () => {
    await loadScopedContradictionChecklist(runId, { ...inputs, analysisCoverage: null } as unknown as RunDetail);
    scope.mockResolvedValue({ "x-project-id": "other" });
    await loadScopedContradictionChecklist(runId, inputs as unknown as RunDetail);
    expect(get).not.toHaveBeenCalled();
  });

  it.each([{ runId: "other", scopeProjectId: project }, { runId, scopeProjectId: "another" }])(
    "does not reuse a mismatched returned run or project", async (run) => {
      get.mockResolvedValue({ data: { run, findingsSnapshot: { checklistCoverage: [captured] } } });
      const result = await loadScopedContradictionChecklist(runId, inputs as unknown as RunDetail);
      expect(result.checklistCoverage).toEqual([]);
    },
  );

  it("passes anchor graphSnapshotId into scoped contradiction checklist loading", async () => {
    const graphSnapshotId = "fca1a8eb-f9a3-45d7-a515-7abf3ad2a93b";
    const anchoredSummary = {
      ...inputs,
      run: { ...inputs.run, graphSnapshotId },
    } as unknown as RunDetail;
    get.mockResolvedValue({
      data: { ...anchoredSummary, findingsSnapshot: { checklistCoverage: [captured] } },
    });

    await loadScopedContradictionChecklist(runId, anchoredSummary, graphSnapshotId);

    expect(get).toHaveBeenCalledExactlyOnceWith(runId, { scopeHeaders: { "x-project-id": project } });
  });

  it("binds graph alternatives to the same authorized graph snapshot", async () => {
    const run = { ...inputs.run, graphSnapshotId: "fca1a8eb-f9a3-45d7-a515-7abf3ad2a93b" };
    const anchor = { ...inputs, run } as unknown as RunDetail;
    const snapshot = { checklistCoverage: [captured] };
    get.mockResolvedValueOnce({ data: { ...inputs, run, findingsSnapshot: snapshot } });
    await expect(loadRunDetailGraphContradiction(runId, anchor)).resolves.toEqual(["false / true"]);
    get.mockResolvedValueOnce({ data: { ...inputs, run: { ...run, graphSnapshotId: "other" }, findingsSnapshot: snapshot } });
    await expect(loadRunDetailGraphContradiction(runId, anchor)).resolves.toEqual([]);
  });

  it("keeps inaccessible detail unavailable", async () => {
    get.mockRejectedValue(new Error("denied"));
    const result = await loadScopedContradictionChecklist(runId, inputs as unknown as RunDetail);
    expect(result.checklistCoverage).toEqual([]);
  });
});
