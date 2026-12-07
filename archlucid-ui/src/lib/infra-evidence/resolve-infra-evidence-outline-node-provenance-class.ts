import { isSecureNowResourceDisplayNameMissing } from "@/lib/infra-evidence/format-azure-resource-display";
import type { InfraEvidenceMermaidOutlineNode } from "@/lib/infra-evidence/parse-infra-evidence-mermaid-outline";
import type { DiagramNodeProvenanceClass } from "@/lib/infra-evidence/build-diagram-node-explain";

function readOutlineNodeBriefLabel(node: InfraEvidenceMermaidOutlineNode): string {
  return node.label.split(" · ", 1)[0]?.trim() ?? "";
}

export function resolveInfraEvidenceOutlineNodeProvenanceClass(
  node: InfraEvidenceMermaidOutlineNode,
): DiagramNodeProvenanceClass {
  if (node.connectionState === "Unknown" || node.outlineOnlyOnCanvas === true) {
    return "not-verifiable";
  }

  const briefLabel = readOutlineNodeBriefLabel(node);

  if (isSecureNowResourceDisplayNameMissing(briefLabel)) {
    return "not-verifiable";
  }

  const lowered = node.label.toLowerCase();

  if (lowered.includes("inferred") || lowered.includes("probable")) {
    return "inferred";
  }

  return "evidence-backed";
}