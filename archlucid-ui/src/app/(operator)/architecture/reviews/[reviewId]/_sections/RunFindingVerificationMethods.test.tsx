import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { RunFindingVerificationMethods } from "./RunFindingVerificationMethods";

const { get, scope } = vi.hoisted(() => ({
  get: vi.fn(),
  scope: {
    tenantId: "10000000-0000-0000-0000-000000000001",
    workspaceId: "10000000-0000-0000-0000-000000000002",
    projectId: "10000000-0000-0000-0000-000000000003",
  },
}));
vi.mock("@/lib/api/http", () => ({ apiGet: get }));
vi.mock("@/hooks/use-operator-scope-query-key", () => ({ useOperatorScopeQueryKey: () => scope }));

const runId = "10000000-0000-0000-0000-000000000004";
const reportId = "10000000-0000-0000-0000-000000000005";
const originalProject = scope.projectId;

function proof(id: string, method: string, independence: string, scopeOverride = {}) {
  return { findingId: id, verificationProvenance: {
    ...scope, ...scopeOverride, schemaVersion: 1, subjectId: id, subjectKind: "Finding", method, independence,
  } };
}

function load() {
  fireEvent.click(screen.getByText("Recorded finding verification methods"));
  fireEvent.change(screen.getByLabelText("Verification report ID"), { target: { value: reportId } });
  fireEvent.click(screen.getByRole("button", { name: "Load recorded methods" }));
}

afterEach(() => {
  cleanup();
  get.mockReset();
  scope.projectId = originalProject;
});

describe("recorded finding verification methods", () => {
  it("does not fetch until requested and labels only bound stored methods", async () => {
    get.mockResolvedValue({ runId, reportId, results: [
      proof("self", "SelfCheck", "SameGenerator"),
      proof("independent", "IndependentModel", "Independent"),
      proof("unverified", "IndependentModel", "Unknown"),
      proof("human", "HumanAdjudication", "Independent"),
      proof("wrong", "HumanAdjudication", "Independent", { subjectId: "other", projectId: "different" }),
      { findingId: "missing" },
    ] });
    render(<RunFindingVerificationMethods runId={runId} />);
    expect(get).not.toHaveBeenCalled();
    load();
    expect(get).toHaveBeenCalledWith(`/v1/runs/${runId}/finding-verification/${reportId}`, expect.anything());
    expect(await screen.findByText("self — Model self-check")).toBeTruthy();
    expect(screen.getByText("independent — Independent model check")).toBeTruthy();
    expect(screen.getByText("unverified — Model check with independence unverified")).toBeTruthy();
    expect(screen.getByText("human — Human adjudication")).toBeTruthy();
    expect(screen.getByText("wrong — No bound verification method recorded")).toBeTruthy();
    expect(screen.getByText("missing — No bound verification method recorded")).toBeTruthy();
  });

  it("does not render an unexpected report as proof", async () => {
    get.mockResolvedValue({ runId, reportId: runId, results: [proof("human", "HumanAdjudication", "Independent")] });
    render(<RunFindingVerificationMethods runId={runId} />);
    load();
    expect(await screen.findByText(/could not be loaded/)).toBeTruthy();
    expect(screen.queryByText(/Human adjudication/)).toBeNull();
  });

  it("clears a loaded report on a scope change", async () => {
    get.mockResolvedValue({ runId, reportId, results: [proof("human", "HumanAdjudication", "Independent")] });
    const { rerender } = render(<RunFindingVerificationMethods runId={runId} />);
    load();
    expect(await screen.findByText(/Human adjudication/)).toBeTruthy();
    scope.projectId = reportId;
    rerender(<RunFindingVerificationMethods runId={runId} />);
    expect(screen.queryByText(/Human adjudication/)).toBeNull();
  });
});
