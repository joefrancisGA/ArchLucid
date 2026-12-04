import { formatArchitectureDiagramInferenceNote } from "@/lib/architecture/architecture-diagram-copy";
import {
  ARCHITECTURE_DIAGRAM_DATA_FLOW_NOT_MATCHED_PREFIX,
  formatReviewTitleNotCollectedSystemNote,
  formatTrustBoundaryDisplayLabel,
  formatTrustBoundaryWithoutMembershipNote,
  formatUnmatchedArchitectureDataFlowEntity,
  isArchitectureDiagramTrustBoundaryOmissionLabel,
} from "@/lib/architecture/architecture-diagram-copy";
import { architectureNameAddsDiagramNode } from "@/lib/architecture/architecture-diagram-named-node";
import {
  ARCHITECTURE_DIAGRAM_SECTION_ENTITIES_NOT_STORED,
  ARCHITECTURE_DIAGRAM_SECTION_ENTITIES_STORED_EMPTY,
} from "@/lib/architecture/architecture-diagram-copy";
import {
  resolveArchitectureDiagramNodeDisplayLabel,
  ARCHITECTURE_DIAGRAM_NODE_LABEL_NOT_STORED,
  ARCHITECTURE_DIAGRAM_NODE_LABEL_STORED_EMPTY,
} from "@/lib/architecture/architecture-diagram-provenance";
import type {
  ArchitectureContentProvenance,
  ArchitectureStructuredEntity,
  ArchitectureStructuredParseResult,
  ArchitectureStructuredSection,
  ArchitectureStructuredSectionKey,
} from "@/lib/architecture/architecture-structured-content-types";
import { ARCHITECTURE_STRUCTURED_SECTION_TITLES } from "@/lib/architecture/architecture-structured-content-types";
import type {
  ArchitectureDiagramEdge,
  ArchitectureDiagramModel,
  ArchitectureDiagramNode,
  ArchitectureDiagramNodeKind,
} from "@/lib/architecture/architecture-diagram-types";

const FLOW_SPLIT_PATTERN = /\s*(?:->|→|—>|–>)\s*/;

function lineLooksLikeStoredDataFlow(text: string): boolean {
  const trimmed = text.trim();

  if (trimmed.length === 0) {
    return false;
  }

  return FLOW_SPLIT_PATTERN.test(trimmed);
}

type ResolvedSectionEntities =
  | { readonly state: "present"; readonly entities: readonly ArchitectureStructuredEntity[] }
  | { readonly state: "stored-empty" }
  | { readonly state: "not-stored" };

export function resolveArchitectureDiagramSectionEntities(
  section: ArchitectureStructuredSection | undefined,
): ResolvedSectionEntities {
  if (section === undefined) {
    return { state: "not-stored" };
  }

  if (section.entities === undefined) {
    return { state: "not-stored" };
  }

  if (section.entities.length === 0) {
    return { state: "stored-empty" };
  }

  return { state: "present", entities: section.entities };
}

function formatEntitySectionHonestyLine(
  sectionKey: ArchitectureStructuredSectionKey,
  resolution: ResolvedSectionEntities,
): string | null {
  const title = ARCHITECTURE_STRUCTURED_SECTION_TITLES[sectionKey];

  if (resolution.state === "not-stored") {
    return `${title}: ${ARCHITECTURE_DIAGRAM_SECTION_ENTITIES_NOT_STORED}`;
  }

  if (resolution.state === "stored-empty") {
    return `${title}: ${ARCHITECTURE_DIAGRAM_SECTION_ENTITIES_STORED_EMPTY}`;
  }

  return null;
}


function buildArchitectureDiagramNodeEntityFingerprint(entity: ArchitectureStructuredEntity): string {
  const detail = entity.detail?.trim().toLowerCase() ?? "";
  const trimmedLabel = entity.label.trim();

  if (trimmedLabel.length === 0) {
    const displayLabel = resolveArchitectureDiagramNodeDisplayLabel(entity.label).trim().toLowerCase();

    return `${displayLabel}\u001f${detail}`;
  }

  const labelLower = trimmedLabel.toLowerCase();

  if (
    labelLower === ARCHITECTURE_DIAGRAM_NODE_LABEL_NOT_STORED.toLowerCase()
    || labelLower === ARCHITECTURE_DIAGRAM_NODE_LABEL_STORED_EMPTY.toLowerCase()
  ) {
    return `literal\u001f${labelLower}\u001f${detail}`;
  }

  return `${labelLower}\u001f${detail}`;
}

