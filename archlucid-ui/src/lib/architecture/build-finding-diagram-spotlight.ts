import {
  ARCHITECTURE_FINDINGS_DUAL_PANE_NO_NODE_MATCH,
  ARCHITECTURE_FINDINGS_DUAL_PANE_STORED_NODE_ID_NOT_ON_DIAGRAM,
  extractEvidenceRefsFromFindingWire,
  type ArchitectureFindingsDiagramSelectionSync,
  type ArchitectureFindingsDualPaneFindingRef,
} from "@/lib/architecture/architecture-findings-dual-pane";
import {
  diagramEvidenceCitationLabel,
  tryParseDiagramEvidenceCitation,
} from "@/lib/findings/diagram-evidence-citation";

function appendFindingTitle(base: string, title: string): string {
  const trimmed = title.trim();

  if (trimmed.length === 0) {
    return base;
  }

  return `${base} ${trimmed}`;
}

function findDiagramCitationNarration(finding: ArchitectureFindingsDualPaneFindingRef): string | null {
  const refs = extractEvidenceRefsFromFindingWire(finding.wireJson);

  for (const ref of refs) {
    const citation = tryParseDiagramEvidenceCitation(ref);

    if (citation !== null) {
      return diagramEvidenceCitationLabel(citation);
    }
  }

  return null;
}

function withOptionalCitationAndTitle(
  base: string,
  finding: ArchitectureFindingsDualPaneFindingRef,
): string {
  const citation = findDiagramCitationNarration(finding);
  const withCitation = citation !== null ? `${base} ${citation}` : base;

  return appendFindingTitle(withCitation, finding.title);
}

export function buildFindingDiagramSpotlight(
  sync: ArchitectureFindingsDiagramSelectionSync,
  finding: ArchitectureFindingsDualPaneFindingRef,
): string {
  if (sync.storedDiagramNodeIdNotOnDiagram === true) {
    return ARCHITECTURE_FINDINGS_DUAL_PANE_STORED_NODE_ID_NOT_ON_DIAGRAM;
  }

  if (sync.matchKind === "none" || sync.matchedNodeLabel === null) {
    return ARCHITECTURE_FINDINGS_DUAL_PANE_NO_NODE_MATCH;
  }

  if (sync.matchKind === "node-id") {
    const base = `This finding cites ${sync.matchedNodeLabel} on the diagram.`;

    return withOptionalCitationAndTitle(base, finding);
  }

  const base = `Linked by name to ${sync.matchedNodeLabel} — not a package citation. Open findings for the full record.`;

  return withOptionalCitationAndTitle(base, finding);
}