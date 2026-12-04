export const ARCHITECTURE_DIAGRAM_SECTION_HEADING = "Architecture diagram" as const;

export const ARCHITECTURE_DIAGRAM_DRAFT_LABEL =
  "Generated from the information provided. Review inferred components and lines." as const;

export const ARCHITECTURE_DIAGRAM_LEGEND_PROVENANCE_NOTE =
  "Counts list components and lines recorded in your brief versus inferred on this diagram." as const;

export const ARCHITECTURE_DIAGRAM_NOT_AUTHORITATIVE =
  "Draft diagram — confirm or edit before treating this as authoritative." as const;

export const ARCHITECTURE_DIAGRAM_EMPTY_MERMAID_NOTE_PREFIX =
  "Diagram note, not a component:" as const;

export const ARCHITECTURE_DIAGRAM_INSUFFICIENT_HEADING = "A diagram could not be generated yet." as const;

export const ARCHITECTURE_DIAGRAM_INSUFFICIENT_ORIENTATION =
  "Clarify the missing architecture detail for this review in guided intake, then return here to regenerate the diagram." as const;

export const ARCHITECTURE_DIAGRAM_CLARIFY_ARCHITECTURE_ACTION = "Clarify architecture" as const;

export const ARCHITECTURE_DIAGRAM_ADD_DETAILS_ACTION = "Add missing architecture details" as const;

export const ARCHITECTURE_DIAGRAM_GENERATE_ACTION = "Generate architecture diagram" as const;

export const ARCHITECTURE_DIAGRAM_REGENERATE_ACTION = "Regenerate" as const;

export const ARCHITECTURE_DIAGRAM_EDIT_ACTION = "Edit diagram" as const;

export const ARCHITECTURE_DIAGRAM_EDIT_MERMAID_ACTION = "Edit Mermaid source" as const;

export const ARCHITECTURE_DIAGRAM_DRAFT_STATUS_LABEL = "Draft" as const;

export const ARCHITECTURE_DIAGRAM_PREVIEW_CLIPPED_LABEL = "Preview clipped — open Diagram tab for full view." as const;

export const ARCHITECTURE_DIAGRAM_VIEW_MERMAID_ACTION = "View Mermaid source" as const;

export const ARCHITECTURE_DIAGRAM_MERMAID_SOURCE_DISCLOSURE =
  "Technical diagram source for review or export — not the finalized architecture record." as const;

export const ARCHITECTURE_DIAGRAM_SAVED_MERMAID_VS_GENERATED_MODEL_NOTICE =
  "Saved Mermaid source is shown below. The rendered diagram follows the generated model when they differ." as const;

export const ARCHITECTURE_DIAGRAM_COPY_MERMAID_ACTION = "Copy Mermaid source" as const;

export const ARCHITECTURE_DIAGRAM_DOWNLOAD_ACTION = "Download diagram" as const;

export const ARCHITECTURE_DIAGRAM_FULLSCREEN_ACTION = "Fullscreen" as const;

export const ARCHITECTURE_DIAGRAM_RETRY_ACTION = "Retry" as const;

export const ARCHITECTURE_DIAGRAM_LOADING_LABEL = "Generating architecture diagram…" as const;

export const ARCHITECTURE_DIAGRAM_RENDER_FAILURE =
  "The architecture diagram could not be rendered. Edit the diagram or regenerate from your brief." as const;

export const ARCHITECTURE_DIAGRAM_PAINT_FAILURE =
  "This painted view is too large for the browser viewport. Switch diagram mode or export Mermaid — the diagram source was stored and did not fail to render." as const;

export const ARCHITECTURE_DIAGRAM_ACCEPT_INFERRED_ACTION = "Accept inference" as const;

export const ARCHITECTURE_DIAGRAM_REMOVE_INFERRED_ACTION = "Remove inference" as const;

export const ARCHITECTURE_DIAGRAM_VERSION_HISTORY_LABEL = "Diagram versions saved on this device" as const;

export const ARCHITECTURE_DIAGRAM_VERSION_HISTORY_DISCLAIMER =
  "Local to this browser — not part of the audit trail." as const;

export const ARCHITECTURE_DIAGRAM_ACTIVE_VERSION_LABEL = "Active" as const;

export const ARCHITECTURE_DIAGRAM_STORAGE_WRITE_FAILURE =
  "Could not save diagram version to this browser. Your edit is shown but may be lost on refresh." as const;

export const ARCHITECTURE_DIAGRAM_LEGEND_HEADING = "Diagram legend" as const;

export const ARCHITECTURE_DIAGRAM_LEGEND_ASSERTED =
  "Solid — asserted in your brief" as const;

export const ARCHITECTURE_DIAGRAM_LEGEND_ACCEPTED_INFERENCE =
  "Dashed — accepted inference on this diagram (operator confirmed; not observed infrastructure evidence)" as const;

