import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";
import type { InfraEvidenceMermaidOutline } from "@/lib/infra-evidence/parse-infra-evidence-mermaid-outline";

export function diagramOutlineIncludesFocusResource(
  outline: InfraEvidenceMermaidOutline | null | undefined,
  resourceId: string | null | undefined,
): boolean {
  const trimmed = resourceId?.trim() ?? "";

  if (trimmed.length === 0 || outline == null) {
    return false;
  }

  const normalizedResource = normalizeDiagramFocusToken(trimmed);

  if (normalizedResource.length === 0) {
    return false;
  }

  const resourceLooksLikeQualifiedPath = trimmed.includes("/");

  return outline.nodes.some((node) => {
    const nodeTokens = [node.id, node.seedNodeId ?? ""].map((token) => normalizeDiagramFocusToken(token));

    return nodeTokens.some((token) =>
      diagramFocusTokensMatch(resourceLooksLikeQualifiedPath, normalizedResource, token));
  });
}

export function resolveDiagramCameraFocusNodeIds(
  seedId: string | null | undefined,
  outline: InfraEvidenceMermaidOutline | null | undefined,
): readonly string[] {
  const seed = seedId?.trim() ?? "";

  if (seed.length === 0 || outline == null) {
    return [];
  }

  const normalizedSeed = normalizeDiagramFocusToken(seed);
  const nodeIds = new Set<string>([seed]);

  for (const edge of outline.edges) {
    if (normalizeDiagramFocusToken(edge.from) === normalizedSeed) {
      nodeIds.add(edge.to);
    }

    if (normalizeDiagramFocusToken(edge.to) === normalizedSeed) {
      nodeIds.add(edge.from);
    }
  }

  return [...nodeIds];
}

/** Review-diagram camera focus from structured model edges (DAU-04). */
export function resolveDiagramCameraFocusNodeIdsFromArchitectureModel(
  seedId: string | null | undefined,
  model: ArchitectureDiagramModel | null | undefined,
): readonly string[] {
  const seed = seedId?.trim() ?? "";

  if (seed.length === 0 || model == null) {
    return [];
  }

  const nodeIds = new Set<string>([seed]);

  for (const edge of model.edges) {
    if (edge.removed) {
      continue;
    }

    if (edge.sourceId === seed) {
      nodeIds.add(edge.targetId);
    }

    if (edge.targetId === seed) {
      nodeIds.add(edge.sourceId);
    }
  }

  return [...nodeIds];
}

export function inventoryDiagramNodeElementMatchesFocusId(
  element: Element,
  focusNodeIds: readonly string[],
): boolean {
  if (focusNodeIds.length === 0) {
    return false;
  }

  const id = element.getAttribute("id") ?? "";
  const title = element.querySelector("title")?.textContent?.trim() ?? "";
  const nodeTokens = [id, title].map((token) => normalizeDiagramFocusToken(token));

  for (const focusId of focusNodeIds) {
    const trimmed = focusId.trim();

    if (trimmed.length === 0) {
      continue;
    }

    const normalizedFocus = normalizeDiagramFocusToken(trimmed);

    if (normalizedFocus.length === 0) {
      continue;
    }

    const resourceLooksLikeQualifiedPath = trimmed.includes("/");

    if (
      nodeTokens.some((token) =>
        diagramFocusTokensMatch(resourceLooksLikeQualifiedPath, normalizedFocus, token))
    ) {
      return true;
    }
  }

  return false;
}

function normalizeDiagramFocusToken(value: string): string {
  return value.trim().toLowerCase().replace(/[^a-z0-9]+/g, "");
}

function diagramFocusTokensMatch(
  resourceLooksLikeQualifiedPath: boolean,
  normalizedResource: string,
  normalizedNodeToken: string,
): boolean {
  if (normalizedNodeToken.length === 0 || normalizedResource.length === 0) {
    return false;
  }

  if (normalizedNodeToken === normalizedResource) {
    return true;
  }

  // Bare slugs (no "/") must match exactly so "api" does not hit "apigateway".
  if (!resourceLooksLikeQualifiedPath) {
    return false;
  }

  // Full ARM-style resource ids may match a shorter diagram node slug as a suffix.
  return normalizedResource.endsWith(normalizedNodeToken) && normalizedNodeToken.length >= 6;
}
