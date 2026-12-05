/**
 * Probes whether diagram vision ingest is enabled on this deployment.
 * The vision-ingest route returns 404 when `ArchLucid:DiagramVision:Enabled` is false (FeatureGate).
 * A validation 400 means the route exists — we never send a valid ingest body from the probe.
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

  return response.status !== 404;
}