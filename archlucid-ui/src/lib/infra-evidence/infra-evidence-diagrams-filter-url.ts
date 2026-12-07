import { GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_PATH } from "@/lib/governance/governance-infrastructure-route-paths";
import {
  formatInfraDiagramsHiddenExecutiveTierKeysForSearch,
  parseInfraDiagramsHiddenExecutiveTierKeysFromSearch,
} from "@/lib/infra-evidence/infra-evidence-diagrams-executive-tiers";
import { applyOperatorUrlSelectionSwitch } from "@/lib/operator/operator-url-selection-switch";
import {
  RESOURCE_HUB_ASSESSMENT_ID_PARAM,
  RESOURCE_HUB_AUDIT_SNAPSHOT_ID_PARAM,
  RESOURCE_HUB_CONTROL_ID_PARAM,
  RESOURCE_HUB_RUN_ID_PARAM,
  RESOURCE_HUB_SECURITY_EVIDENCE_PATH_ID_PARAM,
} from "@/lib/infra-evidence/infra-evidence-hub-filter-url";
import {
  isInfraDiagramsFullMachineFallbackKey,
  isInfraDiagramsResourceGroupMode,
  isInfraDiagramsThematicPartitionKey,
} from "@/lib/infra-evidence/infra-evidence-diagrams-resource-group-view";

export const INFRA_DIAGRAMS_SNAPSHOT_ID_PARAM = "snapshotId";
export const INFRA_DIAGRAMS_CLOUD_RESOURCE_ID_PARAM = "cloudResourceId";
export const INFRA_DIAGRAMS_MERMAID_MODE_PARAM = "mermaidMode";
export const INFRA_DIAGRAMS_MERMAID_VIEW_PARAM = "mermaidView";
export const INFRA_DIAGRAMS_SEED_NODE_ID_PARAM = "seedNodeId";
export const INFRA_DIAGRAMS_PATH_FROM_PARAM = "pathFrom";
export const INFRA_DIAGRAMS_PATH_TO_PARAM = "pathTo";
export const INFRA_DIAGRAMS_INCLUDE_NEVER_SHOW_PARAM = "includeNeverShow";
export const INFRA_DIAGRAMS_HIDE_EXECUTIVE_TIERS_PARAM = "hideTiers";
export const INFRA_DIAGRAMS_SUBSCRIPTION_FILTER_PARAM = "diagramSubscription";
export const INFRA_DIAGRAMS_INCLUDE_PRIVATE_ENDPOINTS_PARAM = "includePrivateEndpoints";
export const INFRA_DIAGRAMS_INCLUDE_NETWORK_DETAILS_PARAM = "includeNetworkDetails";
export const INFRA_DIAGRAMS_INCLUDE_RECOVERY_SERVICES_PARAM = "includeRecoveryServices";
export const INFRA_DIAGRAMS_INCLUDE_CROSS_GROUP_FAN_OUT_PARAM = "includeCrossGroupFanOut";
export const INFRA_DIAGRAMS_INCLUDE_AVD_ASSETS_PARAM = "includeAvdAssets";
export const INFRA_DIAGRAMS_EVIDENCE_FAMILY_PARAM = "evidenceFamily";
export const INFRA_DIAGRAMS_INVENTORY_MATCH_OVERLAY_PARAM = "diagMatch";

/** @deprecated Legacy URL param; parsed as alias for {@link INFRA_DIAGRAMS_INCLUDE_NEVER_SHOW_PARAM}. */
export const INFRA_DIAGRAMS_SHOW_TRIVIAL_COMPONENTS_PARAM = "showTrivialComponents";

const EVIDENCE_FAMILY_VALUES = new Set([
  "all",
  "DeclaredMovement",
  "AuthorizedAccess",
  "StructuralNetworkPath",
  "AppSettingsHost",
  "InferredHostname",
  "HumanConfirmed",
  "ObservedRuntime",
]);

export const INFRA_DIAGRAMS_DEFAULT_MODE = "executive";

