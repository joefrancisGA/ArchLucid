import { ResourceAnalysisCoverageDetails } from "@/components/ui/resource-analysis-coverage-details";
import { StatusTag } from "@/components/ui/status-tag";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  analysisCoverageDetails,
  EVIDENCE_CONFLICT_GUIDANCE,
  hasUnresolvedEvidenceConflict,
  matchesSelectedCoverageArtifact,
  presentAnalysisCoverage,
  type AnalysisCoverage,
} from "@/lib/analysis-coverage";

export function AnalysisCoverageNotice({ coverage, expectedEvidenceArtifactId }: {
  readonly coverage?: AnalysisCoverage | null;
  readonly expectedEvidenceArtifactId?: string | null;
}) {
  const selectedCoverage = coverage?.resourceCoverage
    && !matchesSelectedCoverageArtifact(coverage.resourceCoverage, expectedEvidenceArtifactId)
    ? null : coverage;
  const { kind, label, detail } = presentAnalysisCoverage(selectedCoverage);

  return (
    <div className="space-y-1" data-testid="analysis-coverage">
      <StatusTag kind={kind} label={label} />
      <p className={OPERATOR_TYPOGRAPHY.helper}>{detail}</p>
      {analysisCoverageDetails(selectedCoverage).map((line) => (
        <p key={line} className={OPERATOR_TYPOGRAPHY.helper}>{line}</p>
      ))}
      {hasUnresolvedEvidenceConflict(selectedCoverage)
        ? EVIDENCE_CONFLICT_GUIDANCE.map((line) => <p key={line} className={OPERATOR_TYPOGRAPHY.helper}>{line}</p>)
        : null}
      <ResourceAnalysisCoverageDetails coverage={selectedCoverage?.resourceCoverage} showConflictGuidance={false}
        expectedEvidenceArtifactId={expectedEvidenceArtifactId} />
    </div>
  );
}
