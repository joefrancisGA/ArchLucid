"use client";

import { useQuery } from "@tanstack/react-query";

import { useAssignedToMeFindingsCountQuery } from "@/hooks/use-assigned-to-me-findings-count-query";
import { useLatestSnapshotCaptureIsPartial } from "@/hooks/use-latest-snapshot-capture-partial";
import { useOperatorScopeQueryKey } from "@/hooks/use-operator-scope-query-key";
import { useSecureNowCollectionSetupInput } from "@/hooks/use-securenow-collection-setup-input";
import { useSecureNowPartialCaptureReturnPath } from "@/hooks/use-securenow-partial-capture-return-path";
import { useTenantWorkspacesListQuery } from "@/hooks/use-tenant-workspaces-list-query";
import { fetchInfraEvidenceDiffsForSnapshot, fetchInfraEvidenceSnapshots } from "@/lib/infra-evidence/infra-evidence-drift-api";
import type { InfraEvidenceSnapshotSummary } from "@/lib/infra-evidence/infra-evidence-drift-types";
import { isInfraEvidenceSnapshotCaptureSucceeded } from "@/lib/infra-evidence/infra-evidence-snapshot-capture-status";
import { fetchRemediationFactorySummary } from "@/lib/infra-evidence/infra-evidence-remediation-api";
import type { RemediationFactoryWorkbenchSummary } from "@/lib/infra-evidence/infra-evidence-remediation-types";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";
import {
  formatScopeSwitcherTriggerLabel,
  isSampleWorkspacePresentationScope,
} from "@/lib/scope-switcher-display";
import { fetchRankedSecurityEvidencePaths } from "@/lib/security-evidence-path-api";
import { buildSecureNowSecondCaptureCloudConnectionsHref } from "@/lib/product-line/securenow-second-capture-cloud-connections-return-path";
import {
  resolveSecureNowHomeWorkspaceStatus,
  secureNowHomeCountFromQuery,
  secureNowHomeCriticalExposureCount,
  type SecureNowHomeCount,
  type SecureNowHomeLaterCaptureState,
  type SecureNowHomeLoadState,
  type SecureNowHomeWorkspaceStatus,
} from "@/lib/product-line/securenow-home-workspace-status";

const SNAPSHOT_PAGE_SIZE = 20;

function loadState(isPending: boolean, isError: boolean): SecureNowHomeLoadState {
  if (isPending) {
    return "pending";
  }

  if (isError) {
    return "error";
  }

  return "ready";
}

function errorMessage(error: unknown): string | null {
  if (error instanceof Error && error.message.trim().length > 0) {
    return error.message.trim();
  }

  return null;
}

function readStatusCount(summary: RemediationFactoryWorkbenchSummary | undefined, key: string): number | null {
  const value = summary?.openInstancesByStatus[key];

  if (typeof value !== "number" || !Number.isFinite(value)) {
    return null;
  }

  return value;
}

function workspaceLabel(input: {
  readonly workspaceName: string;
  readonly projectName: string;
  readonly isSampleWorkspace: boolean;
}): string | null {
  if (input.workspaceName.length === 0) {
    return null;
  }

  return formatScopeSwitcherTriggerLabel({
    workspaceLabel: input.workspaceName,
    projectLabel: input.projectName.length > 0 ? input.projectName : input.workspaceName,
    isSampleWorkspaceSession: input.isSampleWorkspace,
    includeProject: !input.isSampleWorkspace && input.projectName.length > 0,
  });
}

