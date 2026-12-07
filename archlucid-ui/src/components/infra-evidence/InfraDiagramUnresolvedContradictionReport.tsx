"use client";

import { useEffect, useState, type ReactElement } from "react";

import { EvidenceContradictionReviewMount } from "@/components/findings/EvidenceContradictionReviewMount";
import { getRunDetail } from "@/lib/api";
import {
  hasUnresolvedConflictRow,
  matchesSelectedCoverageArtifact,
  type ResourceAnalysisCoverageDetail,
} from "@/lib/analysis-coverage";
import { resolveFindingsSnapshotInsightDensityView } from "@/lib/findings/findings-snapshot-insight-density";
import {
  selectScopedEvidenceContradictionReviews,
  type ScopedEvidenceContradictionReviewItem,
} from "@/lib/findings/select-scoped-evidence-contradiction-reviews";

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

  return (
    <ScopedContradictionReport
      key={JSON.stringify([runId, snapshotId])}
      runId={runId}
      snapshotId={snapshotId}
    />
  );
}

function ScopedContradictionReport({
  runId,
  snapshotId,
}: {
  readonly runId: string;
  readonly snapshotId: string;
}): ReactElement | null {
  const [reviews, setReviews] = useState<readonly ScopedEvidenceContradictionReviewItem[]>([]);

  useEffect(() => {
    let cancelled = false;

    void getRunDetail(runId)
      .then((envelope) => {
        if (cancelled) {
          return;
        }

        const projected = selectScopedEvidenceContradictionReviews(
          resolveFindingsSnapshotInsightDensityView(envelope.data).checklistCoverage,
        );
        setReviews(projected);
      })
      .catch(() => {
        if (!cancelled) {
          setReviews([]);
        }
      });

    return (): void => {
      cancelled = true;
    };
  }, [runId]);

  if (reviews.length === 0) {
    return null;
  }

  return (
    <div className="space-y-2" data-testid="infra-diagram-unresolved-contradiction-report">
      {reviews.map((item, index) => (
        <EvidenceContradictionReviewMount
          key={`${item.findingId}:${item.review.observations[0]?.evidenceReference ?? index}`}
          review={item.review}
          runId={runId}
          snapshotId={snapshotId}
          findingId={item.findingId}
          testId={`infra-diagram-evidence-contradiction-review-${index}`}
        />
      ))}
    </div>
  );
}