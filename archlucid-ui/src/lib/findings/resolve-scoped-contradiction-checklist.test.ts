import { beforeEach, describe, expect, it, vi } from "vitest";
import type { RunDetail } from "@/types/authority";

import { resolveScopedContradictionChecklist } from "./resolve-scoped-contradiction-checklist";

const runId = "c3064e60-85f6-41af-96d6-e8374e7b60b6";
const project = "b7f265f8-8a2e-4f04-8ffa-f43adac04930";
const inputs = { run: { runId, scopeProjectId: project }, analysisCoverage: { reasonCodes: ["unresolved_evidence_conflict"] } };
const captured = {
  findingId: "report",
  findingType: "EvidenceContradiction",
  policyRuleId: "unresolved-evidence-contradiction",
  properties: {
    "evidenceContradiction.review.v1": JSON.stringify({
      schemaVersion: 1,
      nextStep: "Compare both receipts.",
      observations: [
        { value: "true", source: "a", evidenceReference: "first", provenance: "ObservedFact" },
        { value: "false", source: "b", evidenceReference: "second", provenance: "ObservedFact" },
      ],
    }),
  },
};

describe("resolveScopedContradictionChecklist", () => {
  const fetchRunDetail = vi.fn();
  const resolveScopeProjectId = vi.fn();
  const resolveScopeHeaders = vi.fn();

  beforeEach(() => {
    fetchRunDetail.mockReset();
    resolveScopeProjectId.mockReset();
    resolveScopeHeaders.mockReset();
    resolveScopeProjectId.mockResolvedValue(project);
    resolveScopeHeaders.mockResolvedValue({ "x-project-id": project });
  });

  it("loads only the scoped contradiction from the authenticated review envelope", async () => {
    fetchRunDetail.mockResolvedValue({
      ...inputs,
      findingsSnapshot: { checklistCoverage: [captured, { findingId: "other", title: "ordinary" }] },
    });
    const result = await resolveScopedContradictionChecklist(runId, inputs as unknown as RunDetail, undefined, {
      resolveScopeProjectId,
      resolveScopeHeaders,
      fetchRunDetail,
    });
    expect(resolveScopeHeaders).toHaveBeenCalledOnce();
    expect(fetchRunDetail).toHaveBeenCalledExactlyOnceWith(runId, { "x-project-id": project });
    expect(result.checklistCoverage.map((r) => r.findingId)).toEqual(["report"]);
    expect(result.checklistCoverage[0]?.contradiction?.observations.map((r) => r.value)).toEqual(["true", "false"]);
  });

  it("does not fetch when coverage does not signal a conflict", async () => {
    await resolveScopedContradictionChecklist(
      runId,
      { ...inputs, analysisCoverage: null } as unknown as RunDetail,
      undefined,
      { resolveScopeProjectId, resolveScopeHeaders, fetchRunDetail },
    );
    resolveScopeProjectId.mockResolvedValue("other");
    await resolveScopedContradictionChecklist(runId, inputs as unknown as RunDetail, undefined, {
      resolveScopeProjectId,
      resolveScopeHeaders,
      fetchRunDetail,
    });
    expect(fetchRunDetail).not.toHaveBeenCalled();
  });
});