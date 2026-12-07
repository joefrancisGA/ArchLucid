import {
  buildDriftSnapshotsTableFilterPatch,
  driftSnapshotsTableFilterSearchParams,
  parseDriftSnapshotsTableFilterState,
  type DriftSnapshotsTableFilterState,
} from "@/lib/infra-evidence/infra-evidence-drift-snapshots-table-filter";
import {
  buildDriftTableFilterPatch,
  driftTableFilterSearchParams,
  parseDriftTableFilterState,
  type DriftTableFilterState,
} from "@/lib/infra-evidence/infra-evidence-drift-table-filter";
import {
  buildDriftWorkbenchHref,
  DRIFT_WORKBENCH_CHANGE_ID_PARAM,
  DRIFT_WORKBENCH_CLOUD_RESOURCE_ID_PARAM,
  DRIFT_WORKBENCH_DIFF_ID_PARAM,
  DRIFT_WORKBENCH_RUN_ID_PARAM,
  DRIFT_WORKBENCH_SNAPSHOT_ID_PARAM,
  parseInfraEvidenceWorkbenchQueryValue,
  type InfraEvidenceWorkbenchContext,
} from "@/lib/infra-evidence/infra-evidence-workbench-url";
import {
  RESOURCE_HUB_ASSESSMENT_ID_PARAM,
  RESOURCE_HUB_AUDIT_SNAPSHOT_ID_PARAM,
  RESOURCE_HUB_CONTROL_ID_PARAM,
  RESOURCE_HUB_RUN_ID_PARAM,
  RESOURCE_HUB_SECURITY_EVIDENCE_PATH_ID_PARAM,
} from "@/lib/infra-evidence/infra-evidence-hub-filter-url";
import { applyOperatorUrlSelectionSwitch } from "@/lib/operator/operator-url-selection-switch";

function readDriftWorkbenchParam(
  searchParams: URLSearchParams,
  param: string,
  patchValue?: string | null,
): string {
  if (patchValue !== undefined) {
    return patchValue?.trim() ?? "";
  }

  return parseInfraEvidenceWorkbenchQueryValue(searchParams.get(param));
}

export function driftWorkbenchHrefFromSearch(
  searchParams: URLSearchParams,
  patch: Partial<InfraEvidenceWorkbenchContext> & {
    readonly tableFilters?: Partial<DriftTableFilterState>;
    readonly snapshotTableFilters?: Partial<DriftSnapshotsTableFilterState>;
  } = {},
): string {
  const snapshotId = readDriftWorkbenchParam(searchParams, DRIFT_WORKBENCH_SNAPSHOT_ID_PARAM, patch.snapshotId);
  const cloudResourceId = readDriftWorkbenchParam(searchParams, DRIFT_WORKBENCH_CLOUD_RESOURCE_ID_PARAM, patch.cloudResourceId);
  const changeId = readDriftWorkbenchParam(searchParams, DRIFT_WORKBENCH_CHANGE_ID_PARAM, patch.changeId);
  const diffId = readDriftWorkbenchParam(searchParams, DRIFT_WORKBENCH_DIFF_ID_PARAM, patch.diffId);
  const runId = readDriftWorkbenchParam(searchParams, DRIFT_WORKBENCH_RUN_ID_PARAM, patch.runId)
    || readDriftWorkbenchParam(searchParams, RESOURCE_HUB_RUN_ID_PARAM, patch.runId);
  const assessmentId = readDriftWorkbenchParam(searchParams, RESOURCE_HUB_ASSESSMENT_ID_PARAM, patch.assessmentId);
  const auditEvidenceSnapshotId = readDriftWorkbenchParam(
    searchParams,
    RESOURCE_HUB_AUDIT_SNAPSHOT_ID_PARAM,
    patch.auditEvidenceSnapshotId,
  );
  const controlId = readDriftWorkbenchParam(searchParams, RESOURCE_HUB_CONTROL_ID_PARAM, patch.controlId);
  const securityEvidencePathId = readDriftWorkbenchParam(
    searchParams,
    RESOURCE_HUB_SECURITY_EVIDENCE_PATH_ID_PARAM,
    patch.securityEvidencePathId,
  );
  const baseHref = buildDriftWorkbenchHref({
    snapshotId: snapshotId.length > 0 ? snapshotId : null,
    cloudResourceId: cloudResourceId.length > 0 ? cloudResourceId : null,
    changeId: changeId.length > 0 ? changeId : null,
    diffId: diffId.length > 0 ? diffId : null,
    runId: runId.length > 0 ? runId : null,
    assessmentId: assessmentId.length > 0 ? assessmentId : null,
    auditEvidenceSnapshotId: auditEvidenceSnapshotId.length > 0 ? auditEvidenceSnapshotId : null,
    controlId: controlId.length > 0 ? controlId : null,
    securityEvidencePathId: securityEvidencePathId.length > 0 ? securityEvidencePathId : null,
  });
  const tableFilterState = buildDriftTableFilterPatch(parseDriftTableFilterState(searchParams), patch.tableFilters ?? {});
  const snapshotTableFilterState = buildDriftSnapshotsTableFilterPatch(
    parseDriftSnapshotsTableFilterState(searchParams),
    patch.snapshotTableFilters ?? {},
  );
  const tableParams = driftTableFilterSearchParams(tableFilterState);
  const snapshotTableParams = driftSnapshotsTableFilterSearchParams(snapshotTableFilterState);
  const [basePath, baseQuery = ""] = baseHref.split("?");
  const merged = new URLSearchParams(baseQuery);

  tableParams.forEach((value, key) => {
    merged.set(key, value);
  });

  snapshotTableParams.forEach((value, key) => {
    merged.set(key, value);
  });

  applyOperatorUrlSelectionSwitch(merged, { kind: "infra-resource-hub-run-scope" });

  const query = merged.toString();

  return query.length === 0 ? basePath : `${basePath}?${query}`;
}
