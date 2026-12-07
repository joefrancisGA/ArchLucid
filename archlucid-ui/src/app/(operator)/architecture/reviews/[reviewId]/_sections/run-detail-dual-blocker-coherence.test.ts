import { describe, expect, it } from "vitest";

import { runDetailDeliverablesEvidenceConflictExportBlockedReason } from "@/lib/runs/run-detail-deliverables-evidence-conflict-export-blocked-reason";

import { buildRunDetailPresentation } from "./run-detail-page-presentation";
import type { RunDetailPageModel } from "./run-detail-page-model";

function modelWithDualBlockers(): RunDetailPageModel {
  return {
    routeRunId: "run-dual",
    resolvedDetail: {
      run: {
        runId: "run-dual",
        createdUtc: "2026-08-01T12:00:00Z",
        description: "Dual blocker review",
        hasFindingsSnapshot: false,
      },
      results: [],
      findingCoverageSummary: {
        hasCommitBlockingFailures: true,
        failedEngineLabels: ["Security"],
        enginesSucceeded: 2,
      },
      analysisCoverage: {
        reasonCodes: ["unresolved_evidence_conflict"],
        evidenceArtifactId: "snap-1",
      },
      trustEvidenceCard: null,
    },
    buyerPolishedArtifactTable: false,
    usedStaticDemoRun: false,
    manifestId: "manifest-1",
    headline: "Dual blocker review",
    createdLabel: "Aug 1, 2026",
    goldenManifestJsonForExport: null,
    progressForPipelineUi: { runId: "run-dual", description: "Dual blocker review" },
    runCompleted: false,
    manifestSummary: null,
    manifestSummaryForUi: null,
    manifestSummaryFailure: null,
    manifestSummaryMalformed: null,
    artifacts: [],
    artifactsFailure: null,
    artifactsMalformed: null,
    explanationSummary: null,
    explanationFailure: null,
    runDetailNavSections: [],
    findingCountDisplay: 0,
    warningCountDisplay: 0,
    showPilotScorecardPackageCta: false,
    governanceGateLabel: null,
    governanceGateOperatorLabel: null,
    adrGeneratorInput: { runId: "run-dual" },
  } as unknown as RunDetailPageModel;
}

describe("run detail dual blocker coherence (FND-116 + commit blocking)", () => {
  it("keeps distinct operator copy for commit blocking versus deliverables evidence conflict", async () => {
    const pageModel = modelWithDualBlockers();
    const presentation = await buildRunDetailPresentation(pageModel, false);
    const deliverablesBlocked = runDetailDeliverablesEvidenceConflictExportBlockedReason(
      pageModel.resolvedDetail.analysisCoverage,
    );

    expect(presentation.commitBlockedReason).toMatch(/commit-blocking/i);
    expect(deliverablesBlocked).toMatch(/unresolved evidence conflict/i);
    expect(presentation.commitBlockedReason).not.toBe(deliverablesBlocked);
  });
});