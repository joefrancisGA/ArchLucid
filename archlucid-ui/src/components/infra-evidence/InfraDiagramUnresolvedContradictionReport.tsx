"use client";

import { useEffect, useState, type ReactElement } from "react";

import { EvidenceContradictionEngineeringCaseLink } from "@/components/findings/EvidenceContradictionEngineeringCaseLink";
import { EvidenceContradictionReviewMount } from "@/components/findings/EvidenceContradictionReviewMount";
import { getRunDetail } from "@/lib/api";
import {
  hasUnresolvedConflictRow,
  matchesSelectedCoverageArtifact,
  type ResourceAnalysisCoverageDetail,
} from "@/lib/analysis-coverage";
import {
  selectScopedEvidenceContradictionChecklistRows,
  type ScopedEvidenceContradictionChecklistRow,
} from "@/lib/findings/select-scoped-evidence-contradiction-reviews";
import { resolveFindingsSnapshotInsightDensityView } from "@/lib/findings/findings-snapshot-insight-density";
export type InfraDiagramUnresolvedContradictionReportProps = {
  readonly runId: string;
  readonly snapshotId: string;
  readonly coverage: ResourceAnalysisCoverageDetail | null | undefined;
};

/**
 * Hydrates the FND-115 report from the linked assessment when coverage records a conflict on this snapshot.
 * Missing or denied run detail leaves the coverage table guidance unchanged.
 */
export function InfraDiagramUnresolvedContradictionReport(
  props: InfraDiagramUnresolvedContradictionReportProps,
): ReactElement | null {
  const runId = props.runId.trim();
  const snapshotId = props.snapshotId.trim();
  const coverage = props.coverage;

  if (runId.length === 0 || snapshotId.length === 0 || coverage == null
    || !hasUnresolvedConflictRow(coverage)
    || !matchesSelectedCoverageArtifact(coverage, snapshotId)) {
    return null;
  }

  return <ScopedContradictionReport key={JSON.stringify([runId, snapshotId])} runId={runId} />;
}

function ScopedContradictionReport({ runId }: { readonly runId: string }): ReactElement | null {
  const [rows, setRows] = useState<readonly ScopedEvidenceContradictionChecklistRow[]>([]);

  useEffect(() => {
    let cancelled = false;

    void getRunDetail(runId)
      .then((envelope) => {
        if (cancelled) {
          return;
        }

        const projected = selectScopedEvidenceContradictionChecklistRows(
          resolveFindingsSnapshotInsightDensityView(envelope.data).checklistCoverage,
        );
        setRows(projected);
      })
      .catch(() => {
        if (!cancelled) {
          setRows([]);
        }
      });

    return (): void => {
      cancelled = true;
    };
  }, [runId]);

  if (rows.length === 0) {
    return null;
  }

  return (
    <div className="space-y-2" data-testid="infra-diagram-unresolved-contradiction-report">
      {rows.map((row, index) => (
        <div key={`${row.findingId}:${index}`}>
          <EvidenceContradictionReviewMount
            review={row.review}
            testId={`infra-diagram-evidence-contradiction-review-${index}`}
          />
          <EvidenceContradictionEngineeringCaseLink
            runId={runId}
            findingId={row.findingId}
          />
        </div>
      ))}
    </div>
  );
}