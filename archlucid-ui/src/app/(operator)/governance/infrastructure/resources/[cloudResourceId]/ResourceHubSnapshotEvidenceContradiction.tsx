"use client";

import { InfraDiagramUnresolvedContradictionReport } from "@/components/infra-evidence/InfraDiagramUnresolvedContradictionReport";
import { useSecurityEvidencePathReportQuery } from "@/hooks/use-security-evidence-path-report-query";
import { readVerifiedSnapshotResourceCoverageFromAttackPathReport } from "@/lib/analysis-coverage";

export type ResourceHubSnapshotEvidenceContradictionProps = {
  readonly snapshotId: string;
  readonly runId: string;
};

export function ResourceHubSnapshotEvidenceContradiction(
  props: ResourceHubSnapshotEvidenceContradictionProps,
): React.JSX.Element | null {
  const snapshotId = props.snapshotId.trim();
  const runId = props.runId.trim();

  if (snapshotId.length === 0 || runId.length === 0) {
    return null;
  }

  return <ScopedResourceHubSnapshotEvidenceContradiction snapshotId={snapshotId} runId={runId} />;
}

function ScopedResourceHubSnapshotEvidenceContradiction(props: {
  readonly snapshotId: string;
  readonly runId: string;
}): React.JSX.Element | null {
  const report = useSecurityEvidencePathReportQuery(props.snapshotId);

  if (report.isPending || report.isError) {
    return null;
  }

  const resourceCoverage = readVerifiedSnapshotResourceCoverageFromAttackPathReport(
    props.snapshotId,
    report.data,
  );

  if (resourceCoverage == null) {
    return null;
  }

  return (
    <InfraDiagramUnresolvedContradictionReport
      runId={props.runId}
      snapshotId={props.snapshotId}
      coverage={resourceCoverage}
    />
  );
}