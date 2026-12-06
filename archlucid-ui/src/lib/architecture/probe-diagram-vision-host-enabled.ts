/**
 * Probes whether diagram vision ingest is enabled on this deployment.
 * The vision-ingest route returns 404 when `ArchLucid:DiagramVision:Enabled` is false (FeatureGate).
 * Only the validation 400 confirms availability. The probe never sends a valid ingest body.
 */
export async function probeDiagramVisionHostEnabled(runId: string): Promise<boolean> {
  const trimmedRunId = runId.trim();

  if (trimmedRunId.length === 0) {
    return false;
  }

  const response = await fetch(
    `/api/proxy/v1/architecture/runs/${encodeURIComponent(trimmedRunId)}/diagrams/vision-ingest`,
    {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: "{}",
    },
  );

  return response.status === 400;
}
