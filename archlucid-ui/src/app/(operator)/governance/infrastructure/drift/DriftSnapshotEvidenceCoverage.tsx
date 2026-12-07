"use client";

import { useState } from "react";

import { InfraDiagramUnresolvedContradictionReport } from "@/components/infra-evidence/InfraDiagramUnresolvedContradictionReport";
import { AnalysisCoverageNotice } from "@/components/ui/analysis-coverage-notice";
import { Button } from "@/components/ui/button";
import { useSecurityEvidencePathReportQuery } from "@/hooks/use-security-evidence-path-report-query";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

export function DriftSnapshotEvidenceCoverage(props: {
  readonly snapshotId: string;
  readonly linkedRunId?: string;
}) {
  const snapshotId = props.snapshotId;
  const [requestedSnapshot, setRequestedSnapshot] = useState<string | null>(null);

  return (
    <section aria-label="Recorded evidence coverage" className="space-y-2">
      {requestedSnapshot === snapshotId ? (
        <ScopedSnapshotEvidenceCoverage snapshotId={snapshotId} linkedRunId={props.linkedRunId} />
      ) : (
        <Button type="button" variant="outline" size="sm" onClick={() => setRequestedSnapshot(snapshotId)}>
          Review recorded evidence coverage
        </Button>
      )}
    </section>
  );
}

function ScopedSnapshotEvidenceCoverage(props: { readonly snapshotId: string; readonly linkedRunId?: string }) {
  const snapshotId = props.snapshotId;
  const report = useSecurityEvidencePathReportQuery(snapshotId);

  if (report.isPending) {
    return <p role="status" className={OPERATOR_TYPOGRAPHY.helper}>Loading recorded evidence coverage…</p>;
  }

  const expectedId = snapshotId.trim().toLowerCase();
  const coverage = report.data?.analysisCoverage;
  const artifactId = coverage?.resourceCoverage?.evidenceArtifactId;

  if (report.isError || report.data?.snapshotId.trim().toLowerCase() !== expectedId
    || !coverage || (coverage.resourceCoverage && (typeof artifactId !== "string"
      || artifactId.trim().toLowerCase() !== expectedId))) {
    return <p role="status" className={OPERATOR_TYPOGRAPHY.helper}>
      Recorded evidence coverage could not be verified for this selection.
    </p>;
  }

  const linkedRunId = props.linkedRunId?.trim() ?? "";

  return (
    <div className="space-y-3">
      <AnalysisCoverageNotice coverage={coverage} expectedEvidenceArtifactId={snapshotId} />
      {linkedRunId.length > 0 ? (
        <InfraDiagramUnresolvedContradictionReport
          runId={linkedRunId}
          snapshotId={snapshotId}
          coverage={coverage.resourceCoverage}
        />
      ) : null}
    </div>
  );
}