/** Loads the same snapshot, factory, and assigned-count calls Home already used, then resolves one status. */
export function useSecureNowHomeWorkspaceStatus(): SecureNowHomeWorkspaceStatus {
  const scope = useOperatorScopeQueryKey();
  const isSampleWorkspace = isSampleWorkspacePresentationScope(scope.workspaceId, scope.projectId);
  const partialCaptureReturnPath = useSecureNowPartialCaptureReturnPath();
  const workspacesQuery = useTenantWorkspacesListQuery();
  const assignedQuery = useAssignedToMeFindingsCountQuery();
  const snapshotsQuery = useQuery({
    queryKey: operatorQueryKeys.infraEvidenceSnapshotsList(1, SNAPSHOT_PAGE_SIZE),
    queryFn: () => fetchInfraEvidenceSnapshots(1, SNAPSHOT_PAGE_SIZE),
    retry: false,
  });
  const snapshots: readonly InfraEvidenceSnapshotSummary[] = snapshotsQuery.data?.items ?? [];
  const hasSuccessfulCapture = snapshots.some((snapshot) => isInfraEvidenceSnapshotCaptureSucceeded(snapshot.captureStatus));
  const setupEnabled = snapshotsQuery.isSuccess && !hasSuccessfulCapture && !isSampleWorkspace;
  const setupQuery = useSecureNowCollectionSetupInput({
    snapshotCaptureSucceeded: hasSuccessfulCapture,
    enabled: setupEnabled,
  });
  const partialCapture = useLatestSnapshotCaptureIsPartial(snapshotsQuery.isSuccess);
  const newestSnapshotId = snapshots[0]?.snapshotId ?? null;
  const diffsQuery = useQuery({
    queryKey: ["securenow", "home", "diffs", newestSnapshotId],
    queryFn: () => fetchInfraEvidenceDiffsForSnapshot(newestSnapshotId ?? ""),
    enabled: newestSnapshotId !== null,
    retry: false,
  });
  const rankedPathsQuery = useQuery({
    queryKey: ["securenow", "home", "ranked-paths", scope.workspaceId, scope.projectId],
    queryFn: () => fetchRankedSecurityEvidencePaths(1, 1),
    enabled: isSampleWorkspace || snapshotsQuery.isSuccess,
    retry: false,
  });
  const factoryQuery = useQuery({
    queryKey: ["securenow", "home", "remediation-factory-summary"],
    queryFn: fetchRemediationFactorySummary,
    retry: false,
  });
  const workspace = workspacesQuery.data?.workspaces.find((row) => row.workspaceId === scope.workspaceId);
  const project = workspace?.projects.find((row) => row.projectId === scope.projectId);
  const rankedPathsState = (isSampleWorkspace || snapshotsQuery.isSuccess)
    ? loadState(rankedPathsQuery.isPending, rankedPathsQuery.isError)
    : "ready";
  const laterCaptureState = resolveLaterCaptureState(newestSnapshotId, diffsQuery.isPending, diffsQuery.isError, diffsQuery.data);
  const factoryPending = factoryQuery.isPending;
  const factoryFailed = factoryQuery.isError;
  const assigned: SecureNowHomeCount = secureNowHomeCountFromQuery({
    isPending: assignedQuery.isPending,
    isError: assignedQuery.isError,
    value: assignedQuery.data,
  });

  return resolveSecureNowHomeWorkspaceStatus({
    nowUtc: new Date(),
    isSampleWorkspace,
    workspaceLabel: workspaceLabel({
      workspaceName: workspace?.name?.trim() ?? "",
      projectName: project?.name?.trim() ?? "",
      isSampleWorkspace,
    }),
    snapshotsState: loadState(snapshotsQuery.isPending, snapshotsQuery.isError),
    snapshotsErrorMessage: errorMessage(snapshotsQuery.error),
    snapshots,
    collectionSetupState: setupEnabled
      ? loadState(setupQuery.isPending, setupQuery.isError)
      : "ready",
    collectionSetup: setupQuery.collectionInput,
    partialCapture,
    partialCaptureHref: buildSecureNowSecondCaptureCloudConnectionsHref(partialCaptureReturnPath),
    assigned,
    criticalExposure: secureNowHomeCriticalExposureCount(
      factoryQuery.data?.factoryMetrics.criticalExposureCount,
      factoryFailed,
      factoryPending,
    ),
    awaitingVerification: secureNowHomeCountFromQuery({
      isPending: factoryPending,
      isError: factoryFailed || (!factoryPending && readStatusCount(factoryQuery.data, "ChangeImplemented") === null),
      value: readStatusCount(factoryQuery.data, "ChangeImplemented"),
    }),
    verificationFailed: secureNowHomeCountFromQuery({
      isPending: factoryPending,
      isError: factoryFailed || (!factoryPending && readStatusCount(factoryQuery.data, "VerificationFailed") === null),
      value: readStatusCount(factoryQuery.data, "VerificationFailed"),
    }),
    laterCaptureState,
    firstRankedPathId: rankedPathsQuery.data?.items[0]?.pathId ?? null,
    rankedPathsState,
  });
}

function resolveLaterCaptureState(
  newestSnapshotId: string | null,
  isPending: boolean,
  isError: boolean,
  diffs: readonly { readonly diffId?: string }[] | undefined,
): SecureNowHomeLaterCaptureState {
  if (newestSnapshotId === null) {
    return "none";
  }

  if (isPending) {
    return "pending";
  }

  if (isError) {
    return "error";
  }

  if (diffs === undefined || diffs.length === 0) {
    return "none";
  }

  return "present";
}
