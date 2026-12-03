import {
  GOVERNANCE_INFRASTRUCTURE_ASK_PATH,
  GOVERNANCE_INFRASTRUCTURE_DECLARED_CONNECTIONS_PATH,
  GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_PATH,
  GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_PATH,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_PATH,
  GOVERNANCE_INFRASTRUCTURE_REMEDIATION_PATH,
  GOVERNANCE_INFRASTRUCTURE_RESOURCES_PATH,
} from "@/lib/governance/governance-infrastructure-route-paths";
import { OPERATOR_NAV_LINK_LABELS } from "@/lib/i18n";

export const GOVERNANCE_INFRASTRUCTURE_OVERVIEW_PAGE_TITLE = OPERATOR_NAV_LINK_LABELS.infrastructureOverview;

export const GOVERNANCE_INFRASTRUCTURE_OVERVIEW_PRIMARY_CONTENT_ID =
  "governance-infrastructure-overview-primary-content" as const;

export const GOVERNANCE_INFRASTRUCTURE_OVERVIEW_SKIP_LINK_LABEL = "Skip to infrastructure workbenches" as const;

export const GOVERNANCE_INFRASTRUCTURE_OVERVIEW_PAGE_LEAD =
  "Open Azure inventory evidence workbenches for snapshots, diagrams, diagram reconciliation, resource hubs, grounded Ask, and remediation instances." as const;

export const SECURENOW_HOME_PAGE_LEAD =
  "Review security findings, explore your Azure environment, and verify remediation." as const;

export const SECURENOW_HOME_CLAIM_DISCIPLINE =
  "Advice and inventory evidence on this page are not an official compliance report." as const;

export const GOVERNANCE_INFRASTRUCTURE_OVERVIEW_HUB_INTRO_WORKBENCHES =
  "Azure inventory evidence workbenches for snapshots, diagrams, diagram reconciliation, resource hubs, grounded Ask, and remediation instances." as const;

export const GOVERNANCE_INFRASTRUCTURE_OVERVIEW_HUB_INTRO_DESTINATIONS =
  "All seven destinations are available from this hub." as const;

export const GOVERNANCE_INFRASTRUCTURE_OVERVIEW_HUB_INTRO =
  `${GOVERNANCE_INFRASTRUCTURE_OVERVIEW_HUB_INTRO_WORKBENCHES} ${GOVERNANCE_INFRASTRUCTURE_OVERVIEW_HUB_INTRO_DESTINATIONS}` as const;

export const SECURENOW_HOME_GROUPED_SECTIONS_INTRO =
  "Findings, environment, remediation, compliance, and data sources are grouped below." as const;

export const GOVERNANCE_INFRASTRUCTURE_OVERVIEW_START_HERE_TITLE = "Start here" as const;

export const GOVERNANCE_INFRASTRUCTURE_OVERVIEW_START_HERE_BODY =
  "Open the resource explorer first when you need a single cloud resource hub, linked audit evidence, or IDs to paste into audit lineage lookup." as const;

export const GOVERNANCE_INFRASTRUCTURE_OVERVIEW_START_HERE_ACTION = "Open resource explorer" as const;

export const GOVERNANCE_INFRASTRUCTURE_OVERVIEW_WORKBENCHES_HEADING = "Evidence workbenches" as const;

export const GOVERNANCE_INFRASTRUCTURE_OVERVIEW_START_HERE_BADGE = "Recommended first step" as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_PAGE_TITLE = OPERATOR_NAV_LINK_LABELS.infrastructureAsk;

export const GOVERNANCE_INFRASTRUCTURE_ASK_PRIMARY_CONTENT_ID = "infra-ask-primary-content" as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_SKIP_LINK_LABEL = "Skip to Ask prompt" as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_OPERATOR_EYEBROW = "Advanced operations" as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_PAGE_LEAD =
  "Grounded Q&A over structured inventory rows with citation-backed answers. Use canned prompts or your own question when citations and insufficient-evidence outcomes are acceptable." as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_DRAWER_LEAD =
  "Ask grounded questions without leaving this workbench. Answers use the inventory snapshot in scope on this page." as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_DRAWER_FULL_PAGE_ACTION = "Open full Ask page" as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_CLAIM_DISCIPLINE =
  "Answers cite structured inventory rows only — not sealed review records or official assurance materials." as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_UNSCOPED_TITLE = "Open a resource to start" as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_UNSCOPED_BODY =
  "Browse the resource explorer and choose Ask from a resource hub, or paste a scoped link that includes a cloud resource id." as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_UNSCOPED_ACTION = "Browse resource explorer" as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_CONTEXT_LABEL = "Grounded to" as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_QUESTION_LABEL = "Question" as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_SIMULATOR_STATUS_LABEL = "Simulated" as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_CANNED_PROMPTS_LABEL = "Canned prompts" as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_SUBMIT_SHORTCUT_LABEL = "Ctrl+Enter" as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_SUBMIT_READINESS_EMPTY =
  "Enter a question before asking." as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_SUBMIT_READINESS_BUSY = "Waiting for the current answer…" as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_SUBMIT_BLOCKED_LABEL = "Ask blocked" as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_SUBMIT_FAILED_LABEL = "Ask failed" as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_SCOPE_BACK_LINKS_LABEL = "Related workbenches" as const;

