import {
  GOVERNANCE_INFRASTRUCTURE_ASK_PATH,
  GOVERNANCE_INFRASTRUCTURE_RESOURCES_PATH,
} from "@/lib/governance/governance-infrastructure-route-paths";
import {
  infrastructureResourceHubPathForProductLine,
  infrastructureResourcesPathForProductLine,
} from "@/lib/product-line/securenow-infrastructure-resources-route";
import { resolveProductLineId } from "@/lib/product-line/resolve-product-line-id";
import type { ResourceHubTab } from "@/lib/infra-evidence/infra-evidence-hub-types";
import type { CloudResourceExplorerWorkQueue } from "@/lib/infra-evidence/infra-evidence-explorer-work-queue";
import { resolveResourceHubTabFromExplorerWorkQueue } from "@/lib/infra-evidence/infra-evidence-explorer-work-queue";
import { GOVERNANCE_INFRASTRUCTURE_RESOURCES_FILTER_MAX_LENGTH } from "@/lib/governance/governance-infrastructure-copy";
import type { CloudResourceExplorerWorkCountKind } from "@/lib/infra-evidence/infra-evidence-explorer-work-counts";
import { formatResourceHubTabViewLabel } from "@/lib/infra-evidence/infra-evidence-hub-tab-labels";
import { applyOperatorUrlSelectionSwitch } from "@/lib/operator/operator-url-selection-switch";
import { graphemePrefix } from "@/lib/unicode-text-boundaries";

export const RESOURCE_EXPLORER_NAME_PREFIX_PARAM = "namePrefix";
export const RESOURCE_EXPLORER_RESOURCE_TYPE_PARAM = "resourceType";
export const RESOURCE_EXPLORER_RESOURCE_GROUP_PARAM = "resourceGroup";
export const RESOURCE_EXPLORER_CLOUD_RESOURCE_ID_PARAM = "cloudResourceId";
export const RESOURCE_EXPLORER_WORK_QUEUE_PARAM = "workQueue";

export const RESOURCE_HUB_TAB_PARAM = "tab";
export const RESOURCE_HUB_RUN_ID_PARAM = "runId";
export const RESOURCE_HUB_SNAPSHOT_ID_PARAM = "snapshotId";

/** Explorer forwards the same snapshot param name as the resource hub. */
export const RESOURCE_EXPLORER_SNAPSHOT_ID_PARAM = RESOURCE_HUB_SNAPSHOT_ID_PARAM;
export const RESOURCE_HUB_ASSESSMENT_ID_PARAM = "assessmentId";
export const RESOURCE_HUB_AUDIT_SNAPSHOT_ID_PARAM = "auditEvidenceSnapshotId";
export const RESOURCE_HUB_CONTROL_ID_PARAM = "controlId";
export const RESOURCE_HUB_DIFF_ID_PARAM = "diffId";
export const RESOURCE_HUB_FINDING_ID_PARAM = "findingId";
export const RESOURCE_HUB_INSTANCE_ID_PARAM = "instanceId";
export const RESOURCE_HUB_CORRESPONDENCE_ID_PARAM = "correspondenceId";
export const RESOURCE_HUB_SEED_NODE_ID_PARAM = "seedNodeId";
export const RESOURCE_HUB_SECURITY_EVIDENCE_PATH_ID_PARAM = "securityEvidencePathId";


const ALLOWED_TABS: ReadonlySet<ResourceHubTab> = new Set([
  "overview",
  "drift",
  "diagram",
  "terraform",
  "findings",
  "remediation",
  "audit",
]);

function clampResourceExplorerTopFilterValue(raw: string): string {
  return graphemePrefix(raw.trim(), GOVERNANCE_INFRASTRUCTURE_RESOURCES_FILTER_MAX_LENGTH);
}

export function parseResourceExplorerNamePrefixFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return clampResourceExplorerTopFilterValue(raw);
}

export function parseResourceExplorerResourceTypeFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return clampResourceExplorerTopFilterValue(raw);
}

export function parseResourceExplorerResourceGroupFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return raw.trim();
}

export function parseResourceExplorerCloudResourceIdFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return raw.trim();
}

export function parseResourceHubTabFromSearch(raw: string | null | undefined): ResourceHubTab {
  if (raw === null || raw === undefined) {
    return "overview";
  }

  const trimmed = raw.trim() as ResourceHubTab;

  if (ALLOWED_TABS.has(trimmed)) {
    return trimmed;
  }

  return "overview";
}