export const INFRA_DIAGRAMS_MODE_OPTIONS: readonly { readonly value: string; readonly label: string }[] = [
  { value: "executive", label: "Executive — summary nodes and always-show tiers" },
  { value: "full", label: "Full subscription — resources in this snapshot, with NICs and some network detail omitted" },
  { value: "architecture", label: "Architecture — compute, network, and storage in this snapshot" },
  // Storage and data-plane inventory boxes. Distinct from data-flow movement and the data-architecture catalog.
  { value: "data", label: "Data — accounts and stores" },
  { value: "dataFlow", label: "Data flow — what may connect" },
  { value: "dataArchitecture", label: "Data architecture — what stores what" },
  { value: "network", label: "Network — what can reach what" },
  { value: "security", label: "Security — network resources in this snapshot, including NSGs, firewalls, front doors, and application gateways" },
  { value: "identity", label: "Identity — who can act" },
  { value: "avd", label: "AVD — host pools and session hosts in this snapshot" },
  { value: "businessContinuity", label: "Business continuity — what can be restored" },
  { value: "resourceGroup", label: "One resource group" },
  { value: "selectedResources", label: "Resources you picked" },
  { value: "dependencyNeighborhood", label: "Neighbors of one resource" },
];

const ALLOWED_MODES = new Set(INFRA_DIAGRAMS_MODE_OPTIONS.map((option) => option.value));

/** Diagram type picker — resource group and selected-resource scopes use separate controls or entry points. */
export const INFRA_DIAGRAMS_DIAGRAM_TYPE_OPTIONS = INFRA_DIAGRAMS_MODE_OPTIONS.filter(
  (option) => option.value !== "resourceGroup" && option.value !== "selectedResources",
);

function resolveInfraDiagramsMermaidMode(raw: string): string {
  const trimmed = raw.trim();

  if (ALLOWED_MODES.has(trimmed)) {
    return trimmed;
  }

  const canonical = INFRA_DIAGRAMS_MODE_OPTIONS.find(
    (option) => option.value.toLowerCase() === trimmed.toLowerCase(),
  );

  return canonical?.value ?? "";
}

export function isInfraDiagramsMermaidModeSelected(mode: string | null | undefined): boolean {
  return parseInfraDiagramsMermaidModeFromSearch(mode).length > 0;
}

export function parseInfraDiagramsSnapshotIdFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return raw.trim();
}

/**
 * Honor a deep-linked snapshot only when it is in the loaded catalog.
 * Do not fall back to the first listed snapshot — the operator must choose one.
 */
export function resolveInfraDiagramsSelectedSnapshotId(
  urlSnapshotId: string,
  snapshots: readonly { readonly snapshotId: string }[],
): string {
  const trimmed = urlSnapshotId.trim();

  if (trimmed.length === 0) {
    return "";
  }

  if (!snapshots.some((snapshot) => snapshot.snapshotId === trimmed)) {
    return "";
  }

  return trimmed;
}

export function parseInfraDiagramsCloudResourceIdFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return raw.trim();
}

export function parseInfraDiagramsMermaidModeFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  const trimmed = raw.trim();

  if (trimmed.length === 0) {
    return "";
  }

  return resolveInfraDiagramsMermaidMode(trimmed);
}

export function parseInfraDiagramsMermaidViewFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return raw.trim();
}

export function parseInfraDiagramsSeedNodeIdFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return raw.trim();
}
export function resolveInfraDiagramsMermaidViewForMode(
  modeRaw: string | null | undefined,
  viewRaw: string | null | undefined,
): string {
  const view = parseInfraDiagramsMermaidViewFromSearch(viewRaw);

  if (view.length === 0) {
    return "";
  }

  const mode = parseInfraDiagramsMermaidModeFromSearch(modeRaw);

  if (isInfraDiagramsResourceGroupMode(mode)) {
    return view;
  }

  if (isInfraDiagramsThematicPartitionKey(view) || isInfraDiagramsFullMachineFallbackKey(view)) {
    return view;
  }

  return "";
}

export function resolveInfraDiagramsSeedNodeIdForMode(
  modeRaw: string | null | undefined,
  seedRaw: string | null | undefined,
): string {
  const seed = parseInfraDiagramsSeedNodeIdFromSearch(seedRaw);

  if (seed.length === 0) {
    return "";
  }

  const mode = parseInfraDiagramsMermaidModeFromSearch(modeRaw);

  if (mode === "dependencyNeighborhood") {
    return seed;
  }

  return "";
}

function parseTruthyDiagramSearchParam(raw: string | null | undefined): boolean {
  if (raw === null || raw === undefined) {
    return false;
  }

  const normalized = raw.trim().toLowerCase();

  return normalized === "1" || normalized === "true" || normalized === "yes";
}