export const GOVERNANCE_INFRASTRUCTURE_ASK_TRANSCRIPT_INDEX_LABEL = "Ask transcript" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_PAGE_TITLE =
  OPERATOR_NAV_LINK_LABELS.infrastructureDiagramReconcile;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_PRIMARY_CONTENT_ID =
  "infra-diagram-reconcile-primary-content" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_SKIP_LINK_LABEL =
  "Skip to diagram reconciliation" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_PAGE_LEAD =
  "Reconcile an ingested architecture diagram against an Azure inventory snapshot and review correspondence rows." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_CLAIM_DISCIPLINE =
  "Correspondence rows are deterministic — AI rationale appears only on Probable or Unknown confidence bands and cannot promote insufficient evidence to confirmed." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_NO_SAVED_RECONCILIATION_TITLE =
  "No saved reconciliation" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_NO_SAVED_RECONCILIATION_DESCRIPTION =
  "No saved reconciliation exists for this sealed review record and inventory snapshot yet. Run reconciliation after ingesting a diagram model." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_RECONCILIATION_LOAD_ERROR_TITLE =
  "Could not load saved reconciliation" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_INGEST_SUCCESS_AUDIT_NOTE =
  "Diagram ingest recorded on the audit trail for this sealed review record." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_DRAFT_RESTORED_LABEL =
  "Draft restored" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_SOURCE_NAME_PLACEHOLDER =
  "uploaded-diagram" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_INGEST_BUTTON_LABEL =
  "Ingest diagram to review record" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_RECONCILE_BUTTON_LABEL =
  "Reconcile diagram" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_RESOURCE_SCOPE_LABEL =
  "All resources" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_SCOPE_LABEL = "Scoped to resource" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_LOAD_ERROR_TITLE =
  "Diagram reconciliation unavailable" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_LOAD_MODEL_ERROR_TITLE =
  "Could not load diagram model" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_REVIEW_ID_REQUIRED_ERROR =
  "Review id required — Enter a sealed review record id before ingesting a diagram." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_DIAGRAM_SOURCE_REQUIRED_ERROR =
  "Diagram source required — Paste Mermaid diagram text before ingesting." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_INGEST_ERROR_TITLE =
  "Diagram ingest failed" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_RUN_SNAPSHOT_REQUIRED_ERROR =
  "Run and snapshot required — Select a sealed run and inventory snapshot before reconciling." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_RECONCILE_ERROR_TITLE =
  "Reconciliation failed" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_FINDING_ERROR_TITLE =
  "Could not create operational finding" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_COPY_ERROR_TITLE =
  "Copy failed" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_RUN_ID_LABEL = "Sealed review record id" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_PAGE_TITLE = OPERATOR_NAV_LINK_LABELS.infrastructureDiagrams;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_PRIMARY_CONTENT_ID = "infra-diagrams-primary-content" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SKIP_LINK_LABEL = "Skip to diagram viewer" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_PAGE_LEAD =
  "Render inventory diagrams from snapshot evidence." as const;

export const SECURENOW_INFRASTRUCTURE_DIAGRAMS_PAGE_LEAD =
  "Render Azure inventory diagrams from snapshot evidence. SecureNow collection is Azure-only." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_EXPORT_HONESTY_LINE =
  "PNG export is a raster of the diagram viewport. Download Mermaid source saves the Mermaid text shown here — not graph JSON or a sealed review record. Neither export is an architecture package or sponsor briefing. These downloads do not prove live traffic or relationships beyond the stored snapshot. Stored diagram question answers are not in the PNG or the Mermaid file. They stay on the question bar." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SCOPE_LABEL = "Scoped to resource" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_LOAD_ERROR_TITLE = "Inventory diagrams unavailable" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OPEN_ACTION = "Open diagrams" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_PNG_EXPORT_ERROR_TITLE =
  "Could not download diagram PNG" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_PNG_EXPORT_ERROR_RECOVERY = {
  whatFailed:
    "Server-side PNG rendering is unavailable in this environment and the browser could not safely rasterize the diagram.",
  whatIsIntact: "The in-browser diagram and Mermaid export remain available.",
  nextStep:
    "Use Download Mermaid source, screenshot the diagram viewport, or ask your operator to enable Mermaid CLI on the API host.",
} as const;