function architectureDiagramNodeOverrideKey(
  node: Pick<ArchitectureDiagramNode, "kind" | "provenance" | "entityFingerprint">,
): string {
  return `${node.kind}\u001f${node.provenance}\u001f${node.entityFingerprint}`;
}

function countNodeOverrideFingerprintKeys(nodes: readonly ArchitectureDiagramNode[]): ReadonlyMap<string, number> {
  const counts = new Map<string, number>();

  for (const node of nodes) {
    if (node.entityFingerprint.length === 0) {
      continue;
    }

    const key = architectureDiagramNodeOverrideKey(node);

    counts.set(key, (counts.get(key) ?? 0) + 1);
  }

  return counts;
}

function resolveArchitectureDiagramNodeOverride(
  node: ArchitectureDiagramNode,
  nodeOverrideById: ReadonlyMap<string, ArchitectureDiagramNode>,
  nodeOverrideByFingerprint: ReadonlyMap<string, ArchitectureDiagramNode>,
  liveFingerprintKeyCounts: ReadonlyMap<string, number>,
): ArchitectureDiagramNode {
  if (node.entityFingerprint.length > 0) {
    const fingerprintKey = architectureDiagramNodeOverrideKey(node);

    if ((liveFingerprintKeyCounts.get(fingerprintKey) ?? 0) === 1) {
      const byFingerprint = nodeOverrideByFingerprint.get(fingerprintKey);

      if (byFingerprint !== undefined) {
        return byFingerprint;
      }
    }
  }

  const override = nodeOverrideById.get(node.id);

  if (override !== undefined) {
    if (node.entityFingerprint.length > 0 && override.entityFingerprint.length === 0) {
      return node;
    }

    if (override.entityFingerprint.length === 0 || override.entityFingerprint === node.entityFingerprint) {
      return override;
    }
  }

  return node;
}
function sanitizeNodeId(label: string, kind: ArchitectureDiagramNodeKind, index: number): string {
  const base = label
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "_")
    .replace(/^_+|_+$/g, "")
    .slice(0, 40);

  return `${kind}_${base.length > 0 ? base : `node_${index}`}`;
}

function createNode(
  label: string,
  kind: ArchitectureDiagramNodeKind,
  provenance: ArchitectureContentProvenance,
  usedIds: Set<string>,
  index: number,
  entityFingerprint: string,
  inferenceNote?: string | null,
): ArchitectureDiagramNode {
  let candidate = sanitizeNodeId(label, kind, index);
  let suffix = 0;

  while (usedIds.has(candidate)) {
    suffix += 1;
    candidate = `${sanitizeNodeId(label, kind, index)}_${suffix}`;
  }

  usedIds.add(candidate);

  return {
    id: candidate,
    label: label.trim(),
    kind,
    provenance,
    removed: false,
    accepted: provenance === "asserted",
    entityFingerprint,
    inferenceNote: inferenceNote ?? null,
  };
}

function addEntityNodes(
  entities: readonly ArchitectureStructuredEntity[],
  kind: ArchitectureDiagramNodeKind,
  sectionKey: ArchitectureStructuredSectionKey,
  nodes: ArchitectureDiagramNode[],
  usedIds: Set<string>,
  skippedUnlabeled: { count: number },
): void {
  const sectionTitle = ARCHITECTURE_STRUCTURED_SECTION_TITLES[sectionKey];
  let index = nodes.length;

  for (const entity of entities) {
    let displayLabel: string;

    if (entity.label.length === 0) {
      displayLabel = ARCHITECTURE_DIAGRAM_NODE_LABEL_NOT_STORED;
      skippedUnlabeled.count += 1;
    } else if (entity.label.trim().length === 0) {
      displayLabel = ARCHITECTURE_DIAGRAM_NODE_LABEL_STORED_EMPTY;
      skippedUnlabeled.count += 1;
    } else {
      displayLabel = resolveArchitectureDiagramNodeDisplayLabel(entity.label);
    }

    const inferenceNote =
      entity.provenance === "inferred" ? formatArchitectureDiagramInferenceNote(sectionTitle) : null;

    nodes.push(
      createNode(
        displayLabel,
        kind,
        entity.provenance,
        usedIds,
        index,
        buildArchitectureDiagramNodeEntityFingerprint(entity),
        inferenceNote,
      ),
    );
    index += 1;
  }
}

