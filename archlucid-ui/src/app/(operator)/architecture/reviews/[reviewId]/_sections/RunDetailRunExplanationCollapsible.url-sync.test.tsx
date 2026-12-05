import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { createElement, useSyncExternalStore, type ReactNode } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import type { RunDetail } from "@/types/authority";
import { RUN_ASSESSMENT_NARRATIVE_OPEN_PARAM } from "@/lib/reviews/run-assessment-narrative-url";

import { loadScopedContradictionChecklist } from "./load-scoped-contradiction-checklist";
import { RunDetailRunExplanationCollapsible } from "./RunDetailRunExplanationCollapsible";

const { download, readRunDetail, resolveScope } = vi.hoisted(() => ({
  download: vi.fn<(blob: Blob, name: string) => Promise<void>>().mockResolvedValue(undefined),
  readRunDetail: vi.fn(),
  resolveScope: vi.fn(),
}));
vi.mock("@/lib/api/downloads-blob-trigger-browser", () => ({ triggerBrowserBlobDownload: download }));
vi.mock("server-only", () => ({}));
vi.mock("@/lib/api/architecture-runs-read-detail-artifacts", () => ({ getRunDetail: readRunDetail }));
vi.mock("@/lib/server-run-scope", () => ({ resolveServerScopeHeadersForRun: resolveScope }));

const searchParamsHarness = vi.hoisted(() => {
  const listeners = new Set<() => void>();
  const state = { query: "reviewTab=overview" };

  return {
    state,
    subscribe(listener: () => void): () => void {
      listeners.add(listener);

      return () => {
        listeners.delete(listener);
      };
    },
    applyQuery(query: string): void {
      state.query = query;

      for (const listener of listeners) {
        listener();
      }
    },
    reset(): void {
      state.query = "reviewTab=overview";
    },
  };
});

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/run-abc",
  useSearchParams: () => new URLSearchParams(searchParamsHarness.state.query),
}));

vi.mock("./run-detail-explanation-collapsible-deferred-chunks", () => ({
  RunDetailFindingsWorkspaceDeferred: () => <div data-testid="findings-workspace-deferred" />,
  RunExplanationSectionDeferred: () => null,
  FindingsWhatIfAnalysisPanelDeferred: () => null,
  RunFindingExplainabilityTableDeferred: () => null,
}));

vi.mock("./RunDetailSponsorModeExplanationCard", () => ({
  RunDetailSponsorModeExplanationCard: () => null,
}));

function SearchParamsRerenderHost({ children }: { readonly children: ReactNode }) {
  useSyncExternalStore(
    searchParamsHarness.subscribe,
    () => searchParamsHarness.state.query,
    () => "reviewTab=overview",
  );

  return createElement("div", null, children);
}

const emptyInsightDensityView = { checklistCoverage: [], curation: null };

describe("RunDetailRunExplanationCollapsible URL sync", () => {
  beforeEach(() => {
    searchParamsHarness.reset();
    window.history.replaceState({}, "", "/architecture/reviews/run-abc?reviewTab=overview");
  });

  it("follows runAssessmentNarrativeOpen query changes without a popstate event", async () => {
    const { rerender } = render(
      <SearchParamsRerenderHost>
        <RunDetailRunExplanationCollapsible
          runId="run-abc"
          buyerPolishedArtifactTable={false}
          quickDecisionFindings={[]}
          quickDecisionFromExplanationFallback={false}
          findingWireSnapshots={{}}
          findingCountDisplay={0}
          warningCountDisplay={0}
          explanationSummary={null}
          explanationFailure={null}
          baselineAnnualCostUsd={null}
          decisionExplainability={null}
          insightDensityView={emptyInsightDensityView}
        />
      </SearchParamsRerenderHost>,
    );

    const narrativeDetails = () => screen.getByTestId("run-detail-assessment-narrative");
    expect(narrativeDetails()).not.toHaveAttribute("open");

    searchParamsHarness.applyQuery(`reviewTab=overview&${RUN_ASSESSMENT_NARRATIVE_OPEN_PARAM}=1`);
    window.history.replaceState(
      {},
      "",
      `/architecture/reviews/run-abc?reviewTab=overview&${RUN_ASSESSMENT_NARRATIVE_OPEN_PARAM}=1`,
    );
    rerender(
      <SearchParamsRerenderHost>
        <RunDetailRunExplanationCollapsible
          runId="run-abc"
          buyerPolishedArtifactTable={false}
          quickDecisionFindings={[]}
          quickDecisionFromExplanationFallback={false}
          findingWireSnapshots={{}}
          findingCountDisplay={0}
          warningCountDisplay={0}
          explanationSummary={null}
          explanationFailure={null}
          baselineAnnualCostUsd={null}
          decisionExplainability={null}
          insightDensityView={emptyInsightDensityView}
        />
      </SearchParamsRerenderHost>,
    );

    await waitFor(() => {
      expect(narrativeDetails()).toHaveAttribute("open");
    });
  });
});