/** Shown after a successful browser PNG fallback when the API host lacks mmdc. */
export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_PNG_BROWSER_FALLBACK_NOTE =
  "Downloaded a browser-rendered PNG because server-side rasterization is unavailable in this environment. Branded server PNG requires Mermaid CLI on the API host." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SUBSCRIPTION_CHANGE_DIALOG_TITLE =
  "Change subscription filter?" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SUBSCRIPTION_CHANGE_DIALOG_BODY =
  "Changing the subscription clears the selected snapshot and diagram type." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SUBSCRIPTION_CHANGE_DIALOG_CANCEL =
  "Keep current filter" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SUBSCRIPTION_CHANGE_DIALOG_CONFIRM =
  "Change subscription" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_EMPTY_SNAPSHOTS_TITLE = "No inventory snapshots yet" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_EMPTY_SNAPSHOTS_BODY =
  "Upload an inventory ZIP on the review, or connect a read-only cloud account. This page draws a diagram after a snapshot exists." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_RENDER_FAILED_TITLE = "Diagram render failed" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_RENDER_FAILED_BODY =
  "The selected diagram type could not be rendered for this snapshot. Retry or choose a different type." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SUBSCRIPTION_LABEL = "Subscription" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SUBSCRIPTION_PROMPT_TITLE = "Select a subscription" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SNAPSHOT_LABEL = "Snapshot" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_MODE_LABEL = "Diagram Type" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_TYPE_PLACEHOLDER = "Select Type" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_TYPE_PROMPT_TITLE = "Select a diagram type" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_TYPE_PROMPT_BODY =
  "Choose a diagram type to render this snapshot." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SEED_NODE_LABEL = "Starting Resource" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SEED_NODE_PASTE_LABEL = "Resource Id" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SEED_NODE_HELPER = "Pick a Starting Resource" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_NODES_SEED_HINT =
  "To diagram one resource and its neighbors, choose Focus neighborhood on that row." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_NODES_DISCLOSURE_LABEL = "Nodes" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_EDGES_DISCLOSURE_LABEL = "Edges" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_CONNECTED_SECTION =
  "Has a line on this diagram" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_USED_SECTION =
  "Used off-diagram" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_USED_DETAIL_NOT_STORED =
  "Off-diagram use detail was not stored." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_ORPHANED_SECTION =
  "No stored association" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_UNCONNECTED_SECTION =
  "No line on this diagram was stored." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_UNKNOWN_SECTION =
  "Connection state was not classified." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_UNKNOWN_EMPTY_DETAIL =
  "No connection state detail was stored." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_UNKNOWN_FILTER_LABEL =
  "Narrow resources whose connection state was not classified" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_UNKNOWN_FILTER_SCOPE_ALL =
  "All resources whose connection state was not classified" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_UNKNOWN_FILTER_STARTING_RG_MISSING =
  "Starting resource has no stored resource group — narrow by resource group is unavailable." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_UNKNOWN_FILTER_SCOPE_STARTING_RG =
  "Same resource group as starting resource" as const;

export function startingDiagramOutlineResourceGroupStored(
  startingNode: { readonly resourceGroup?: string | null } | null,
): boolean {
  return (startingNode?.resourceGroup?.trim() ?? "").length > 0;
}

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_UNKNOWN_FILTER_SCOPE_DIAGRAM_NEIGHBOR =
  "Shares a diagram edge with the starting resource (layout adjacency, not network isolation)." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_UNKNOWN_FILTER_SEARCH_LABEL =
  "Search rows whose connection state was not classified" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_UNKNOWN_FILTER_SUMMARY =
  "Showing {shown} of {total} resources whose connection state was not classified." as const;

export function formatGovernanceInfrastructureDiagramsOutlineUnknownQuestionsLead(count: number): string {
  if (count === 1) {
    return "1 resource has connection state that was not classified on this diagram outline.";
  }

  return `${count} resources have connection state that was not classified on this diagram outline.`;
}

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_UNKNOWN_SECTION_COUNT_FILTERED =
  "{shown} of {total}" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_LEDGER_DISCLOSURE_LABEL =
  "Dropped imports" as const;

/** @deprecated Prefer NSG_NO_ASSOCIATION / NSG_OFF_DIAGRAM_TARGET drop-gate labels. */
export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_UNATTACHED_NSG_LABEL =
  "No subnet or network interface association was stored." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_NSG_NO_ASSOCIATION_LABEL =
  "No subnet or network interface association was stored." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_NSG_ASSOCIATION_TARGET_ID_NOT_STORED_LABEL =
  "NSG association target id was not stored." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_OUTLINE_NSG_OFF_DIAGRAM_TARGET_LABEL =
  "This NSG names a target that is not on this diagram." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_DEPENDENCY_SEED_REQUIRED_TITLE =
  "Pick a starting resource before rendering" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_DEPENDENCY_SEED_REQUIRED_BODY =
  "Dependency neighborhood starts from one inventory resource. Choose Focus neighborhood on a Nodes row (for example a virtual network). You can also paste a cloud resource id or ARM id, then choose Focus neighborhood." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_DEPENDENCY_SEED_PROMPT_TITLE =
  "Choose a starting resource" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_DEPENDENCY_SEED_PROMPT_BODY =
  "Open Executive, Network, Identity, or Data, then choose Focus neighborhood on a Nodes row. The diagram shows that resource plus its neighbors." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_DEPENDENCY_SEED_FOCUS_ACTION =
  "Focus neighborhood" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_DEPENDENCY_SEED_DIALOG_DISMISS =
  "Dismiss" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_DEPENDENCY_SEED_EMPTY_TITLE =
  "Starting resource did not match this snapshot" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_DEPENDENCY_SEED_EMPTY_BODY =
  "No neighborhood was found for that starting resource. Choose Focus neighborhood on a Nodes row, or paste the cloud resource id or ARM id for a resource in this snapshot." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_DEPENDENCY_SEED_RENDER_FAILED_BODY =
  "Diagram rendering failed for the selected starting resource. Pick a different Nodes row and try again." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_EMPTY_CONTENT_TITLE =
  "No diagram nodes for this mode" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_EMPTY_CONTENT_BODY =
  "This snapshot has no topology nodes for the selected diagram mode. Try Executive, Full subscription, or Pick a Resource Group, or open the resource explorer." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_DENSITY_COACH_TOO_LARGE_TITLE =
  "This view is too large to read." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_DENSITY_COACH_TOO_LARGE_BODY =
  "Pick a smaller existing workbench mode instead of zooming into an unreadable plate." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_DENSITY_COACH_EMPTY_IDENTITY_TITLE =
  "Identity resources were omitted from this snapshot." as const;