export const ARCHITECTURE_DIAGRAM_LEGEND_INFERRED =
  "Dashed — taken from submitted text, not operator-asserted; confirm or remove" as const;

export const ARCHITECTURE_DIAGRAM_LEGEND_INFERRED_LINE =
  "Dashed connector — inferred relationship line, not operator-asserted; confirm or remove on the diagram" as const;

export const ARCHITECTURE_DIAGRAM_NOT_OPERATOR_ASSERTED_SUFFIX =
  " (submitted text, not operator-asserted)" as const;

export const ARCHITECTURE_DIAGRAM_ACCEPTED_INFERENCE_SUFFIX =
  " (accepted inference on this diagram)" as const;

export const ARCHITECTURE_DIAGRAM_PROVENANCE_SUMMARY_ASSERTED = "Asserted" as const;

export const ARCHITECTURE_DIAGRAM_PROVENANCE_SUMMARY_INFERRED = "Inferred" as const;

export const ARCHITECTURE_DIAGRAM_PROVENANCE_SUMMARY_ACCEPTED_INFERENCE = "Accepted inference" as const;

export const ARCHITECTURE_DIAGRAM_RESTORE_INFERRED_ACTION = "Restore inference" as const;

export const ARCHITECTURE_DIAGRAM_CANCEL_EDIT_ACTION = "Cancel" as const;

export const ARCHITECTURE_DIAGRAM_INVALID_MERMAID_ERROR =
  "Mermaid source must start with flowchart or graph." as const;

export const ARCHITECTURE_DIAGRAM_SAVE_ACTION = "Save diagram" as const;

export const ARCHITECTURE_DIAGRAM_REMOVED_INFERRED_HEADING = "Removed inferred components" as const;

export const ARCHITECTURE_DIAGRAM_INFERRED_REVIEW_HEADING = "Review inferred components" as const;

export const ARCHITECTURE_DIAGRAM_INFERRED_REVIEW_HELPER =
  "Inferred components are suggestions from your brief. Accepting one stores your confirmation; it is not observed infrastructure evidence." as const;

export function formatArchitectureDiagramUnconfirmedInferredHeaderLine(unconfirmedInferredCount: number): string | null {
  if (unconfirmedInferredCount <= 0) {
    return null;
  }

  const noun = unconfirmedInferredCount === 1 ? "inferred component or line" : "inferred components and lines";

  return `${unconfirmedInferredCount} ${noun} still need review before this diagram is treated as confirmed.`;
}

export const ARCHITECTURE_DIAGRAM_INFERRED_LOCKED_FOR_HAND_EDIT =
  "Inferred review is paused while a hand-edited Mermaid version is active. Regenerate or restore a generated version to accept or remove inferred components." as const;

export const ARCHITECTURE_DIAGRAM_NL_PATCH_DISCLOSURE_SUMMARY = "Describe a change" as const;

export const ARCHITECTURE_DIAGRAM_NL_PATCH_PROMPT_LABEL =
  "Describe a diagram change in plain language. Patches update the structured model; Mermaid is re-emitted from that model." as const;

export const ARCHITECTURE_DIAGRAM_NL_PATCH_ACCEPT_ACTION = "Accept patch" as const;

export const ARCHITECTURE_DIAGRAM_NL_PATCH_DISCARD_ACTION = "Discard" as const;

export const ARCHITECTURE_DIAGRAM_INFERRED_NO_SOURCE_SPAN =
  "No source span was stored for this inferred component." as const;

export function formatArchitectureDiagramInferenceNote(sectionTitle: string): string {
  const trimmed = sectionTitle.trim();

  if (trimmed.length === 0) {
    return ARCHITECTURE_DIAGRAM_INFERRED_NO_SOURCE_SPAN;
  }

  return `Inferred from brief section: ${trimmed}`;
}

export const ARCHITECTURE_DIAGRAM_REGENERATE_MERGE_TITLE = "Merge regenerated diagram" as const;

export const ARCHITECTURE_DIAGRAM_REGENERATE_MERGE_LEAD =
  "Your hand-edited Mermaid is still active. Apply a merge to keep your nodes and add new inferred suggestions, or discard your edits and use the generated diagram." as const;

export const ARCHITECTURE_DIAGRAM_REGENERATE_MERGE_APPLY = "Apply merge" as const;

export const ARCHITECTURE_DIAGRAM_REGENERATE_MERGE_DISCARD_EDITS = "Discard my edits and use generated" as const;

export const ARCHITECTURE_DIAGRAM_VISION_DISABLED_HELPER =
  "Pixel diagrams stay NotVerifiable unless an administrator enables diagram vision." as const;

