import { RecordedAzureStorageConflict } from "@/components/ui/recorded-azure-storage-conflict";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  coverageTokenLabel,
  EVIDENCE_CONFLICT_GUIDANCE,
  hasUnresolvedConflictRow,
  matchesSelectedCoverageArtifact,
  UNRESOLVED_EVIDENCE_CONFLICT,
  type ResourceAnalysisCoverageDetail,
} from "@/lib/analysis-coverage";

export function ResourceAnalysisCoverageDetails({
  coverage,
  showConflictGuidance = true,
  expectedEvidenceArtifactId,
}: {
  readonly coverage?: ResourceAnalysisCoverageDetail | null;
  readonly showConflictGuidance?: boolean;
  readonly expectedEvidenceArtifactId?: string | null;
}) {
  if (coverage?.schema !== 1 || !matchesSelectedCoverageArtifact(coverage, expectedEvidenceArtifactId)) {
    return <p className={OPERATOR_TYPOGRAPHY.helper}>Per-resource execution detail was not verified for this record.</p>;
  }

  return (
    <details className="space-y-2" data-testid="resource-analysis-coverage">
      <summary className="cursor-pointer">Resource analysis coverage: {coverageTokenLabel(coverage.state)}</summary>
      <p className={OPERATOR_TYPOGRAPHY.helper}>
        Counts apply only to the recorded inventory and analysis dimensions, not the entire environment.
      </p>
      {showConflictGuidance && hasUnresolvedConflictRow(coverage) ? (
        <div className="space-y-1">
          {EVIDENCE_CONFLICT_GUIDANCE.map((line) => <p key={line} className={OPERATOR_TYPOGRAPHY.helper}>{line}</p>)}
        </div>
      ) : null}
      {Object.keys(coverage.counts).length > 0 ? (
        <ul aria-label="Coverage outcomes" className={OPERATOR_TYPOGRAPHY.helper}>
          {Object.entries(coverage.counts).map(([state, count]) => (
            <li key={state}>{coverageTokenLabel(state)}: {count}</li>
          ))}
        </ul>
      ) : null}
      {coverage.rows.length > 0 ? (
        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm">
            <caption className="sr-only">Recorded resource and dimension outcomes</caption>
            <thead>
              <tr>
                <th scope="col">Resource</th>
                <th scope="col">Dimension</th>
                <th scope="col">Outcome</th>
                <th scope="col">Evidence limitation or result</th>
              </tr>
            </thead>
            <tbody>
              {coverage.rows.map((row, index) => (
                <tr key={`${row.resourceId}:${row.dimension ?? ""}:${index}`}>
                  <th scope="row">
                    <span className="block">{row.resourceName || "Name not recorded"}</span>
                    <span className="block font-normal">{row.resourceType || "Type not recorded"}</span>
                    {row.resourceId && row.resourceId !== row.resourceName ? (
                      <span className="block break-all font-normal">{row.resourceId}</span>
                    ) : null}
                  </th>
                  <td>{row.dimension ?? "No declared dimension"}</td>
                  <td>{coverageTokenLabel(row.state)}</td>
                  <td>
                    {coverageTokenLabel(row.reason)}
                    {row.reason !== UNRESOLVED_EVIDENCE_CONFLICT && typeof row.findingCount === "number"
                      ? ` · Findings: ${row.findingCount}` : ""}
                    <RecordedAzureStorageConflict row={row} artifactId={coverage.evidenceArtifactId} expectedArtifactId={expectedEvidenceArtifactId} />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      ) : null}
      {coverage.omittedRows > 0 ? (
        <p className={OPERATOR_TYPOGRAPHY.helper}>
          {coverage.omittedRows} additional resource and dimension rows are included only in the totals.
        </p>
      ) : null}
      <p className={OPERATOR_TYPOGRAPHY.helper}>Evidence artifact: {coverage.evidenceArtifactId}</p>
    </details>
  );
}