function findNodeIdByLabel(
  nodes: readonly ArchitectureDiagramNode[],
  label: string,
  options?: { readonly preferKind?: ArchitectureDiagramNodeKind },
): string | null {
  const normalized = label.trim().toLowerCase();

  if (normalized.length === 0) {
    return null;
  }

  const matches = nodes.filter((node) => !node.removed && node.label.trim().toLowerCase() === normalized);

  if (matches.length === 0) {
    return null;
  }

  if (matches.length === 1) {
    return matches[0]!.id;
  }

  if (options?.preferKind !== undefined) {
    const preferred = matches.find((node) => node.kind === options.preferKind);

    if (preferred !== undefined) {
      return preferred.id;
    }
  }

  return null;
}

function mergeEndpointLabels(
  parts: readonly string[],
  nodes: readonly ArchitectureDiagramNode[],
): readonly string[] {
  const merged: string[] = [];

  for (let index = 0; index < parts.length; index += 1) {
    let current = parts[index]!;

    while (
      index + 1 < parts.length
      && findNodeIdByLabel(nodes, `${current} to ${parts[index + 1]!}`) !== null
    ) {
      current = `${current} to ${parts[index + 1]!}`;
      index += 1;
    }

    merged.push(current);
  }

  return merged;
}

type ParsedFlowEndpoint = {
  readonly sourceId: string;
  readonly targetId: string;
  readonly label: string;
};

function parseFlowEndpoints(
  text: string,
  nodes: readonly ArchitectureDiagramNode[],
): readonly ParsedFlowEndpoint[] {
  const parts = mergeEndpointLabels(
    text.split(FLOW_SPLIT_PATTERN).map((part) => part.trim()).filter((part) => part.length > 0),
    nodes,
  );

  if (parts.length < 2) {
    return [];
  }

  const nodeIds: Array<string | null> = [];
  let preferKind: ArchitectureDiagramNodeKind | undefined;

  for (const part of parts) {
    const nodeId = findNodeIdByLabel(nodes, part, preferKind === undefined ? undefined : { preferKind });
    nodeIds.push(nodeId);

    if (nodeId !== null) {
      preferKind = nodes.find((node) => node.id === nodeId)?.kind;
    }
  }

  const sourceId = nodeIds[0];
  const targetId = nodeIds[1];

  if (sourceId == null || targetId == null || sourceId === targetId) {
    return [];
  }

  let resolvedEndpointCount = 2;
  while (
    resolvedEndpointCount < nodeIds.length &&
    nodeIds[resolvedEndpointCount] != null &&
    nodeIds[resolvedEndpointCount] !== nodeIds[resolvedEndpointCount - 1]
  ) {
    resolvedEndpointCount += 1;
  }

  const edges: ParsedFlowEndpoint[] = [];
  for (let index = 0; index < resolvedEndpointCount - 1; index += 1) {
    edges.push({
      sourceId: nodeIds[index]!,
      targetId: nodeIds[index + 1]!,
      label: index === resolvedEndpointCount - 2 ? parts.slice(resolvedEndpointCount).join(" ").trim() : "",
    });
  }

  return edges;
}

const PIPE_DETAIL_COLUMN_SEPARATOR = " · ";

type FlowEntityDetailKind = "missing" | "stored-empty" | "content";

function resolveEntityFlowParseText(entity: ArchitectureStructuredEntity): {
  readonly flowText: string;
  readonly trailingEdgeLabel: string;
  readonly detailKind: FlowEntityDetailKind;
} {
  if (entity.detail === null || entity.detail === undefined) {
    return { flowText: entity.label, trailingEdgeLabel: "", detailKind: "missing" };
  }

  if (entity.detail.length === 0) {
    return { flowText: entity.label, trailingEdgeLabel: "", detailKind: "stored-empty" };
  }

  const separatorIndex = entity.detail.indexOf(PIPE_DETAIL_COLUMN_SEPARATOR);

  if (separatorIndex >= 0) {
    const target = entity.detail.slice(0, separatorIndex).trim();
    const trailingEdgeLabel = entity.detail.slice(separatorIndex + PIPE_DETAIL_COLUMN_SEPARATOR.length).trim();

    if (target.length > 0) {
      return {
        flowText: `${entity.label} -> ${target}`,
        trailingEdgeLabel,
        detailKind: "content",
      };
    }
  }

  return {
    flowText: `${entity.label} -> ${entity.detail}`,
    trailingEdgeLabel: "",
    detailKind: "content",
  };
}