/** Resolve the active hub tab when bookmarks repeat `tab`; duplicate keys use the last value. */
export function readResourceHubTabFromSearchParams(
  params: Pick<URLSearchParams, "getAll">,
): ResourceHubTab {
  const tabParams = params.getAll(RESOURCE_HUB_TAB_PARAM);

  if (tabParams.length === 0) {
    return parseResourceHubTabFromSearch(null);
  }

  return parseResourceHubTabFromSearch(tabParams[tabParams.length - 1]);
}

export function parseResourceHubQueryValueFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return raw.trim();
}

const ASK_HUB_TAB_ORIGIN_VALUES: ReadonlySet<ResourceHubTab> = new Set([
  "drift",
  "diagram",
  "terraform",
  "findings",
  "remediation",
]);

export function parseAskHubTabOriginFromSearch(raw: string | null | undefined): ResourceHubTab | undefined {
  const trimmed = parseResourceHubQueryValueFromSearch(raw);

  if (trimmed.length === 0) {
    return undefined;
  }

  if (!ASK_HUB_TAB_ORIGIN_VALUES.has(trimmed as ResourceHubTab)) {
    return undefined;
  }

  return trimmed as ResourceHubTab;
}

export function buildInfrastructureAskHref(context: {
  readonly cloudResourceId?: string;
  readonly snapshotId?: string;
  readonly diffId?: string;
  readonly findingId?: string;
  readonly instanceId?: string;
  readonly correspondenceId?: string;
  readonly runId?: string;
  readonly assessmentId?: string;
  readonly auditEvidenceSnapshotId?: string;
  readonly controlId?: string;
  readonly workQueue?: CloudResourceExplorerWorkQueue;
  readonly securityEvidencePathId?: string;
  readonly seedNodeId?: string;
  /** Hub tab the user opened Ask from (workbench-origin back link when audit scope is also present). */
  readonly hubTab?: ResourceHubTab;
}): string {
  const params = new URLSearchParams();

  if (context.cloudResourceId != null && context.cloudResourceId.trim().length > 0) {
    params.set(RESOURCE_EXPLORER_CLOUD_RESOURCE_ID_PARAM, context.cloudResourceId.trim());
  }

  if (context.snapshotId != null && context.snapshotId.trim().length > 0) {
    params.set(RESOURCE_HUB_SNAPSHOT_ID_PARAM, context.snapshotId.trim());
  }

  if (context.diffId != null && context.diffId.trim().length > 0) {
    params.set(RESOURCE_HUB_DIFF_ID_PARAM, context.diffId.trim());
  }

  if (context.findingId != null && context.findingId.trim().length > 0) {
    params.set(RESOURCE_HUB_FINDING_ID_PARAM, context.findingId.trim());
  }

  if (context.instanceId != null && context.instanceId.trim().length > 0) {
    params.set(RESOURCE_HUB_INSTANCE_ID_PARAM, context.instanceId.trim());
  }

  if (context.correspondenceId != null && context.correspondenceId.trim().length > 0) {
    params.set(RESOURCE_HUB_CORRESPONDENCE_ID_PARAM, context.correspondenceId.trim());
  }

  if (context.runId != null && context.runId.trim().length > 0) {
    params.set(RESOURCE_HUB_RUN_ID_PARAM, context.runId.trim());
  }

  if (context.assessmentId != null && context.assessmentId.trim().length > 0) {
    params.set(RESOURCE_HUB_ASSESSMENT_ID_PARAM, context.assessmentId.trim());
  }

  if (context.auditEvidenceSnapshotId != null && context.auditEvidenceSnapshotId.trim().length > 0) {
    params.set(RESOURCE_HUB_AUDIT_SNAPSHOT_ID_PARAM, context.auditEvidenceSnapshotId.trim());
  }

  if (context.controlId != null && context.controlId.trim().length > 0) {
    params.set(RESOURCE_HUB_CONTROL_ID_PARAM, context.controlId.trim());
  }

  if (context.workQueue != null && context.workQueue !== "all") {
    params.set(RESOURCE_EXPLORER_WORK_QUEUE_PARAM, context.workQueue);
  }

  if (context.securityEvidencePathId != null && context.securityEvidencePathId.trim().length > 0) {
    params.set(RESOURCE_HUB_SECURITY_EVIDENCE_PATH_ID_PARAM, context.securityEvidencePathId.trim());
  }

  if (context.seedNodeId != null && context.seedNodeId.trim().length > 0) {
    params.set(RESOURCE_HUB_SEED_NODE_ID_PARAM, context.seedNodeId.trim());
  }

  if (context.hubTab != null && ASK_HUB_TAB_ORIGIN_VALUES.has(context.hubTab)) {
    params.set(RESOURCE_HUB_TAB_PARAM, context.hubTab);
  }

  const query = params.toString();

  return query.length === 0
    ? GOVERNANCE_INFRASTRUCTURE_ASK_PATH
    : `${GOVERNANCE_INFRASTRUCTURE_ASK_PATH}?${query}`;
}

