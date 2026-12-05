import type { components } from "@/lib/api-types/schemas.generated";

type VisionDiagramIngestRequest = components["schemas"]["VisionDiagramIngestRequest"];
type VisionDiagramIngestResult = components["schemas"]["VisionDiagramIngestResult"];

export async function postArchitectureDiagramVisionIngest(
  runId: string,
  request: VisionDiagramIngestRequest,
): Promise<VisionDiagramIngestResult> {
  const trimmedRunId = runId.trim();
  const response = await fetch(
    `/api/proxy/v1/architecture/runs/${encodeURIComponent(trimmedRunId)}/diagrams/vision-ingest`,
    {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(request),
    },
  );

  if (!response.ok) {
    if (response.status === 404) {
      throw new Error(
        "Diagram vision is not enabled on this deployment. Ask a platform administrator to enable ArchLucid:DiagramVision:Enabled.",
      );
    }

    throw new Error(`Vision ingest failed (${response.status})`);
  }

  return (await response.json()) as VisionDiagramIngestResult;
}

export const VISION_DIAGRAM_HONESTY_LABEL = "AI interpretation (not observed Azure state)." as const;