export function parseInfraDiagramsHiddenExecutiveTierKeysFromSearchParam(
  raw: string | null | undefined,
): readonly string[] {
  return parseInfraDiagramsHiddenExecutiveTierKeysFromSearch(raw);
}

export function parseInfraDiagramsIncludeNeverShowFromSearch(
  includeNeverShowRaw: string | null | undefined,
  legacyShowTrivialRaw?: string | null | undefined,
): boolean {
  if (parseTruthyDiagramSearchParam(includeNeverShowRaw)) {
    return true;
  }

  return parseTruthyDiagramSearchParam(legacyShowTrivialRaw);
}

export function parseInfraDiagramsSubscriptionFilterFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return raw.trim();
}

export function parseInfraDiagramsIncludePrivateEndpointsFromSearch(raw: string | null | undefined): boolean {
  return parseTruthyDiagramSearchParam(raw);
}

export function parseInfraDiagramsIncludeNetworkDetailsFromSearch(raw: string | null | undefined): boolean {
  return parseTruthyDiagramSearchParam(raw);
}

export function parseInfraDiagramsIncludeRecoveryServicesFromSearch(raw: string | null | undefined): boolean {
  return parseTruthyDiagramSearchParam(raw);
}

export function parseInfraDiagramsIncludeCrossGroupFanOutFromSearch(raw: string | null | undefined): boolean {
  return parseTruthyDiagramSearchParam(raw);
}

export function parseInfraDiagramsIncludeAvdAssetsFromSearch(raw: string | null | undefined): boolean {
  return parseTruthyDiagramSearchParam(raw);
}

/** When set, forces inventory correspondence overlay on or off; omitted defers to mode defaults. */
export function parseInfraDiagramsInventoryMatchOverlayFromSearch(
  raw: string | null | undefined,
): boolean | null {
  if (raw === null || raw === undefined) {
    return null;
  }

  const normalized = raw.trim().toLowerCase();

  if (normalized.length === 0) {
    return null;
  }

  if (normalized === "0" || normalized === "false" || normalized === "no") {
    return false;
  }

  if (parseTruthyDiagramSearchParam(raw)) {
    return true;
  }

  return null;
}

function resolveInfraDiagramsEvidenceFamily(raw: string): string {
  if (raw.length === 0 || raw.toLowerCase() === "all") {
    return "all";
  }

  if (EVIDENCE_FAMILY_VALUES.has(raw)) {
    return raw;
  }

  const canonical = [...EVIDENCE_FAMILY_VALUES].find(
    (value) => value.toLowerCase() === raw.toLowerCase(),
  );

  return canonical ?? "all";
}

export function parseInfraDiagramsEvidenceFamilyFromSearch(raw: string | null | undefined): string {
  return resolveInfraDiagramsEvidenceFamily(raw?.trim() ?? "");
}

/** @deprecated Use {@link parseInfraDiagramsIncludeNeverShowFromSearch}. */
export function parseInfraDiagramsShowTrivialComponentsFromSearch(raw: string | null | undefined): boolean {
  return parseInfraDiagramsIncludeNeverShowFromSearch(raw);
}

export type InfraDiagramsWorkbenchContext = {
  readonly snapshotId?: string | null;
  readonly cloudResourceId?: string | null;
  readonly mermaidMode?: string | null;
  readonly mermaidView?: string | null;
  readonly seedNodeId?: string | null;
  readonly includeNeverShow?: boolean | null;
  readonly hiddenExecutiveTierKeys?: readonly string[] | null;
  readonly subscriptionFilter?: string | null;
  readonly includePrivateEndpoints?: boolean | null;
  readonly includeNetworkDetails?: boolean | null;
  readonly includeRecoveryServices?: boolean | null;
  readonly includeCrossGroupFanOut?: boolean | null;
  readonly includeAvdAssets?: boolean | null;
  readonly evidenceFamily?: string | null;
  readonly runId?: string | null;
  readonly assessmentId?: string | null;
  readonly auditEvidenceSnapshotId?: string | null;
  readonly controlId?: string | null;
  readonly securityEvidencePathId?: string | null;
  readonly inventoryMatchOverlay?: boolean | null;
};