// Hosted capture drops user-assigned identities before the snapshot is saved.
// Identity mode cannot put those rows back, so this copy names that gap.
export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_DENSITY_COACH_EMPTY_IDENTITY_BODY =
  "Identity mode draws only identity resource types, such as user-assigned managed identities. The collector omits those types when it saves the snapshot, so this view has nothing to draw. An identity attached to a virtual machine or app is a property on that resource, not its own box. Role assignments are stored separately and do not appear here. Try Executive, Full subscription, or Pick a Resource Group." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_DENSITY_COACH_EMPTY_IDENTITY_RECORDED_TYPES_PREFIX =
  "Default inventory lists hide these identity resource types:" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_RESOURCE_GROUP_PICKER_TITLE = "Resource groups" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_RESOURCE_GROUP_PICKER_ALL = "All" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_RESOURCE_GROUP_PICKER_BODY =
  "Choose a resource group to render its inventory diagram." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_RESOURCE_GROUP_PICKER_PROMPT_TITLE =
  "Pick a resource group" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_RESOURCE_GROUP_PICKER_PROMPT_BODY =
  "This list shows resource groups in the selected snapshot. Select a card to render that group." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_RESOURCE_GROUP_MAP_CAPTION =
  "This diagram shows one node per resource group, not every Azure resource. Pick a Resource Group to see resources inside a group." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_BACKBONE_KEEP_CAPTION =
  "This diagram keeps virtual machines, databases, networks, and other backbone resources. Some components are hidden. Pick a Resource Group to see every resource in one group." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_DATA_FLOW_CAPTION_TITLE =
  "Declared pipeline wiring" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_PARTITIONED_BODY =
  "This snapshot is too large for a single diagram in the selected mode. Pick a focused view — Executive is the default — or choose Pick a Resource Group." as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_INCLUDE_NEVER_SHOW_LABEL =
  "Include always-excluded resources" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_DISPLAY_OPTIONS_HELP =
  "An unchecked option leaves those resources or links out of this drawing. They can still be in the snapshot." as const;

/** @deprecated Use {@link GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_INCLUDE_NEVER_SHOW_LABEL}. */
export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_SHOW_TRIVIAL_COMPONENTS_LABEL =
  GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_INCLUDE_NEVER_SHOW_LABEL;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_ALWAYS_EXCLUDED_TITLE =
  "Always excluded from diagrams" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_EXECUTIVE_ALWAYS_SHOW_TITLE =
  "Always show on Executive diagrams" as const;

export const GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_EXECUTIVE_ALWAYS_SHOW_BODY =
  "Uncheck a tier to hide those resources from the Executive view. Virtual networks always remain visible." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_PAGE_TITLE = OPERATOR_NAV_LINK_LABELS.infrastructureDrift;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_PRIMARY_CONTENT_ID = "infra-drift-primary-content" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SKIP_LINK_LABEL = "Skip to drift comparison" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_PAGE_SUBTITLE =
  "Compare inventory snapshots and classify drift. Pick current and baseline snapshots before exporting advisory Terraform." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_PAGE_SUBTITLE_LEAD =
  "Compare inventory snapshots and classify drift." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_PAGE_SUBTITLE_SECONDARY =
  "Pick current and baseline snapshots before exporting advisory Terraform." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_PAGE_LEAD =
  "Compare inventory snapshots, inspect semantic drift rows, and export advisory Terraform reconstructed from snapshot evidence." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_CLAIM_DISCIPLINE =
  "Advisory Terraform exports are reconstructed from inventory evidence — not original Terraform and must not be applied without human review." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SCOPE_LABEL = "Scoped to resource" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_LOAD_ERROR_TITLE = "Drift workbench unavailable" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EXPORT_ERROR_TITLE =
  "Could not download Terraform advisory export" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOT_LABEL = "Current snapshot" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_INVENTORY_PICKER_LABEL = "Inventory file" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_INVENTORY_PICKER_PLACEHOLDER = "Select an inventory…" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_SECTION_TITLE = "Inventory snapshots" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_SECTION_BODY =
  "Choose an inventory file to export advisory Terraform or compare drift against a later capture." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_TABLE_ARIA_LABEL = "Inventory snapshots" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_TABLE_SUBSCRIPTION_COLUMN_LABEL = "Subscription" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_TABLE_CAPTURED_COLUMN_LABEL = "Captured" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_TABLE_RESOURCES_COLUMN_LABEL = "Resources" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_TABLE_RELATIONSHIPS_COLUMN_LABEL = "Relationships" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_TABLE_SELECT_ACTION_LABEL = "Select" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_TABLE_SELECTED_LABEL = "Selected" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_TABLE_ACTIONS_COLUMN_LABEL = "Actions" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_TABLE_DELETE_ACTION_LABEL = "Delete" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_TABLE_DELETE_IN_PROGRESS_LABEL = "Deleting…" as const;