const RELATIONSHIP_NOT_STORED_LABEL = "Relationship was not stored";
const RELATIONSHIP_STORED_EMPTY_LABEL = "Relationship was stored empty.";
const RELATIONSHIP_ON_LAST_HOP_LABEL = "Relationship text was stored on the last hop of this chain.";

function resolveFlowEdgeLabel(
  endpoints: ParsedFlowEndpoint,
  parsedEndpoints: readonly ParsedFlowEndpoint[],
  trailingEdgeLabel: string,
  detailKind: FlowEntityDetailKind,
): string {
  if (detailKind === "stored-empty") {
    return RELATIONSHIP_STORED_EMPTY_LABEL;
  }

  if (endpoints.label.length > 0) {
    return endpoints.label;
  }

  const lastEndpoint = parsedEndpoints[parsedEndpoints.length - 1];
  const lastHopHasStoredText =
    (lastEndpoint?.label.trim().length ?? 0) > 0 || trailingEdgeLabel.length > 0;

  if (parsedEndpoints.length > 1 && lastHopHasStoredText) {
    return RELATIONSHIP_ON_LAST_HOP_LABEL;
  }

  if (trailingEdgeLabel.length > 0) {
    return trailingEdgeLabel;
  }

  return RELATIONSHIP_NOT_STORED_LABEL;
}

function flowEdgeDedupeKey(edge: Pick<ArchitectureDiagramEdge, "sourceId" | "targetId" | "label" | "provenance">): string {
  return `${edge.sourceId}\u001f${edge.targetId}\u001f${edge.label}\u001f${edge.provenance}`;
}

function pushFlowEdge(
  edges: ArchitectureDiagramEdge[],
  seenFlowEdgeKeys: Set<string>,
  edgeIndexRef: { current: number },
  edge: Omit<ArchitectureDiagramEdge, "id" | "removed">,
): void {
  const candidate: ArchitectureDiagramEdge = {
    ...edge,
    id: `edge_${edgeIndexRef.current}`,
    removed: false,
  };
  const key = flowEdgeDedupeKey(candidate);

  if (seenFlowEdgeKeys.has(key)) {
    return;
  }

  seenFlowEdgeKeys.add(key);
  edges.push(candidate);
  edgeIndexRef.current += 1;
}

function ambiguousEndpointLabelInFlow(
  flowText: string,
  nodes: readonly ArchitectureDiagramNode[],
): string | null {
  const segments = flowText
    .split(FLOW_SPLIT_PATTERN)
    .map((segment) => segment.trim())
    .filter((segment) => segment.length > 0);

  for (const segment of segments) {
    const matches = nodes.filter(
      (node) => !node.removed && node.label.trim().toLowerCase() === segment.toLowerCase(),
    );

    if (matches.length > 1) {
      return segment;
    }
  }

  return null;
}

