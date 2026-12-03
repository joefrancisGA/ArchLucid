import type { components } from "@/lib/api-types.generated";

const guid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
const emptyGuid = "00000000-0000-0000-0000-000000000000";

function rowId(value: unknown): string | null {
  return typeof value === "string" && guid.test(value) && value !== emptyGuid ? value.toLowerCase() : null;
}

export function RecordedAzureStorageConflict({
  row, artifactId, expectedArtifactId,
}: {
  readonly row: components["schemas"]["ResourceAnalysisCoverageRow"];
  readonly artifactId: string;
  readonly expectedArtifactId?: string | null;
}) {
  const expected = rowId(expectedArtifactId);
  if (expected === null || rowId(artifactId) !== expected
    || row.reason !== "unresolved_evidence_conflict" || row.dimension !== "AllowBlobPublicAccess") return null;

  const evidence = "azureStorageConflict" in row ? row.azureStorageConflict : null;
  if (typeof evidence !== "object" || evidence === null) return null;
  const yes = rowId("truePropertyRowId" in evidence ? evidence.truePropertyRowId : null);
  const no = rowId("falsePropertyRowId" in evidence ? evidence.falsePropertyRowId : null);
  if (yes === null || no === null || yes === no) return null;

  return (
    <details className="space-y-1">
      <summary className="cursor-pointer">Recorded Azure Storage evidence rows</summary>
      <ul aria-label="Competing values from the selected snapshot">
        <li>Recorded as true · property row <code>{yes}</code></li>
        <li>Recorded as false · property row <code>{no}</code></li>
      </ul>
      <p>These rows come from the same inventory capture and do not establish effective configuration or exposure.</p>
      <p>Compare the rows in the selected capture and verify the scoped property read-only.</p>
    </details>
  );
}
