"use client";

import { useState } from "react";

import { AnalysisCoverageNotice } from "@/components/ui/analysis-coverage-notice";
import { Button } from "@/components/ui/button";
import { useSecurityEvidencePathReportQuery } from "@/hooks/use-security-evidence-path-report-query";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

export function DriftSnapshotEvidenceCoverage({ snapshotId }: { readonly snapshotId: string }) {
  const [requestedSnapshot, setRequestedSnapshot] = useState<string | null>(null);

  return (
    <section aria-label="Recorded evidence coverage" className="space-y-2">
      {requestedSnapshot === snapshotId ? (
        <ScopedSnapshotEvidenceCoverage snapshotId={snapshotId} />
      ) : (
        <Button type="button" variant="outline" size="sm" onClick={() => setRequestedSnapshot(snapshotId)}>
          Review recorded evidence coverage
        </Button>
      )}
    </section>
  );
}

function ScopedSnapshotEvidenceCoverage({ snapshotId }: { readonly snapshotId: string }) {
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

  return <AnalysisCoverageNotice coverage={coverage} expectedEvidenceArtifactId={snapshotId} />;
}