function addFlowEdges(
  parseResult: ArchitectureStructuredParseResult,
  nodes: readonly ArchitectureDiagramNode[],
  edges: ArchitectureDiagramEdge[],
  unmatchedDataFlows: string[],
  diagramHonestyNotes: string[],
): void {
  const flowSection = parseResult.sections.find((section) => section.key === "data-flows");

  if (flowSection === undefined) {
    return;
  }

  const seenFlowEdgeKeys = new Set(edges.map((edge) => flowEdgeDedupeKey(edge)));
  const edgeIndexRef = { current: edges.length };

  const recordUnmatchedFlow = (raw: string): void => {
    const normalized = raw.trim();

    if (normalized.length > 0) {
      unmatchedDataFlows.push(normalized);
    }
  };

  const recordUnmatchedFlowEntity = (entity: ArchitectureStructuredEntity): void => {
    const { flowText } = resolveEntityFlowParseText(entity);
    const ambiguousLabel = ambiguousEndpointLabelInFlow(flowText, nodes);

    if (ambiguousLabel !== null) {
      unmatchedDataFlows.push(
        `${ARCHITECTURE_DIAGRAM_DATA_FLOW_NOT_MATCHED_PREFIX} Duplicate component name "${ambiguousLabel}" — ${flowText}`,
      );

      return;
    }

    unmatchedDataFlows.push(formatUnmatchedArchitectureDataFlowEntity(entity));
  };

  const flowEntities = resolveArchitectureDiagramSectionEntities(flowSection);

  if (flowEntities.state === "present") {
    for (const entity of flowEntities.entities) {
    const { flowText, trailingEdgeLabel, detailKind } = resolveEntityFlowParseText(entity);
    const parsedEndpoints = parseFlowEndpoints(flowText, nodes);

    if (parsedEndpoints.length === 0) {
      recordUnmatchedFlowEntity(entity);
      continue;
    }

    for (const endpoints of parsedEndpoints) {
      const edgeLabel = resolveFlowEdgeLabel(endpoints, parsedEndpoints, trailingEdgeLabel, detailKind);

      pushFlowEdge(edges, seenFlowEdgeKeys, edgeIndexRef, {
        sourceId: endpoints.sourceId,
        targetId: endpoints.targetId,
        label: edgeLabel,
        provenance: entity.provenance,
      });
    }
    }
  }

  if (flowSection.narrativeMarkdown !== null) {
    const lines = flowSection.narrativeMarkdown.split(/\r?\n/);

    for (const line of lines) {
      const parsedLineEndpoints = parseFlowEndpoints(line, nodes);

      if (parsedLineEndpoints.length === 0) {
        if (lineLooksLikeStoredDataFlow(line)) {
          recordUnmatchedFlow(line);
        } else if (line.trim().length > 0) {
          diagramHonestyNotes.push(
            `Data flow narrative line was not matched to diagram components: ${line.trim()}`,
          );
        }

        continue;
      }

      for (const endpoints of parsedLineEndpoints) {
        pushFlowEdge(edges, seenFlowEdgeKeys, edgeIndexRef, {
          sourceId: endpoints.sourceId,
          targetId: endpoints.targetId,
          label: resolveFlowEdgeLabel(endpoints, parsedLineEndpoints, "", "content"),
          provenance: flowSection.provenance,
        });
      }
    }
  }
}

export function buildArchitectureDiagramModel(
  parseResult: ArchitectureStructuredParseResult,
  architectureName: string,
): ArchitectureDiagramModel {
  const byKey = new Map(parseResult.sections.map((section) => [section.key, section]));
  const nodes: ArchitectureDiagramNode[] = [];
  const edges: ArchitectureDiagramEdge[] = [];
  const unmatchedDataFlows: string[] = [];
  const diagramHonestyNotes: string[] = [];
  const usedIds = new Set<string>();
  const skippedUnlabeled = { count: 0 };
  const entitySectionHonestyLines: string[] = [];

  const diagramEntitySectionKeys: ArchitectureStructuredSectionKey[] = [
    "users-and-stakeholders",
    "systems-and-services",
    "external-integrations",
    "data-flows",
    "trust-boundaries",
  ];

  for (const sectionKey of diagramEntitySectionKeys) {
    const resolution = resolveArchitectureDiagramSectionEntities(byKey.get(sectionKey));
    const honestyLine = formatEntitySectionHonestyLine(sectionKey, resolution);

    if (honestyLine !== null) {
      entitySectionHonestyLines.push(honestyLine);
    }
  }

  const users = resolveArchitectureDiagramSectionEntities(byKey.get("users-and-stakeholders"));
  const systems = resolveArchitectureDiagramSectionEntities(byKey.get("systems-and-services"));
  const external = resolveArchitectureDiagramSectionEntities(byKey.get("external-integrations"));

  if (users.state === "present") {
    addEntityNodes(users.entities, "user", "users-and-stakeholders", nodes, usedIds, skippedUnlabeled);
  }

  if (systems.state === "present") {
    addEntityNodes(systems.entities, "system", "systems-and-services", nodes, usedIds, skippedUnlabeled);
  }

  if (external.state === "present") {
    addEntityNodes(external.entities, "external", "external-integrations", nodes, usedIds, skippedUnlabeled);
  }

  for (const note of parseResult.assertionDiagramHonestyNotes ?? []) {
    diagramHonestyNotes.push(note);
  }

  if (architectureNameAddsDiagramNode(architectureName, nodes.map((node) => node.label))) {
    diagramHonestyNotes.push(formatReviewTitleNotCollectedSystemNote(architectureName.trim()));
  }

  addFlowEdges(parseResult, nodes, edges, unmatchedDataFlows, diagramHonestyNotes);

  const trustBoundaries = resolveArchitectureDiagramSectionEntities(byKey.get("trust-boundaries"));
  const trustBoundaryLabels =
    trustBoundaries.state === "present"
      ? trustBoundaries.entities.map((entity) => formatTrustBoundaryDisplayLabel(entity.label))
      : [];

  if (trustBoundaryLabels.length > 0) {
    const membershipBoundaryNames = trustBoundaryLabels.filter(
      (label) => !isArchitectureDiagramTrustBoundaryOmissionLabel(label),
    );

    if (membershipBoundaryNames.length > 0) {
      diagramHonestyNotes.push(formatTrustBoundaryWithoutMembershipNote(membershipBoundaryNames));
    }
  }

  return {
    nodes,
    edges,
    trustBoundaryLabels,
    skippedUnlabeledEntityCount: skippedUnlabeled.count,
    unmatchedDataFlows,
    entitySectionHonestyLines,
    diagramHonestyNotes,
  };
}