export const ARCHITECTURE_DIAGRAM_VISION_INTERPRET_ACTION = "Interpret with AI" as const;

export const ARCHITECTURE_DIAGRAM_VISION_ACCEPT_SELECTED = "Accept selected" as const;

export const ARCHITECTURE_DIAGRAM_MISSING_CATEGORY_LABELS = {
  "major-components": "major components",
  "external-systems": "external systems",
  "users-or-initiators": "users or initiating services",
  integrations: "integrations",
  "data-flows": "data flows",
  "trust-boundaries": "trust boundaries",
} as const;

/** Shared copy for architecture diagram viewport controls (SecureNow inventory + review detail). */

export const ARCHITECTURE_DIAGRAM_ZOOM_IN_LABEL = "Zoom in" as const;

export const ARCHITECTURE_DIAGRAM_ZOOM_OUT_LABEL = "Zoom out" as const;

export const ARCHITECTURE_DIAGRAM_RESET_ZOOM_LABEL = "Reset to 100%" as const;

export const ARCHITECTURE_DIAGRAM_ZOOM_PERCENT_LABEL = "Diagram zoom percentage" as const;

export const ARCHITECTURE_DIAGRAM_FIT_IN_VIEW_LABEL = "Fit in view" as const;

export const ARCHITECTURE_DIAGRAM_NEIGHBORHOOD_MAP_LABEL = "Neighborhood map" as const;

export const ARCHITECTURE_DIAGRAM_SUBSCRIPTION_NAME_NOT_STORED_ON_MAP =
  "Subscription name was not stored on this map." as const;

/** @deprecated Use {@link ARCHITECTURE_DIAGRAM_NEIGHBORHOOD_MAP_LABEL}. */
export const ARCHITECTURE_DIAGRAM_SUBSCRIPTION_MAP_LABEL = ARCHITECTURE_DIAGRAM_NEIGHBORHOOD_MAP_LABEL;

export const ARCHITECTURE_DIAGRAM_MAP_LABEL = "Map" as const;

export const ARCHITECTURE_DIAGRAM_PLATE_LABEL = "Full plate" as const;

export const ARCHITECTURE_DIAGRAM_VIEWPORT_HINT =
  "Focus the diagram, then Ctrl+scroll to zoom. + / − keys zoom. 0 or Fit in view resets to the fitted 100%." as const;

export const ARCHITECTURE_DIAGRAM_COMPONENT_NAME_NOT_STORED = "Component name was not stored." as const;

export const ARCHITECTURE_DIAGRAM_DATA_FLOW_NAME_NOT_STORED = "Flow name was not stored." as const;

export const ARCHITECTURE_DIAGRAM_DATA_FLOW_NAME_STORED_EMPTY = "Flow name was stored empty." as const;

export const ARCHITECTURE_DIAGRAM_SECTION_ENTITIES_NOT_STORED =
  "Entities were not stored." as const;

export const ARCHITECTURE_DIAGRAM_SECTION_ENTITIES_STORED_EMPTY =
  "Entities were stored empty." as const;

export const ARCHITECTURE_DIAGRAM_DATA_FLOW_NOT_MATCHED_PREFIX =
  "Data flow was not matched to diagram components:" as const;

export const ARCHITECTURE_DIAGRAM_CONNECTIONS_LEFT_OFF_PREFIX =
  "Connections were left off this diagram because an endpoint was not on the diagram:" as const;

export const ARCHITECTURE_DIAGRAM_TEXT_ALTERNATIVE_LIST_CAP = 48;

export function formatArchitectureDiagramDanglingConnectionsOmittedLine(omittedConnectionCount: number): string {
  const noun = omittedConnectionCount === 1 ? "connection was" : "connections were";

  return `${omittedConnectionCount} ${noun} left off this diagram because an endpoint was not on the diagram.`;
}

export function formatArchitectureDiagramTextAlternativeOverflowNotice(
  omittedNodeCount: number,
  omittedEdgeCount: number,
): string {
  const parts: string[] = [];

  if (omittedNodeCount > 0) {
    parts.push(
      `${omittedNodeCount} additional component${omittedNodeCount === 1 ? "" : "s"} were stored but are not listed in this text alternative.`,
    );
  }

  if (omittedEdgeCount > 0) {
    parts.push(
      `${omittedEdgeCount} additional connection${omittedEdgeCount === 1 ? "" : "s"} were stored but are not listed in this text alternative.`,
    );
  }

  return parts.join(" ");
}

export const ARCHITECTURE_DIAGRAM_DATA_FLOW_DETAIL_NOT_STORED =
  "Flow detail was not stored." as const;

export const ARCHITECTURE_DIAGRAM_DATA_FLOW_DETAIL_STORED_EMPTY =
  "Flow detail was stored empty." as const;