describe("Architecture review coverage disclosure", () => {
  const runId = "c3064e60-85f6-41af-96d6-e8374e7b60b6";
  const project = "b7f265f8-8a2e-4f04-8ffa-f43adac04930";
  const otherProject = "60757ee0-d4a6-4b49-a37f-4437d0ddf7b7";

  beforeEach(() => {
    download.mockClear();
    readRunDetail.mockReset();
    resolveScope.mockReset();
  });

  async function mountScopedFinding(returnedProject: string) {
    window.history.replaceState({}, "", `/architecture/reviews/${runId}?reviewTab=overview`);
    const summary = {
      run: { runId, scopeProjectId: project },
      analysisCoverage: { reasonCodes: ["unresolved_evidence_conflict"] },
    } as unknown as RunDetail;
    const detail = {
      ...summary,
      run: { runId, scopeProjectId: returnedProject },
      findingsSnapshot: { checklistCoverage: [{
        findingId: "scoped-conflict",
        findingType: "EvidenceContradiction",
        policyRuleId: "unresolved-evidence-contradiction",
        rationale: "Recorded evidence disagrees.",
        properties: { "evidenceContradiction.review.v1": JSON.stringify({
          schemaVersion: 1,
          observations: [
            { value: "true", source: "capture-a", evidenceReference: "receipt-a", provenance: "ObservedFact" },
            { value: "false", source: "capture-b", evidenceReference: "receipt-b", provenance: "ObservedFact" },
          ],
          nextStep: "Ask an authorized reviewer to compare both receipts.",
        }) },
      }] },
    };
    resolveScope.mockResolvedValue({ "x-project-id": project });
    readRunDetail.mockResolvedValue({ data: detail });
    const insightDensityView = await loadScopedContradictionChecklist(runId, summary);
    render(
      <RunDetailRunExplanationCollapsible
        runId={runId} buyerPolishedArtifactTable={false} quickDecisionFindings={[]}
        quickDecisionFromExplanationFallback={false} findingWireSnapshots={{}}
        findingCountDisplay={0} warningCountDisplay={0} explanationSummary={null}
        explanationFailure={null} baselineAnnualCostUsd={null} decisionExplainability={null}
        insightDensityView={insightDensityView}
      />,
    );
    expect(resolveScope).toHaveBeenCalledExactlyOnceWith(runId);
    expect(readRunDetail).toHaveBeenCalledExactlyOnceWith(runId, { scopeHeaders: { "x-project-id": project } });
    return insightDensityView;
  }

  it("carries both observations from the scoped finding into the workbench and download without selecting a winner", async () => {
    await mountScopedFinding(project);
    const findings = screen.getByTestId("run-detail-findings-section");
    fireEvent.click(within(findings).getByText("Finding coverage and curation"));
    const panel = within(findings).getByTestId("coverage-checklist-panel");
    const observations = within(panel).getByRole("list", { name: "Competing observations" });
    expect(observations).toHaveTextContent("Recorded as true · Source capture-a · Evidence reference receipt-a · ObservedFact");
    expect(observations).toHaveTextContent("Recorded as false · Source capture-b · Evidence reference receipt-b · ObservedFact");
    expect(panel).toHaveTextContent("Neither exposure nor absence of exposure is established.");
    expect(panel).toHaveTextContent("Ask an authorized reviewer to compare both receipts.");

    fireEvent.click(within(panel).getByRole("button", { name: "Download unresolved evidence report" }));
    expect(download).toHaveBeenCalledTimes(1);
    const call = download.mock.calls.at(0);
    expect(call).toBeDefined();
    const [blob, filename] = call!;
    expect(filename).toBe("unresolved-evidence-conflict.txt");
    const text = await new Promise<string>((resolve, reject) => {
      const reader = new FileReader();
      reader.onload = () => resolve(String(reader.result));
      reader.onerror = () => reject(reader.error);
      reader.readAsText(blob);
    });
    expect(text).toContain("Recorded as true | Source capture-a | Evidence reference receipt-a | Provenance ObservedFact");
    expect(text).toContain("Recorded as false | Source capture-b | Evidence reference receipt-b | Provenance ObservedFact");
    expect(text).toContain("Neither exposure nor absence of exposure is established.");
    expect(text).toContain("Ask an authorized reviewer to compare both receipts.");
    expect(text).toContain("A reviewer decision is human judgment, not deterministic proof.");
  });

  it("does not render or make evidence from a different project downloadable", async () => {
    const view = await mountScopedFinding(otherProject);

    // Verify the denied evidence never reaches the component, even when its disclosure is closed.
    expect(view.checklistCoverage).toEqual([]);
    const findings = screen.getByTestId("run-detail-findings-section");
    expect(within(findings).queryByRole("list", { name: "Competing observations" })).not.toBeInTheDocument();
    expect(within(findings).queryByRole("button", { name: "Download unresolved evidence report" })).not.toBeInTheDocument();
    expect(within(findings).queryByText("receipt-a")).not.toBeInTheDocument();
    expect(within(findings).queryByText("receipt-b")).not.toBeInTheDocument();
    expect(download).not.toHaveBeenCalled();
  });
});