function architectureDiagramEdgeOverrideMatches(
  modelEdge: ArchitectureDiagramEdge,
  override: ArchitectureDiagramEdge,
): boolean {
  return override.sourceId === modelEdge.sourceId
    && override.targetId === modelEdge.targetId
    && override.label === modelEdge.label
    && override.provenance === modelEdge.provenance;
}

function resolveArchitectureDiagramEdgeOverride(
  edge: ArchitectureDiagramEdge,
  edgeOverrideById: ReadonlyMap<string, ArchitectureDiagramEdge>,
  edgeOverrideByEndpoints: ReadonlyMap<string, ArchitectureDiagramEdge>,
): ArchitectureDiagramEdge {
  const byId = edgeOverrideById.get(edge.id);

  if (byId !== undefined && architectureDiagramEdgeOverrideMatches(edge, byId)) {
    return byId;
  }

  const byEndpoints = edgeOverrideByEndpoints.get(flowEdgeDedupeKey(edge));

  if (byEndpoints !== undefined) {
    return byEndpoints;
  }

  return edge;
}
export function applyArchitectureDiagramOverrides(
  model: ArchitectureDiagramModel,
  nodeOverrides: readonly ArchitectureDiagramNode[],
  edgeOverrides: readonly ArchitectureDiagramEdge[],
): ArchitectureDiagramModel {
  const nodeOverrideById = new Map(nodeOverrides.map((node) => [node.id, node]));
  const nodeOverrideByFingerprint = new Map(
    nodeOverrides
      .filter((override) => override.entityFingerprint.length > 0)
      .map((override) => [architectureDiagramNodeOverrideKey(override), override]),
  );
  const edgeOverrideById = new Map(edgeOverrides.map((edge) => [edge.id, edge]));
  const edgeOverrideByEndpoints = new Map(
    edgeOverrides.map((edge) => [flowEdgeDedupeKey(edge), edge]),
  );

  const liveFingerprintKeyCounts = countNodeOverrideFingerprintKeys(model.nodes);

  return {
    nodes: model.nodes.map((node) => resolveArchitectureDiagramNodeOverride(node, nodeOverrideById, nodeOverrideByFingerprint, liveFingerprintKeyCounts)),
    edges: model.edges
      .map((edge) => resolveArchitectureDiagramEdgeOverride(edge, edgeOverrideById, edgeOverrideByEndpoints))
      .filter((edge) => !edge.removed),
    trustBoundaryLabels: model.trustBoundaryLabels,
    skippedUnlabeledEntityCount: model.skippedUnlabeledEntityCount,
    unmatchedDataFlows: model.unmatchedDataFlows,
    entitySectionHonestyLines: model.entitySectionHonestyLines,
    diagramHonestyNotes: model.diagramHonestyNotes,
  };
}