export function formatGovernanceInfrastructureDriftDeleteSnapshotAriaLabel(subscriptionLabel: string): string {
  return `Delete inventory snapshot for ${subscriptionLabel}`;
}

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_CLEAR_SNAPSHOT_SELECTION_LABEL = "Clear selection" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_LATER_CAPTURES_NONE_LABEL =
  "No later captures are available." as const;

export function GOVERNANCE_INFRASTRUCTURE_DRIFT_LATER_CAPTURES_SAME_SUBSCRIPTION_LABEL(count: number): string {
  return count === 1
    ? "1 later capture available in the same subscription."
    : `${count} later captures available in the same subscription.`;
}

export function GOVERNANCE_INFRASTRUCTURE_DRIFT_LATER_CAPTURES_CROSS_SUBSCRIPTION_SUFFIX(count: number): string {
  return count === 1
    ? "1 later capture available in other subscriptions."
    : `${count} later captures available in other subscriptions.`;
}

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_RESUME_LAST_COMPARISON_TITLE = "Resume last comparison" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_RESUME_LAST_COMPARISON_BODY =
  "Restore your previous snapshot, diff, and change selection from this browser." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_RESUME_LAST_COMPARISON_ACTION_LABEL = "Resume last comparison" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_DELETE_CONFIRM_TITLE = "Delete inventory snapshot?" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_DELETE_CONFIRM_BODY =
  "This permanently removes the snapshot and derived drift, diagram, and advisory Terraform rows. Detach architecture bindings and close remediation instances that reference it first." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_DELETE_CONFIRM_ACTION_LABEL = "Delete snapshot" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_DELETE_CONFIRM_IN_PROGRESS_LABEL = "Deleting…" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_TABLE_LOADING_LABEL = "Loading snapshots…" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_DRIFT_ANALYSIS_SECTION_TITLE = "Analyze drift" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_DRIFT_ANALYSIS_SECTION_BODY =
  "Choose a diff against another capture to inspect property-level drift rows." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_DIFF_LABEL = "Diff vs other snapshot" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_INCLUDE_UNCHANGED_LABEL = "Include unchanged resources" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_INCLUDE_UNCHANGED_HELPER =
  "Show resources that exist in both snapshots with no recorded property or relationship changes." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_RISKY_ONLY_LABEL = "Show risky changes only" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_RISKY_ONLY_HELPER =
  "Hide drift rows classified as none or unknown risk." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_CROSS_SUBSCRIPTION_DIFF_DIALOG_TITLE =
  "Different subscription selected" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_CROSS_SUBSCRIPTION_DIFF_DIALOG_CANCEL = "Keep current selection" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_CROSS_SUBSCRIPTION_DIFF_DIALOG_CONFIRM = "Continue anyway" as const;

export function formatGovernanceInfrastructureDriftCrossSubscriptionDiffDialogDescription(
  anchorSubscriptionLabel: string,
  nextSubscriptionLabel: string,
): string {
  return `You selected ${nextSubscriptionLabel}, which differs from the first snapshot subscription (${anchorSubscriptionLabel}). Drift diffs are normally compared within one Azure subscription. Do you still want to continue?`;
}

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_SNAPSHOTS_TITLE = "No inventory snapshots yet" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_SNAPSHOTS_BODY =
  "No stored inventory snapshot is available yet. Open cloud connections to configure read-only access; the first successful capture makes drift comparisons available." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_SNAPSHOTS_ACTION = "Open cloud connections" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_DIFFS_TITLE = "No diffs for this snapshot" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_DIFFS_BODY =
  "No changes were found for this comparison. Drift diffs appear after a second snapshot is captured for the same subscription." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_LATER_DIFFS_TITLE =
  "No later inventory captures to compare" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_LATER_DIFFS_BODY =
  "Diff options only include inventory files captured after the snapshot you selected." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_CHANGES_TITLE = "No drift rows in this diff" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_CHANGES_BODY =
  "Select a diff above to view property-level changes for the chosen snapshot." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_INVENTORY_TITLE = "No inventory rows in this snapshot" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_INVENTORY_BODY =
  "This snapshot has no captured resources to display." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_INVENTORY_SCOPED_BODY =
  "No inventory rows match the scoped cloud resource for this snapshot." as const;