export function formatArchitectureDiagramUnlabeledComponentsNotice(entityCount: number): string {
  const noun = entityCount === 1 ? "component" : "components";

  return `The diagram includes ${entityCount} ${noun} whose names were not stored.`;
}

export function formatTrustBoundaryWithoutMembershipNote(boundaryNames: readonly string[]): string {
  return `Trust boundary names were stored without component membership: ${boundaryNames.join(", ")}.`;
}

export const ARCHITECTURE_DIAGRAM_TRUST_BOUNDARY_NAME_NOT_STORED =
  "Trust boundary name was not stored." as const;

export const ARCHITECTURE_DIAGRAM_TRUST_BOUNDARY_NAME_STORED_EMPTY =
  "Trust boundary name was stored empty." as const;

export function formatTrustBoundaryDisplayLabel(label: string): string {
  if (label.length === 0) {
    return ARCHITECTURE_DIAGRAM_TRUST_BOUNDARY_NAME_NOT_STORED;
  }

  if (label.trim().length === 0) {
    return ARCHITECTURE_DIAGRAM_TRUST_BOUNDARY_NAME_STORED_EMPTY;
  }

  return label.trim();
}

export function isArchitectureDiagramTrustBoundaryOmissionLabel(label: string): boolean {
  return (
    label === ARCHITECTURE_DIAGRAM_TRUST_BOUNDARY_NAME_NOT_STORED
    || label === ARCHITECTURE_DIAGRAM_TRUST_BOUNDARY_NAME_STORED_EMPTY
  );
}

export const ARCHITECTURE_DIAGRAM_PEOPLE_AND_SYSTEMS_ACTOR_NAME_NOT_STORED =
  "People and systems: Actor name was not stored — not drawn on the diagram." as const;

export const ARCHITECTURE_DIAGRAM_PEOPLE_AND_SYSTEMS_ACTOR_NAME_STORED_EMPTY =
  "People and systems: Actor name was stored empty — not drawn on the diagram." as const;

export function formatPeopleAndSystemsVendorKindNoDiagramRoleNote(actorLabel: string): string {
  const label = actorLabel.trim();

  return label.length > 0
    ? `People and systems: ${label} was not drawn because stored kind Vendor has no diagram role.`
    : "People and systems: Stored kind Vendor has no diagram role — not drawn on the diagram.";
}

export function formatReviewTitleNotCollectedSystemNote(reviewTitle: string): string {
  return `Review title: ${reviewTitle}. This title is not a collected system.`;
}

export function formatPeopleAndSystemsActorKindOmissionNote(actorLabel: string): string {
  const label = actorLabel.trim();

  return label.length > 0
    ? `People and systems: ${label} was not drawn because actor kind was not stored.`
    : "People and systems: Actor kind was not stored — not drawn on the diagram.";
}

export function formatUnmatchedArchitectureDataFlowLine(flow: string): string {
  const trimmed = flow.trim();

  if (trimmed.startsWith(ARCHITECTURE_DIAGRAM_DATA_FLOW_NOT_MATCHED_PREFIX)) {
    return trimmed;
  }

  return `${ARCHITECTURE_DIAGRAM_DATA_FLOW_NOT_MATCHED_PREFIX} ${trimmed}`;
}

function formatUnmatchedArchitectureDataFlowDetailSuffix(detail: string | null | undefined): string {
  if (detail === null || detail === undefined) {
    return ARCHITECTURE_DIAGRAM_DATA_FLOW_DETAIL_NOT_STORED;
  }

  const trimmedDetail = detail.trim();

  if (trimmedDetail.length === 0) {
    return ARCHITECTURE_DIAGRAM_DATA_FLOW_DETAIL_STORED_EMPTY;
  }

  return trimmedDetail;
}

export function formatUnmatchedArchitectureDataFlowEntity(
  entity: { readonly label: string; readonly detail?: string | null },
): string {
  const flowText = entity.label.trim();
  const flowNameLabel =
    flowText.length > 0
      ? flowText
      : ARCHITECTURE_DIAGRAM_DATA_FLOW_NAME_STORED_EMPTY;

  if (entity.detail === null || entity.detail === undefined) {
    return `${ARCHITECTURE_DIAGRAM_DATA_FLOW_NOT_MATCHED_PREFIX} ${flowNameLabel} (${ARCHITECTURE_DIAGRAM_DATA_FLOW_DETAIL_NOT_STORED})`;
  }

  const detailSuffix = formatUnmatchedArchitectureDataFlowDetailSuffix(entity.detail);

  return `${ARCHITECTURE_DIAGRAM_DATA_FLOW_NOT_MATCHED_PREFIX} ${flowNameLabel} (${detailSuffix})`;
}

export const ARCHITECTURE_DIAGRAM_NOT_GENERATED_MESSAGE =
  "Architecture diagram was not generated." as const;