export function buildDiagramsWorkbenchHref(context: InfraDiagramsWorkbenchContext = {}): string {
  return infraDiagramsFilterHrefFromSearch("", {
    snapshotId: context.snapshotId ?? undefined,
    cloudResourceId: context.cloudResourceId ?? undefined,
    mermaidMode: context.mermaidMode ?? undefined,
    mermaidView: context.mermaidView ?? undefined,
    seedNodeId: context.seedNodeId ?? undefined,
    includeNeverShow: context.includeNeverShow ?? undefined,
    hiddenExecutiveTierKeys: context.hiddenExecutiveTierKeys ?? undefined,
    subscriptionFilter: context.subscriptionFilter ?? undefined,
    includePrivateEndpoints: context.includePrivateEndpoints ?? undefined,
    includeNetworkDetails: context.includeNetworkDetails ?? undefined,
    includeRecoveryServices: context.includeRecoveryServices ?? undefined,
    includeCrossGroupFanOut: context.includeCrossGroupFanOut ?? undefined,
    includeAvdAssets: context.includeAvdAssets ?? undefined,
    evidenceFamily: context.evidenceFamily ?? undefined,
    runId: context.runId ?? undefined,
    assessmentId: context.assessmentId ?? undefined,
    auditEvidenceSnapshotId: context.auditEvidenceSnapshotId ?? undefined,
    controlId: context.controlId ?? undefined,
    securityEvidencePathId: context.securityEvidencePathId ?? undefined,
    inventoryMatchOverlay: context.inventoryMatchOverlay ?? undefined,
  });
}