export function GOVERNANCE_INFRASTRUCTURE_DRIFT_RESOURCE_GROUP_DETAIL_HEADING(changeCount: number): string {
  return `${changeCount} property changes on this resource`;
}

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_CHANGES_SCOPED_BODY =
  "No drift rows match the scoped cloud resource for this diff." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SCOPE_FRESHNESS_LABEL = "Evidence scope" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_TABLE_RESOURCE_FILTER_LABEL = "Resource contains" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_TABLE_RISK_FILTER_LABEL = "Risk" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_TABLE_CHANGE_TYPE_FILTER_LABEL = "Change type" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_TABLE_RESOURCE_COLUMN_LABEL = "Resource" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_TABLE_RESOURCE_GROUP_COLUMN_LABEL = "Resource group" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_TABLE_RESOURCE_TYPE_COLUMN_LABEL = "Resource type" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_INVENTORY_TABLE_ARIA_LABEL = "Snapshot inventory resources" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_CHANGES_TABLE_ARIA_LABEL = "Inventory drift changes" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EXPORT_SOURCE_SNAPSHOT_LABEL = "Source snapshot" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EXPORT_RECEIPT_TITLE = "Advisory export completed" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_EXPORT_DISABLED_NO_SNAPSHOT =
  "Select a snapshot before exporting advisory Terraform." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_CHANGE_ID_LABEL = "Change id" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_CHANGED_BY_LABEL = "Changed by" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_CHANGED_BY_UNAVAILABLE =
  "Changed-by name was not stored." as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOT_ID_LABEL = "Snapshot id" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_DIFF_ID_LABEL = "Diff id" as const;

export const GOVERNANCE_INFRASTRUCTURE_DRIFT_CHANGE_IDENTIFIERS_TITLE = "Technical identifiers" as const;

export const GOVERNANCE_INFRASTRUCTURE_REMEDIATION_PAGE_TITLE = OPERATOR_NAV_LINK_LABELS.infrastructureRemediation;

export const GOVERNANCE_INFRASTRUCTURE_REMEDIATION_PRIMARY_CONTENT_ID = "infra-remediation-primary-content" as const;

export const GOVERNANCE_INFRASTRUCTURE_REMEDIATION_SKIP_LINK_LABEL = "Skip to remediation factory" as const;

export const GOVERNANCE_INFRASTRUCTURE_REMEDIATION_PAGE_LEAD =
  "Track remediation instances and waves with advisory-only execute honesty — preflight, approve, execute, and verify against inventory snapshots." as const;

export const GOVERNANCE_INFRASTRUCTURE_REMEDIATION_CLAIM_DISCIPLINE =
  "Execute emits advisory guidance only — not original Terraform and must not be applied without human review and approval." as const;

export const GOVERNANCE_INFRASTRUCTURE_REMEDIATION_SCOPE_LABEL = "Scoped to resource" as const;

export const GOVERNANCE_INFRASTRUCTURE_REMEDIATION_FINDING_SCOPE_LABEL = "Linked from finding" as const;

export const GOVERNANCE_INFRASTRUCTURE_REMEDIATION_LOAD_ERROR_TITLE = "Remediation factory unavailable" as const;

export const GOVERNANCE_INFRASTRUCTURE_REMEDIATION_FINDING_ID_LABEL = "Operational finding id" as const;

export const GOVERNANCE_INFRASTRUCTURE_REMEDIATION_SNAPSHOT_LABEL = "Inventory snapshot" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_PAGE_TITLE = OPERATOR_NAV_LINK_LABELS.infrastructureResources;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_PRIMARY_CONTENT_ID = "infra-resource-explorer-primary-content" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_SKIP_LINK_LABEL = "Skip to resource list" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_PAGE_LEAD =
  "Browse cloud resources, apply work-queue filters, and open evidence hubs for drift, findings, remediation, and Ask." as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_CLAIM_DISCIPLINE =
  "Resource rows reflect observed ARM inventory — work counts and hub tabs may lag ingestion. Confirm snapshot scope before sealed-record citations." as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_FILTER_MAX_LENGTH = 50 as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_LOAD_ERROR_TITLE = "Resource explorer unavailable" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_NAME_PREFIX_LABEL = "Name Prefix" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_RESOURCE_TYPE_LABEL = "Resource Type" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_RESOURCE_GROUP_LABEL = "Resource Group" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_WORK_NONE_LABEL = "None" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_WORK_COUNTS_NOT_STORED_LABEL =
  "Work counts were not stored." as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_SCOPE_ALL_LABEL = "All resources" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_CLEAR_FILTERS_LABEL = "Clear filters" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_UNAPPLIED_FILTERS_LABEL = "Unapplied filter changes" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_SORT_PAGE_LOCAL_DISCLOSURE =
  "Sorting applies to the current page only." as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_WORK_MARKERS_KEY_LABEL =
  "F findings · R remediation · D drift" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_INVENTORY_LATEST_SNAPSHOT_LABEL = "Latest inventory" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_INVENTORY_PINNED_SNAPSHOT_LABEL = "Pinned snapshot" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_INVENTORY_AS_OF_LABEL = "Inventory as of" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCES_REDIRECT_LABEL = "Opening resource evidence hub…" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_PAGE_TITLE = "Resource evidence hub" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_PRIMARY_CONTENT_ID = "infra-resource-hub-primary-content" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_SKIP_LINK_LABEL = "Skip to resource evidence hub" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_PAGE_LEAD =
  "Review drift, findings, remediation, diagram correspondence, Terraform mapping, and audit lineage for one cloud resource." as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_CLAIM_DISCIPLINE =
  "Hub tabs surface inventory evidence scoped to this resource — not sealed review records or official assurance materials." as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_LOAD_ERROR_TITLE = "Resource evidence hub unavailable" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_CLOUD_RESOURCE_ID_LABEL = "Cloud resource id" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_ARM_RESOURCE_PATH_LABEL = "ARM resource path" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_TERRAFORM_ADDRESS_LABEL = "Terraform address" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_DRIFT_EMPTY_TITLE = "No drift rows for this resource" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_DRIFT_EMPTY_BODY =
  "Inventory snapshots for this cloud resource show no property changes yet. Capture a new snapshot or open the drift workbench to compare baselines." as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_FINDINGS_EMPTY_TITLE = "No findings in this stream" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_FINDINGS_EMPTY_BODY =
  "Operational security and architecture review findings linked to this resource will appear here when present." as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_REMEDIATION_EMPTY_TITLE =
  "No remediation instances linked" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_REMEDIATION_EMPTY_BODY =
  "Remediation factory instances scoped to this resource will appear here after you match a finding or create a draft." as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_DIAGRAM_EMPTY_TITLE =
  "No diagram correspondence linked" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_DIAGRAM_EMPTY_BODY =
  "Diagram reconciliation has not linked a node to this cloud resource yet. Open diagram reconcile to map inventory to architecture diagrams." as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_CONFIG_EMPTY_TITLE =
  "No snapshot-backed configuration" as const;

