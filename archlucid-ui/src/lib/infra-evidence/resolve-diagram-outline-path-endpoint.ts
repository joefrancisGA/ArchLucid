import { isSecureNowResourceDisplayNameMissing } from "@/lib/infra-evidence/format-azure-resource-display";
import { resolveInfraEvidenceDiagramOutlineResourceName } from "@/lib/infra-evidence/resolve-infra-evidence-diagram-outline-resource-name";
import type { InfraEvidenceMermaidOutline } from "@/lib/infra-evidence/parse-infra-evidence-mermaid-outline";

export type DiagramOutlinePathEndpointResolution =
  | { readonly kind: "resolved"; readonly nodeId: string }
  | { readonly kind: "ambiguous" }
  | { readonly kind: "missing" };

export function resolveDiagramOutlinePathEndpoint(
  token: string | null | undefined,
  outline: InfraEvidenceMermaidOutline,
): DiagramOutlinePathEndpointResolution {
  const trimmed = token?.trim() ?? "";

  if (trimmed.length === 0) {
    return { kind: "missing" };
  }

  const normalizedToken = normalizeDiagramPathEndpointToken(trimmed);
  const idMatches: string[] = [];

  for (const node of outline.nodes) {
    const nodeId = node.id.trim();
    const seedNodeId = node.seedNodeId?.trim() ?? "";
    const briefLabel = node.label.split(" · ", 1)[0]?.trim() ?? "";
    const resourceName = resolveInfraEvidenceDiagramOutlineResourceName(node);
    const tokens = [nodeId, seedNodeId, briefLabel, resourceName]
      .filter((value) => value.length > 0)
      .map((value) => normalizeDiagramPathEndpointToken(value));

    if (tokens.some((candidate) => candidate === normalizedToken)) {
      idMatches.push(nodeId);
      continue;
    }

    if (
      trimmed.includes("/subscriptions/")
      && briefLabel.includes("/subscriptions/")
      && briefLabel.toLowerCase() === trimmed.toLowerCase()
    ) {
      idMatches.push(nodeId);
    }
  }

  const uniqueIds = [...new Set(idMatches)];

  if (uniqueIds.length === 1) {
    return { kind: "resolved", nodeId: uniqueIds[0] ?? "" };
  }

  if (uniqueIds.length > 1) {
    return { kind: "ambiguous" };
  }

  const labelMatches = outline.nodes.filter((node) => {
    const briefLabel = node.label.split(" · ", 1)[0]?.trim() ?? "";
    const resourceName = resolveInfraEvidenceDiagramOutlineResourceName(node);

    if (isSecureNowResourceDisplayNameMissing(briefLabel)) {
      return false;
    }

    return (
      normalizeDiagramPathEndpointToken(briefLabel) === normalizedToken
      || normalizeDiagramPathEndpointToken(resourceName) === normalizedToken
    );
  });

  if (labelMatches.length === 1) {
    return { kind: "resolved", nodeId: labelMatches[0]!.id };
  }

  if (labelMatches.length > 1) {
    return { kind: "ambiguous" };
  }

  return { kind: "missing" };
}

function normalizeDiagramPathEndpointToken(value: string): string {
  return value.trim().toLowerCase().replace(/[^a-z0-9]+/g, "");
}