export function infraDiagramsFilterHrefFromSearch(
  currentSearch: string,
  patch: {
    readonly snapshotId?: string;
    readonly cloudResourceId?: string;
    readonly mermaidMode?: string;
    readonly mermaidView?: string;
    readonly seedNodeId?: string;
    readonly pathFrom?: string;
    readonly pathTo?: string;
    readonly includeNeverShow?: boolean;
    readonly hiddenExecutiveTierKeys?: readonly string[];
    readonly subscriptionFilter?: string;
    readonly includePrivateEndpoints?: boolean;
    readonly includeNetworkDetails?: boolean;
    readonly includeRecoveryServices?: boolean;
    readonly includeCrossGroupFanOut?: boolean;
    readonly includeAvdAssets?: boolean;
    readonly evidenceFamily?: string;
    readonly runId?: string;
    readonly assessmentId?: string;
    readonly auditEvidenceSnapshotId?: string;
    readonly controlId?: string;
    readonly securityEvidencePathId?: string;
    readonly inventoryMatchOverlay?: boolean | null;
  },
  pathname: string = GOVERNANCE_INFRASTRUCTURE_DIAGRAMS_PATH,
): string {
  const params = new URLSearchParams(currentSearch);
  const currentSeed = params.get(INFRA_DIAGRAMS_SEED_NODE_ID_PARAM);
  const changesSnapshot = patch.snapshotId !== undefined
    && patch.snapshotId.trim() !== (params.get(INFRA_DIAGRAMS_SNAPSHOT_ID_PARAM) ?? "").trim();
  const changesRun = patch.runId !== undefined
    && patch.runId.trim() !== (params.get(RESOURCE_HUB_RUN_ID_PARAM) ?? "").trim();
  applyOperatorUrlSelectionSwitch(params, { kind: "infra-resource-hub-run-scope" });

  // The diagrams workbench owns this key as a snapshot-scoped neighborhood seed.
  if (currentSeed !== null && patch.seedNodeId === undefined && !changesSnapshot && !changesRun) {
    params.set(INFRA_DIAGRAMS_SEED_NODE_ID_PARAM, currentSeed);
  }

  if (patch.snapshotId !== undefined) {
    const trimmed = patch.snapshotId.trim();

    if (trimmed.length === 0) {
      params.delete(INFRA_DIAGRAMS_SNAPSHOT_ID_PARAM);
    } else {
      params.set(INFRA_DIAGRAMS_SNAPSHOT_ID_PARAM, trimmed);
    }
  }

  if (patch.cloudResourceId !== undefined) {
    const trimmed = patch.cloudResourceId.trim();

    if (trimmed.length === 0) {
      params.delete(INFRA_DIAGRAMS_CLOUD_RESOURCE_ID_PARAM);
    } else {
      params.set(INFRA_DIAGRAMS_CLOUD_RESOURCE_ID_PARAM, trimmed);
    }
  }

  if (patch.mermaidMode !== undefined) {
    const previousMode = resolveInfraDiagramsMermaidMode(params.get(INFRA_DIAGRAMS_MERMAID_MODE_PARAM) ?? "");
    const trimmedMode = patch.mermaidMode.trim();
    let nextMode = "";

    if (trimmedMode.length === 0) {
      params.delete(INFRA_DIAGRAMS_MERMAID_MODE_PARAM);
    } else {
      const resolved = resolveInfraDiagramsMermaidMode(trimmedMode);
      nextMode = resolved;

      if (resolved.length === 0) {
        params.delete(INFRA_DIAGRAMS_MERMAID_MODE_PARAM);
      } else {
        params.set(INFRA_DIAGRAMS_MERMAID_MODE_PARAM, resolved);
      }
    }

    if (patch.mermaidView === undefined && previousMode === "resourceGroup" && nextMode !== "resourceGroup") {
      params.delete(INFRA_DIAGRAMS_MERMAID_VIEW_PARAM);
    }

    if (
      patch.seedNodeId === undefined
      && previousMode === "dependencyNeighborhood"
      && nextMode !== "dependencyNeighborhood"
    ) {
      params.delete(INFRA_DIAGRAMS_SEED_NODE_ID_PARAM);
    }
  }

  if (patch.mermaidView !== undefined) {
    const trimmed = patch.mermaidView.trim();

    if (trimmed.length === 0) {
      params.delete(INFRA_DIAGRAMS_MERMAID_VIEW_PARAM);
    } else {
      params.set(INFRA_DIAGRAMS_MERMAID_VIEW_PARAM, trimmed);
    }
  }

  if (patch.seedNodeId !== undefined) {
    const trimmed = patch.seedNodeId.trim();

    if (trimmed.length === 0) {
      params.delete(INFRA_DIAGRAMS_SEED_NODE_ID_PARAM);
    } else {
      params.set(INFRA_DIAGRAMS_SEED_NODE_ID_PARAM, trimmed);
    }
  }

  if (patch.pathFrom !== undefined) {
    const trimmed = patch.pathFrom.trim();

    if (trimmed.length === 0) {
      params.delete(INFRA_DIAGRAMS_PATH_FROM_PARAM);
    } else {
      params.set(INFRA_DIAGRAMS_PATH_FROM_PARAM, trimmed);
    }
  }

  if (patch.pathTo !== undefined) {
    const trimmed = patch.pathTo.trim();

    if (trimmed.length === 0) {
      params.delete(INFRA_DIAGRAMS_PATH_TO_PARAM);
    } else {
      params.set(INFRA_DIAGRAMS_PATH_TO_PARAM, trimmed);
    }
  }

  if (patch.includeNeverShow !== undefined) {
    params.delete(INFRA_DIAGRAMS_SHOW_TRIVIAL_COMPONENTS_PARAM);

    if (patch.includeNeverShow) {
      params.set(INFRA_DIAGRAMS_INCLUDE_NEVER_SHOW_PARAM, "1");
    } else {
      params.delete(INFRA_DIAGRAMS_INCLUDE_NEVER_SHOW_PARAM);
    }
  }

  if (patch.hiddenExecutiveTierKeys !== undefined) {
    const formatted = formatInfraDiagramsHiddenExecutiveTierKeysForSearch(patch.hiddenExecutiveTierKeys);

    if (formatted.length === 0) {
      params.delete(INFRA_DIAGRAMS_HIDE_EXECUTIVE_TIERS_PARAM);
    } else {
      params.set(INFRA_DIAGRAMS_HIDE_EXECUTIVE_TIERS_PARAM, formatted);
    }
  }

  if (patch.subscriptionFilter !== undefined) {
    const trimmed = patch.subscriptionFilter.trim();

    if (trimmed.length === 0) {
      params.delete(INFRA_DIAGRAMS_SUBSCRIPTION_FILTER_PARAM);
    } else {
      params.set(INFRA_DIAGRAMS_SUBSCRIPTION_FILTER_PARAM, trimmed);
    }
  }

  if (patch.includePrivateEndpoints !== undefined) {
    if (patch.includePrivateEndpoints) {
      params.set(INFRA_DIAGRAMS_INCLUDE_PRIVATE_ENDPOINTS_PARAM, "1");
    } else {
      params.delete(INFRA_DIAGRAMS_INCLUDE_PRIVATE_ENDPOINTS_PARAM);
    }
  }

  if (patch.includeNetworkDetails !== undefined) {
    if (patch.includeNetworkDetails) {
      params.set(INFRA_DIAGRAMS_INCLUDE_NETWORK_DETAILS_PARAM, "1");
    } else {
      params.delete(INFRA_DIAGRAMS_INCLUDE_NETWORK_DETAILS_PARAM);
    }
  }

  if (patch.includeRecoveryServices !== undefined) {
    if (patch.includeRecoveryServices) {
      params.set(INFRA_DIAGRAMS_INCLUDE_RECOVERY_SERVICES_PARAM, "1");
    } else {
      params.delete(INFRA_DIAGRAMS_INCLUDE_RECOVERY_SERVICES_PARAM);
    }
  }

  if (patch.includeCrossGroupFanOut !== undefined) {
    if (patch.includeCrossGroupFanOut) {
      params.set(INFRA_DIAGRAMS_INCLUDE_CROSS_GROUP_FAN_OUT_PARAM, "1");
    } else {
      params.delete(INFRA_DIAGRAMS_INCLUDE_CROSS_GROUP_FAN_OUT_PARAM);
    }
  }

  if (patch.includeAvdAssets !== undefined) {
    if (patch.includeAvdAssets) {
      params.set(INFRA_DIAGRAMS_INCLUDE_AVD_ASSETS_PARAM, "1");
    } else {
      params.delete(INFRA_DIAGRAMS_INCLUDE_AVD_ASSETS_PARAM);
    }
  }

  if (patch.evidenceFamily !== undefined) {
    const resolved = resolveInfraDiagramsEvidenceFamily(patch.evidenceFamily.trim());

    if (resolved === "all") {
      params.delete(INFRA_DIAGRAMS_EVIDENCE_FAMILY_PARAM);
    } else {
      params.set(INFRA_DIAGRAMS_EVIDENCE_FAMILY_PARAM, resolved);
    }
  }

  if (patch.runId !== undefined) {
    const trimmed = patch.runId.trim();

    if (trimmed.length === 0) {
      params.delete(RESOURCE_HUB_RUN_ID_PARAM);
    } else {
      params.set(RESOURCE_HUB_RUN_ID_PARAM, trimmed);
    }
  }

  if (patch.assessmentId !== undefined) {
    const trimmed = patch.assessmentId.trim();

    if (trimmed.length === 0) {
      params.delete(RESOURCE_HUB_ASSESSMENT_ID_PARAM);
    } else {
      params.set(RESOURCE_HUB_ASSESSMENT_ID_PARAM, trimmed);
    }
  }

  if (patch.auditEvidenceSnapshotId !== undefined) {
    const trimmed = patch.auditEvidenceSnapshotId.trim();

    if (trimmed.length === 0) {
      params.delete(RESOURCE_HUB_AUDIT_SNAPSHOT_ID_PARAM);
    } else {
      params.set(RESOURCE_HUB_AUDIT_SNAPSHOT_ID_PARAM, trimmed);
    }
  }

  if (patch.controlId !== undefined) {
    const trimmed = patch.controlId.trim();

    if (trimmed.length === 0) {
      params.delete(RESOURCE_HUB_CONTROL_ID_PARAM);
    } else {
      params.set(RESOURCE_HUB_CONTROL_ID_PARAM, trimmed);
    }
  }

  if (patch.securityEvidencePathId !== undefined) {
    const trimmed = patch.securityEvidencePathId.trim();

    if (trimmed.length === 0) {
      params.delete(RESOURCE_HUB_SECURITY_EVIDENCE_PATH_ID_PARAM);
    } else {
      params.set(RESOURCE_HUB_SECURITY_EVIDENCE_PATH_ID_PARAM, trimmed);
    }
  }

  if (patch.inventoryMatchOverlay !== undefined) {
    if (patch.inventoryMatchOverlay === null) {
      params.delete(INFRA_DIAGRAMS_INVENTORY_MATCH_OVERLAY_PARAM);
    } else if (patch.inventoryMatchOverlay) {
      params.set(INFRA_DIAGRAMS_INVENTORY_MATCH_OVERLAY_PARAM, "1");
    } else {
      params.set(INFRA_DIAGRAMS_INVENTORY_MATCH_OVERLAY_PARAM, "0");
    }
  }

  const nextQuery = params.toString();

  return nextQuery.length === 0 ? pathname : `${pathname}?${nextQuery}`;
}