export const GOVERNANCE_INFRASTRUCTURE_RESOURCE_HUB_CONFIG_EMPTY_BODY =
  "Capture an inventory snapshot for this resource to surface type, region, and property evidence on the overview tab." as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_PAGE_TITLE = OPERATOR_NAV_LINK_LABELS.infrastructureTerraform;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_PRIMARY_CONTENT_ID = "infra-terraform-primary-content" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_SKIP_LINK_LABEL = "Skip to Terraform mapping" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_PAGE_LEAD =
  "Review advisory Terraform addresses reconstructed from inventory snapshots for a scoped cloud resource before exporting from drift." as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_CLAIM_DISCIPLINE =
  "Advisory mapping is reconstructed from inventory evidence — not original Terraform and must not be applied without human review." as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_SCOPE_LABEL = "Scoped to resource" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_UNSCOPED_TITLE = "Open a resource to review mapping" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_UNSCOPED_BODY =
  "Browse the resource explorer or open drift to pick a snapshot, then open Terraform mapping from a resource hub row." as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_UNSCOPED_ANNOUNCEMENT =
  "Terraform mapping is not scoped to a cloud resource." as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_UNSCOPED_RESOURCES_ACTION = "Browse resource explorer" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_UNSCOPED_DRIFT_ACTION = "Open drift workbench" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_KEYBOARD_AFFORDANCE =
  "F1 opens page help; Ctrl+K opens search." as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_BUILD_PROVENANCE_LIMITATION_LABEL =
  "Provenance limitation:" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_BUILD_PROVENANCE_LIMITATION_BODY =
  "Build identity is unavailable in this environment, so screenshots and support bundles cannot be tied to a deployed UI commit from this page alone." as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_BUILD_PROVENANCE_LIMITATION =
  `${GOVERNANCE_INFRASTRUCTURE_TERRAFORM_BUILD_PROVENANCE_LIMITATION_LABEL} ${GOVERNANCE_INFRASTRUCTURE_TERRAFORM_BUILD_PROVENANCE_LIMITATION_BODY}` as const;

export const GOVERNANCE_INFRASTRUCTURE_WORKBENCH_BUILD_PROVENANCE_LIMITATION =
  GOVERNANCE_INFRASTRUCTURE_TERRAFORM_BUILD_PROVENANCE_LIMITATION;

export const GOVERNANCE_INFRASTRUCTURE_WORKBENCH_BUILD_PROVENANCE_LIMITATION_LABEL =
  GOVERNANCE_INFRASTRUCTURE_TERRAFORM_BUILD_PROVENANCE_LIMITATION_LABEL;