export function resolveResourceHubWorkbenchTabFromAskScope(context: {
  readonly hubTab?: string;
  readonly findingId?: string;
  readonly instanceId?: string;
  readonly diffId?: string;
  readonly correspondenceId?: string;
}): ResourceHubTab | undefined {
  if (context.findingId != null && context.findingId.trim().length > 0) {
    return "findings";
  }

  if (context.instanceId != null && context.instanceId.trim().length > 0) {
    return "remediation";
  }

  if (context.correspondenceId != null && context.correspondenceId.trim().length > 0) {
    return "diagram";
  }

  if (context.diffId != null && context.diffId.trim().length > 0) {
    return "drift";
  }

  const hubTabOrigin = parseAskHubTabOriginFromSearch(context.hubTab ?? null);

  if (hubTabOrigin != null) {
    return hubTabOrigin;
  }

  return undefined;
}

export function resolveResourceHubTabFromAskScope(context: {
  readonly hubTab?: string;
  readonly findingId?: string;
  readonly instanceId?: string;
  readonly diffId?: string;
  readonly assessmentId?: string;
  readonly auditEvidenceSnapshotId?: string;
  readonly controlId?: string;
  readonly correspondenceId?: string;
}): ResourceHubTab | undefined {
  const workbenchTab = resolveResourceHubWorkbenchTabFromAskScope(context);

  if (workbenchTab != null) {
    return workbenchTab;
  }

  if (
    context.assessmentId != null
    && context.assessmentId.trim().length > 0
    && context.auditEvidenceSnapshotId != null
    && context.auditEvidenceSnapshotId.trim().length > 0
    && context.controlId != null
    && context.controlId.trim().length > 0
  ) {
    return "audit";
  }

  return undefined;
}

export function formatResourceHubTabViewLabelFromAskScope(
  tab: ResourceHubTab | undefined,
): string | null {
  if (tab == null || tab === "overview") {
    return null;
  }

  return formatResourceHubTabViewLabel(tab);
}

export type InfrastructureAskAuditContext = {
  readonly assessmentId?: string;
  readonly auditEvidenceSnapshotId?: string;
  readonly controlId?: string;
};

export function toWorkbenchLinkAuditContext(
  auditContext: InfrastructureAskAuditContext,
): InfrastructureAskAuditContext | undefined {
  const assessmentId = auditContext.assessmentId?.trim() ?? "";
  const auditEvidenceSnapshotId = auditContext.auditEvidenceSnapshotId?.trim() ?? "";
  const controlId = auditContext.controlId?.trim() ?? "";

  if (assessmentId.length === 0 || auditEvidenceSnapshotId.length === 0 || controlId.length === 0) {
    return undefined;
  }

  return {
    assessmentId,
    auditEvidenceSnapshotId,
    controlId,
  };
}

export function resolveInfrastructureAskAuditContext(
  urlContext: {
    readonly assessmentId: string;
    readonly auditEvidenceSnapshotId: string;
    readonly controlId: string;
  },
  payloadContext?: InfrastructureAskAuditContext | null,
): InfrastructureAskAuditContext {
  const assessmentId = urlContext.assessmentId.length > 0
    ? urlContext.assessmentId
    : payloadContext?.assessmentId?.trim() ?? "";
  const auditEvidenceSnapshotId = urlContext.auditEvidenceSnapshotId.length > 0
    ? urlContext.auditEvidenceSnapshotId
    : payloadContext?.auditEvidenceSnapshotId?.trim() ?? "";
  const controlId = urlContext.controlId.length > 0
    ? urlContext.controlId
    : payloadContext?.controlId?.trim() ?? "";

  if (assessmentId.length === 0 || auditEvidenceSnapshotId.length === 0 || controlId.length === 0) {
    return {};
  }

  return {
    assessmentId,
    auditEvidenceSnapshotId,
    controlId,
  };
}