export const GOVERNANCE_INFRASTRUCTURE_WORKBENCH_BUILD_PROVENANCE_LIMITATION_BODY =
  GOVERNANCE_INFRASTRUCTURE_TERRAFORM_BUILD_PROVENANCE_LIMITATION_BODY;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_CONTINUE_LAST_TITLE = "Resume recent scoped mapping" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_CONTINUE_LAST_ACTION = "Open mapping" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_SNAPSHOT_DEEP_LINK_RECOVERY =
  "Pick a snapshot from drift or clear the linked snapshot to use the resource hub default." as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_CLEAR_RESOURCE_SCOPE_ACTION = "Clear resource scope" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_CLEAR_SNAPSHOT_SCOPE_ACTION = "Clear linked snapshot" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_SCOPE_NOT_SCOPED_LABEL = "Not scoped" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_SCOPE_SCOPED_LABEL = "Scoped" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_ADVISORY_RECONSTRUCTED_TAG = "Advisory · reconstructed" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_SCOPE_PICKER_LABEL = "Cloud resource" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_SCOPE_PICKER_PLACEHOLDER =
  "Search by resource name or paste a cloud resource id" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_RECENT_MAPPINGS_TITLE = "Recent mappings" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_NOT_MAPPED_TITLE = "No Terraform mapping for this snapshot" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_NOT_MAPPED_BODY =
  "No advisory Terraform address is mapped for this resource in the selected snapshot." as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_NOT_MAPPED_TAG = "Not mapped" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_EXPORT_DISABLED_NO_SNAPSHOT =
  "Select a snapshot with inventory evidence before downloading the advisory ZIP." as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_APPLY_SAFETY_WARNING =
  "Advisory Terraform is reconstructed from inventory evidence — review before any apply; exports are not validated for safe cloud apply." as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_APPLY_SAFETY_WARNING_ID =
  "infra-terraform-apply-safety-warning" as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_SCOPE_PICKER_INVALID_ENTER =
  "Enter a valid cloud resource UUID or pick a resource from the list." as const;

export const GOVERNANCE_INFRASTRUCTURE_TERRAFORM_HUB_LOAD_RETRY_ACTION = "Retry load" as const;

export const GOVERNANCE_INFRASTRUCTURE_DECLARED_CONNECTIONS_PAGE_TITLE = "Declared connections" as const;

export const GOVERNANCE_INFRASTRUCTURE_DECLARED_CONNECTIONS_PAGE_LEAD =
  "Record dependencies and connectivity that Azure inventory alone cannot prove — for example connection strings in application config that are not ingested.";

export const GOVERNANCE_INFRASTRUCTURE_DECLARED_CONNECTIONS_CLAIM_DISCIPLINE =
  "Declared connections are HumanAssertion edges with required expiry. They may strengthen path and diagram reasoning; they are not observed ARM facts.";

export const GOVERNANCE_INFRASTRUCTURE_DECLARED_CONNECTIONS_PRIMARY_CONTENT_ID =
  "infra-declared-connections-primary-content" as const;

export const GOVERNANCE_INFRASTRUCTURE_DECLARED_CONNECTIONS_SKIP_LINK_LABEL =
  "Skip to declared connections" as const;

export const GOVERNANCE_INFRASTRUCTURE_DECLARED_CONNECTIONS_LOAD_ERROR_TITLE =
  "Declared connections unavailable" as const;

export type InfrastructureWorkbenchRow = {
  readonly href: string;
  readonly label: string;
  readonly summary: string;
  readonly recommendedFirst?: boolean;
};

/** Hub table rows — overview route is not listed here. */
export const INFRASTRUCTURE_WORKBENCH_ROWS: readonly InfrastructureWorkbenchRow[] = [
  {
    href: GOVERNANCE_INFRASTRUCTURE_RESOURCES_PATH,
    label: OPERATOR_NAV_LINK_LABELS.infrastructureResources,
    summary: "Explore cloud resources and open the evidence hub for a single resource.",
    recommendedFirst: true,
  },
  {
    href: GOVERNANCE_INFRASTRUCTURE_DECLARED_CONNECTIONS_PATH,
    label: GOVERNANCE_INFRASTRUCTURE_DECLARED_CONNECTIONS_PAGE_TITLE,
    summary: "Declare edges between resources when config files or tribal knowledge are not ingested.",
  },
  {
    href: GOVERNANCE_INFRASTRUCTURE_DRIFT_PATH,
    label: OPERATOR_NAV_LINK_LABELS.infrastructureDrift,
    summary: "Compare inventory snapshots, classify drift, and export advisory Terraform.",
  },
  {
    href: GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_PATH,
    label: OPERATOR_NAV_LINK_LABELS.infrastructureDiagrams,
    summary: "Render inventory diagrams, a resource group map for large subscriptions, and server PNG export.",
  },
  {
    href: GOVERNANCE_INFRASTRUCTURE_DIAGRAM_RECONCILE_PATH,
    label: OPERATOR_NAV_LINK_LABELS.infrastructureDiagramReconcile,
    summary: "Reconcile uploaded diagrams against inventory snapshots with explainable correspondence rows.",
  },
  {
    href: GOVERNANCE_INFRASTRUCTURE_ASK_PATH,
    label: OPERATOR_NAV_LINK_LABELS.infrastructureAsk,
    summary: "Ask grounded questions about inventory evidence with citation-backed answers.",
  },
  {
    href: GOVERNANCE_INFRASTRUCTURE_REMEDIATION_PATH,
    label: OPERATOR_NAV_LINK_LABELS.infrastructureRemediation,
    summary: "Track remediation instances and waves with advisory-only execute honesty.",
  },
];

export function formatGovernanceInfrastructureInlineActionError(title: string, detail?: string | null): string {
  const trimmed = detail?.trim() ?? "";

  if (trimmed.length > 0) {
    return `${title} — ${trimmed}`;
  }

  return title;
}