export function resourceExplorerFilterHrefFromSearch(
  currentSearch: string,
  patch: {
    readonly namePrefix?: string;
    readonly resourceType?: string;
    readonly resourceGroup?: string;
    readonly cloudResourceId?: string;
    readonly workQueue?: CloudResourceExplorerWorkQueue;
    readonly snapshotId?: string;
    readonly securityEvidencePathId?: string;
  },
  pathname: string = infrastructureResourcesPathForProductLine(resolveProductLineId()),
): string {
  const params = new URLSearchParams(currentSearch);

  if (patch.namePrefix !== undefined) {
    const trimmed = clampResourceExplorerTopFilterValue(patch.namePrefix);

    if (trimmed.length === 0) {
      params.delete(RESOURCE_EXPLORER_NAME_PREFIX_PARAM);
    } else {
      params.set(RESOURCE_EXPLORER_NAME_PREFIX_PARAM, trimmed);
    }
  }

  if (patch.resourceType !== undefined) {
    const trimmed = clampResourceExplorerTopFilterValue(patch.resourceType);

    if (trimmed.length === 0) {
      params.delete(RESOURCE_EXPLORER_RESOURCE_TYPE_PARAM);
    } else {
      params.set(RESOURCE_EXPLORER_RESOURCE_TYPE_PARAM, trimmed);
    }
  }

  if (patch.resourceGroup !== undefined) {
    const trimmed = patch.resourceGroup.trim();

    if (trimmed.length === 0) {
      params.delete(RESOURCE_EXPLORER_RESOURCE_GROUP_PARAM);
    } else {
      params.set(RESOURCE_EXPLORER_RESOURCE_GROUP_PARAM, trimmed);
    }
  }

  if (patch.cloudResourceId !== undefined) {
    const trimmed = patch.cloudResourceId.trim();

    if (trimmed.length === 0) {
      params.delete(RESOURCE_EXPLORER_CLOUD_RESOURCE_ID_PARAM);
    } else {
      params.set(RESOURCE_EXPLORER_CLOUD_RESOURCE_ID_PARAM, trimmed);
    }
  }

  if (patch.workQueue !== undefined) {
    if (patch.workQueue === "all") {
      params.delete(RESOURCE_EXPLORER_WORK_QUEUE_PARAM);
    } else {
      params.set(RESOURCE_EXPLORER_WORK_QUEUE_PARAM, patch.workQueue);
    }
  }

  if (patch.snapshotId !== undefined) {
    const trimmed = patch.snapshotId.trim();

    if (trimmed.length === 0) {
      params.delete(RESOURCE_EXPLORER_SNAPSHOT_ID_PARAM);
    } else {
      params.set(RESOURCE_EXPLORER_SNAPSHOT_ID_PARAM, trimmed);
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

  const nextQuery = params.toString();

  return nextQuery.length === 0 ? pathname : `${pathname}?${nextQuery}`;
}

export function resourceHubFilterHrefFromSearch(
  cloudResourceId: string,
  currentSearch: string,
  patch: {
    readonly tab?: ResourceHubTab;
    readonly runId?: string;
    readonly snapshotId?: string;
    readonly workQueue?: CloudResourceExplorerWorkQueue;
    readonly assessmentId?: string;
    readonly auditEvidenceSnapshotId?: string;
    readonly controlId?: string;
    readonly securityEvidencePathId?: string;
  },
): string {
  const params = new URLSearchParams(currentSearch);
  const pathname = infrastructureResourceHubPathForProductLine(resolveProductLineId(), cloudResourceId);

  if (patch.tab !== undefined) {
    if (patch.tab === "overview") {
      params.delete(RESOURCE_HUB_TAB_PARAM);
    } else {
      params.set(RESOURCE_HUB_TAB_PARAM, patch.tab);
    }
  }

  if (patch.runId !== undefined) {
    const trimmed = patch.runId.trim();

    applyOperatorUrlSelectionSwitch(params, { kind: "infra-resource-hub-run-scope" });

    if (trimmed.length === 0) {
      params.delete(RESOURCE_HUB_RUN_ID_PARAM);
    } else {
      params.set(RESOURCE_HUB_RUN_ID_PARAM, trimmed);
    }
  }

  if (patch.snapshotId !== undefined) {
    const trimmed = patch.snapshotId.trim();

    if (trimmed.length === 0) {
      params.delete(RESOURCE_HUB_SNAPSHOT_ID_PARAM);
    } else {
      params.set(RESOURCE_HUB_SNAPSHOT_ID_PARAM, trimmed);
    }
  }

  if (patch.workQueue !== undefined) {
    if (patch.workQueue === "all") {
      params.delete(RESOURCE_EXPLORER_WORK_QUEUE_PARAM);
    } else {
      params.set(RESOURCE_EXPLORER_WORK_QUEUE_PARAM, patch.workQueue);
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

  const nextQuery = params.toString();

  return nextQuery.length === 0 ? pathname : `${pathname}?${nextQuery}`;
}

export function buildResourceHubAuditLineageHref(
  cloudResourceId: string,
  context: {
    readonly assessmentId: string;
    readonly auditEvidenceSnapshotId: string;
    readonly controlId: string;
    readonly snapshotId?: string;
  },
): string {
  const trimmedCloudResourceId = cloudResourceId.trim();
  const trimmedSnapshotId = context.snapshotId?.trim() ?? "";

  return resourceHubFilterHrefFromSearch(trimmedCloudResourceId, "", {
    tab: "audit",
    snapshotId: trimmedSnapshotId.length > 0 ? trimmedSnapshotId : undefined,
    assessmentId: context.assessmentId,
    auditEvidenceSnapshotId: context.auditEvidenceSnapshotId,
    controlId: context.controlId,
  });
}

export function buildResourceHubExplorerHref(
  cloudResourceId: string,
  workQueue: CloudResourceExplorerWorkQueue = "all",
  snapshotId?: string | null,
  securityEvidencePathId?: string | null,
): string {
  const tab = resolveResourceHubTabFromExplorerWorkQueue(workQueue);
  const trimmedSnapshotId = snapshotId?.trim() ?? "";
  const trimmedPathId = securityEvidencePathId?.trim() ?? "";

  return resourceHubFilterHrefFromSearch(cloudResourceId, "", {
    ...(tab != null ? { tab } : {}),
    snapshotId: trimmedSnapshotId.length > 0 ? trimmedSnapshotId : undefined,
    workQueue: workQueue !== "all" ? workQueue : undefined,
    securityEvidencePathId: trimmedPathId.length > 0 ? trimmedPathId : undefined,
  });
}

export function buildResourceHubOverviewHref(
  cloudResourceId: string,
  context?: {
    readonly snapshotId?: string | null;
    readonly runId?: string | null;
    readonly workQueue?: CloudResourceExplorerWorkQueue;
    readonly assessmentId?: string | null;
    readonly auditEvidenceSnapshotId?: string | null;
    readonly controlId?: string | null;
  },
): string {
  const trimmedSnapshotId = context?.snapshotId?.trim() ?? "";
  const trimmedRunId = context?.runId?.trim() ?? "";

  return resourceHubFilterHrefFromSearch(cloudResourceId.trim(), "", {
    tab: "overview",
    snapshotId: trimmedSnapshotId.length > 0 ? trimmedSnapshotId : undefined,
    runId: trimmedRunId.length > 0 ? trimmedRunId : undefined,
    workQueue: context?.workQueue != null && context.workQueue !== "all" ? context.workQueue : undefined,
    assessmentId: context?.assessmentId?.trim().length ? context.assessmentId?.trim() : undefined,
    auditEvidenceSnapshotId: context?.auditEvidenceSnapshotId?.trim().length
      ? context.auditEvidenceSnapshotId?.trim()
      : undefined,
    controlId: context?.controlId?.trim().length ? context?.controlId?.trim() : undefined,
  });
}

export function buildResourceHubWorkCountHref(
  cloudResourceId: string,
  kind: CloudResourceExplorerWorkCountKind,
  snapshotId?: string | null,
): string {
  const trimmedSnapshotId = snapshotId?.trim() ?? "";

  return resourceHubFilterHrefFromSearch(cloudResourceId, "", {
    tab: kind,
    snapshotId: trimmedSnapshotId.length > 0 ? trimmedSnapshotId : undefined,
  });
}

export function buildResourceExplorerWorkCountHref(
  cloudResourceId: string,
  kind: CloudResourceExplorerWorkCountKind,
  workQueue: CloudResourceExplorerWorkQueue = "all",
  snapshotId?: string | null,
): string {
  const queueTab = resolveResourceHubTabFromExplorerWorkQueue(workQueue);

  if (queueTab != null && queueTab === kind) {
    return buildInfrastructureAskHref({
      cloudResourceId,
      workQueue,
      snapshotId: snapshotId?.trim().length ? snapshotId.trim() : undefined,
      hubTab: queueTab,
    });
  }

  return buildResourceHubWorkCountHref(cloudResourceId, kind, snapshotId);
}
