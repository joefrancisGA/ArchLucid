"use client";

import Link from "next/link";
import { Fragment, useCallback, useEffect, useMemo, useRef, useState } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { Loader2 } from "lucide-react";

import { SponsorExportSendHonestyStrip } from "@/components/exports/SponsorExportSendHonestyStrip";
import { SecureNowTimeToValueNextStepAuto } from "@/components/product-line/SecureNowTimeToValueNextStepAuto";
import { SecureNowAgentReadinessSubstrateAuto } from "@/components/product-line/SecureNowAgentReadinessSubstrateAuto";
import { SecureNowCuttingEdgeSubstrateAuto } from "@/components/product-line/SecureNowCuttingEdgeSubstrateAuto";
import { KeyboardShortcutBadge } from "@/components/KeyboardShortcutBadge";
import { useProductLine } from "@/components/product-line/ProductLineProvider";
import { CollapsibleSection } from "@/components/CollapsibleSection";
import { EnterpriseCompactEmptyState } from "@/components/EnterpriseCompactEmptyState";
import { OperatorErrorRecoveryContract } from "@/components/usability/OperatorErrorRecoveryContract";
import { errorRecoveryContractForScenario } from "@/lib/error-recovery-contract-copy";
import { OperatorMutationInlineError } from "@/components/operator/OperatorMutationInlineError";
import { OperatorPageContainer } from "@/components/operator/OperatorPageContainer";
import { OperatorPageHeader } from "@/components/operator/OperatorPageHeader";
import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog";
import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import { Label } from "@/components/ui/label";
import { StatusTag } from "@/components/ui/status-tag";
import {
  EnterpriseTable,
  EnterpriseTableBody,
  EnterpriseTableCell,
  EnterpriseTableRow,
} from "@/components/ui/enterprise-table";
import {
  deleteInfraEvidenceSnapshot,
  downloadInfraEvidenceTerraformAdvisoryZip,
  fetchInfraEvidenceDiffChanges,
  fetchInfraEvidenceDiffsForSnapshot,
  fetchInfraEvidenceSnapshotInventoryRows,
  fetchInfraEvidenceSnapshots,
  formatInfraEvidenceApiError,
} from "@/lib/infra-evidence/infra-evidence-drift-api";
import { driftWorkbenchNavHrefForPath } from "@/lib/infra-evidence/drift-workbench-route";
import { shouldShowInfraDriftSnapshotsEmptyState } from "@/lib/infra-evidence/should-show-infra-drift-snapshots-empty-state";
import { DRIFT_TWO_SNAPSHOTS_STORED_HONESTY_LINE } from "@/lib/infra-evidence/drift-two-snapshots-stored-honesty-copy";
import { ADMINISTRATION_SYSTEM_HEALTH_PATH } from "@/lib/administration-route-paths";
import type {
  InfraEvidenceDiffChange,
  InfraEvidenceDiffSummary,
  InfraEvidenceSnapshotSummary,
} from "@/lib/infra-evidence/infra-evidence-drift-types";
import {
  formatInfraEvidenceChangeTypeLabel,
  INFRA_EVIDENCE_DRIFT_SNAPSHOT_DIFF_HONESTY_LINE,
  resolveInfraEvidenceChangeTypeStatusKind,
} from "@/lib/infra-evidence/infra-evidence-drift-display";
import {
  buildDriftResourceChangeGroup,
  findDriftResourceChangeGroupByChangeId,
  groupDriftChangesByResource,
  resolveDriftResourceGroupKey,
  sortDriftResourceChangeGroups,
  summarizeDriftResourceGroupChangeTypes,
  summarizeDriftResourceGroupProperties,
} from "@/lib/infra-evidence/group-drift-changes-by-resource";
import {
  clearDriftSnapshotsTableFilters,
  filterDriftSnapshots,
  hasActiveDriftSnapshotsTableFilters,
  parseDriftSnapshotsTableFilterState,
  sortDriftSnapshots,
  toggleDriftSnapshotsTableSort,
  type DriftSnapshotsTableFilterState,
  type DriftSnapshotsTableSortKey,
} from "@/lib/infra-evidence/infra-evidence-drift-snapshots-table-filter";
import {
  clearDriftTableFilters,
  filterDriftChanges,
  hasActiveDriftTableFilters,
  parseDriftTableFilterState,
  sortDriftChanges,
  toggleDriftTableSort,
  type DriftTableFilterState,
  type DriftTableSortKey,
} from "@/lib/infra-evidence/infra-evidence-drift-table-filter";
import { buildInfraEvidenceAuditControlOptions, buildInfraEvidenceAuditControlScopePatch } from "@/lib/infra-evidence/infra-evidence-audit-control-options";
import type { CloudResourceAuditLineageMatch } from "@/lib/infra-evidence/infra-evidence-hub-types";
import { buildInfrastructureAskHandoffHref } from "@/lib/infra-evidence/infrastructure-ask-drawer-url";
import { RemediationFactoryRankedPathAskHandoff } from "@/components/remediation-factory/RemediationFactoryRankedPathAskHandoff";
import { DRIFT_WORKBENCH_RANKED_PATH_ASK_SCOPE_LINE } from "@/lib/infra-evidence/drift-workbench-ranked-path-ask-handoff-copy";
import { useLatestSnapshotCaptureIsPartial } from "@/hooks/use-latest-snapshot-capture-partial";
import { RESOURCE_HUB_SECURITY_EVIDENCE_PATH_ID_PARAM, resourceHubFilterHrefFromSearch } from "@/lib/infra-evidence/infra-evidence-hub-filter-url";
import {
  INFRA_DRIFT_CHANGE_IDENTIFIERS_OPEN_PARAM,
  infraDriftChangeIdentifiersDisclosureHrefFromSearch,
  parseInfraDriftChangeIdentifiersOpenFromSearch,
} from "@/lib/infra-evidence/infra-drift-change-identifiers-disclosure-url";
import {
  INFRA_DRIFT_RESOURCE_ID_DISCLOSURE_OPEN_PARAM,
  infraDriftResourceIdDisclosureHrefFromSearch,
  parseInfraDriftResourceIdDisclosureOpenFromSearch,
} from "@/lib/infra-evidence/infra-drift-resource-id-disclosure-url";
import {
  mergeInfrastructureAskAuditScope,
  mergeWorkbenchHubScopePatch,
  hasStaleInfraEvidenceAuditUrlParams,
  parseInfraEvidenceWorkbenchAuditScopeFromSearch,
} from "@/lib/infra-evidence/infra-evidence-workbench-hub-scope";
import {
  DRIFT_WORKBENCH_CHANGE_ID_PARAM,
  DRIFT_WORKBENCH_CLOUD_RESOURCE_ID_PARAM,
  DRIFT_WORKBENCH_DIFF_ID_PARAM,
  DRIFT_WORKBENCH_SNAPSHOT_ID_PARAM,
  parseInfraEvidenceWorkbenchQueryValue,
} from "@/lib/infra-evidence/infra-evidence-workbench-url";
import { InfraEvidenceSelectionAnnouncer } from "@/components/infra-evidence/InfraEvidenceSelectionAnnouncer";
import { InfraEvidenceWorkbenchBuildProvenanceStrip } from "@/components/infra-evidence/InfraEvidenceWorkbenchBuildProvenanceStrip";
import { InfraEvidenceWorkbenchHeaderActions } from "@/components/infra-evidence/InfraEvidenceWorkbenchHeaderActions";
import { WorkbenchAuditLineageStatus } from "@/components/infra-evidence/WorkbenchAuditLineageStatus";
import { WorkbenchHubScopeLinks } from "@/components/infra-evidence/WorkbenchHubScopeLinks";
import { PageContextualHelpButton } from "@/components/usability/PageContextualHelpButton";
import { useInfraEvidenceResourceHubAuditLineage } from "@/hooks/use-infra-evidence-resource-hub-audit-lineage";
import { useProductionEvalChrome } from "@/hooks/useProductionDeskChrome";
import { isAppShellWorkspaceFooterBuildFingerprintVisible } from "@/lib/app-shell-workspace-footer-build-fingerprint-visibility";
import { driftWorkbenchHrefFromSearch } from "@/lib/infra-evidence/infra-evidence-drift-filter-url";
import { RESOURCE_HUB_RUN_ID_PARAM } from "@/lib/infra-evidence/infra-evidence-hub-filter-url";
import { DRIFT_WORKBENCH_RUN_ID_PARAM } from "@/lib/infra-evidence/infra-evidence-workbench-url";
import { DRIFT_WORKBENCH_EMPTY_NOT_LOAD_FAILURE_LINE } from "@/lib/infra-evidence/drift-workbench-empty-not-failure-copy";
import { DRIFT_WORKBENCH_EMPTY_DIFFS_NOT_FAILURE_LINE } from "@/lib/infra-evidence/drift-empty-diffs-not-failure-copy";
import {
  DRIFT_WORKBENCH_EMPTY_DIFFS_UNCHANGED_FILTER_OFF_LINE,
  shouldShowDriftEmptyDiffsUnchangedFilterOffHonesty,
} from "@/lib/infra-evidence/drift-empty-diffs-unchanged-filter-off-copy";
import { DRIFT_WORKBENCH_EMPTY_INVENTORY_NOT_FAILURE_LINE } from "@/lib/infra-evidence/drift-empty-inventory-not-failure-copy";
import { DRIFT_TERRAFORM_EXPORT_RECEIPT_ADVISORY_LINE } from "@/lib/infra-evidence/drift-terraform-export-receipt-advisory-copy";
import { TERRAFORM_ADVISORY_PLAN_OUTPUT_NOT_APPLY_LINE } from "@/lib/infra-evidence/terraform-advisory-plan-output-not-apply-copy";
import { DRIFT_WORKBENCH_PARTIAL_CAPTURE_LINE } from "@/lib/infra-evidence/infra-evidence-workbench-partial-capture-copy";
import { SecureNowInfraPartialCaptureStrip } from "@/components/product-line/SecureNowInfraPartialCaptureStrip";
import { isSecureNowProductLine } from "@/lib/product-line/securenow-cloud-platform-policy";
import {
  formatGovernanceInfrastructureDriftCrossSubscriptionDiffDialogDescription,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_CLAIM_DISCIPLINE,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_DIFF_LABEL,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_INCLUDE_UNCHANGED_HELPER,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_INCLUDE_UNCHANGED_LABEL,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_RISKY_ONLY_HELPER,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_RISKY_ONLY_LABEL,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_DRIFT_ANALYSIS_SECTION_BODY,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_DRIFT_ANALYSIS_SECTION_TITLE,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_CHANGES_BODY,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_CHANGES_SCOPED_BODY,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_CHANGES_TITLE,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_INVENTORY_BODY,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_INVENTORY_SCOPED_BODY,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_INVENTORY_TITLE,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_CHANGES_TABLE_ARIA_LABEL,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_INVENTORY_TABLE_ARIA_LABEL,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_DIFFS_BODY,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_DIFFS_TITLE,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_LATER_DIFFS_BODY,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_LATER_DIFFS_TITLE,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_SNAPSHOTS_ACTION,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_SNAPSHOTS_BODY,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_SNAPSHOTS_TITLE,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_EXPORT_DISABLED_NO_SNAPSHOT,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_EXPORT_ERROR_TITLE,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_EXPORT_RECEIPT_TITLE,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_LOAD_ERROR_TITLE,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_PAGE_SUBTITLE_LEAD,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_PAGE_SUBTITLE_SECONDARY,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_PAGE_TITLE,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_PRIMARY_CONTENT_ID,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_SCOPE_LABEL,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_SKIP_LINK_LABEL,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOT_LABEL,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_CLEAR_SNAPSHOT_SELECTION_LABEL,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_SECTION_BODY,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_SECTION_TITLE,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_DELETE_CONFIRM_ACTION_LABEL,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_DELETE_CONFIRM_IN_PROGRESS_LABEL,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_DELETE_CONFIRM_BODY,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_DELETE_CONFIRM_TITLE,
  GOVERNANCE_INFRASTRUCTURE_TERRAFORM_SCOPE_NOT_SCOPED_LABEL,
  GOVERNANCE_INFRASTRUCTURE_TERRAFORM_SCOPE_SCOPED_LABEL,
  formatGovernanceInfrastructureInlineActionError,
} from "@/lib/governance/governance-infrastructure-copy";
import { DRIFT_WORKBENCH_PAGE_SHORTCUTS } from "@/lib/infra-evidence/infra-evidence-drift-page-shortcuts";
import {
  readDriftLastComparisonSelection,
  validateDriftLastComparisonSelection,
  writeDriftLastComparisonSelection,
  type DriftLastComparisonSelection,
} from "@/lib/infra-evidence/infra-evidence-drift-last-comparison-storage";
import { partitionInfraEvidenceLaterSnapshotsForAnchor } from "@/lib/infra-evidence/infra-evidence-drift-later-snapshots";
import {
  infraEvidenceSnapshotCaptureStatusTagProps,
  isInfraEvidenceSnapshotCaptureSucceeded,
} from "@/lib/infra-evidence/infra-evidence-snapshot-capture-status";
import {
  GOVERNANCE_INFRASTRUCTURE_DRIFT_PATH,
  SECURENOW_INFRASTRUCTURE_DRIFT_PATH,
  SECURENOW_INFRASTRUCTURE_PATH,
} from "@/lib/governance/governance-infrastructure-route-paths";
import { HELP_PAGE_LAYOUT } from "@/lib/help/help-page-layout";
import { CLOUD_CONNECTIONS_PATH } from "@/lib/integrations-nav-paths";
import { formatInventoryShowingLine } from "@/lib/inventory-showing-count";
import { formatAbsoluteUpdatedAtTitle } from "@/lib/relative-time";
import { OPERATOR_FORM_FIELD_LABEL_CLASS, OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { SecureNowDriftSecureNowCollectionPanel } from "@/components/product-line/SecureNowDriftSecureNowCollectionPanel";
import { OperationalDependencyCoveragePanel } from "@/components/infra-evidence/OperationalDependencyCoveragePanel";
import { resolveSecureNowPageHeading } from "@/lib/product-line/securenow-page-heading";
import {
  formatInfraEvidenceDiffLabel,
  formatInfraEvidenceSnapshotLabel,
} from "@/lib/infra-evidence/format-infra-evidence-snapshot-label";
import { filterInfraEvidenceDiffsAfterAnchorSnapshot } from "@/lib/infra-evidence/infra-evidence-drift-diff-filter";
import {
  infraEvidenceSnapshotsShareSubscription,
  resolveInfraEvidenceDiffOtherSnapshot,
  resolveInfraEvidenceSnapshotSubscriptionLabel,
} from "@/lib/infra-evidence/infra-evidence-drift-subscription-scope";
import { useIanaTimeZonePreference } from "@/lib/use-iana-time-zone-preference";
import { cn } from "@/lib/utils";

import { DriftBreadcrumb } from "./DriftBreadcrumb";
import { DriftCrossSubscriptionDiffConfirmDialog } from "./DriftCrossSubscriptionDiffConfirmDialog";
import { DriftChangeDetail } from "./DriftChangeDetail";
import { DriftChangeRiskCell } from "./DriftChangeRiskCell";
import { DriftChangeResourceCells } from "./DriftChangeResourceCell";
import { DriftChangesPagination } from "./DriftChangesPagination";
import { DriftLaterCapturesAvailability } from "./DriftLaterCapturesAvailability";
import { SecureNowAdoptionFrictionNextStepAuto } from "@/components/product-line/SecureNowAdoptionFrictionNextStepAuto";
import { SecureNowSecondCapturePathDeltaHonestyStrip } from "@/components/product-line/SecureNowSecondCapturePathDeltaHonestyStrip";
import { DRIFT_WORKBENCH_SECOND_CAPTURE_PATH_DELTA_LINE } from "@/lib/infra-evidence/drift-workbench-second-capture-path-delta-copy";
import { useSecureNowPartialCaptureReturnPath } from "@/hooks/use-securenow-partial-capture-return-path";
import { DriftResumeLastComparisonRow } from "./DriftResumeLastComparisonRow";
import {
  DRIFT_CHANGES_TABLE_COLUMN_COUNT,
  DRIFT_INVENTORY_TABLE_COLUMN_COUNT,
  DriftChangesTableHead,
} from "./DriftChangesTableHead";
import { DriftClaimOrientationStrip } from "./DriftClaimOrientationStrip";
import { OperatorHomeWorkingOpenGateStrip } from "@/components/operator-home/OperatorHomeWorkingOpenGateStrip";
import { DriftSnapshotIdentifiers } from "./DriftSnapshotIdentifiers";
import { DriftSnapshotEvidenceCoverage } from "./DriftSnapshotEvidenceCoverage";
import { DriftSnapshotsTable } from "./DriftSnapshotsTable";

const cnCard =
  "rounded-md border border-neutral-200 bg-white p-4 dark:border-neutral-800 dark:bg-neutral-950";

const cnField =
  "rounded-md border border-neutral-200 bg-white px-3 py-2 dark:border-neutral-800 dark:bg-neutral-950";

const SNAPSHOTS_PAGE_SIZE = 50;

type PendingDriftSubscriptionConfirmation =
  | { readonly kind: "snapshot"; readonly snapshotId: string }
  | { readonly kind: "diff"; readonly diffId: string };

function countSuccessfulInfraCaptures(snapshots: readonly InfraEvidenceSnapshotSummary[]): number {
  return snapshots.filter((row) => isInfraEvidenceSnapshotCaptureSucceeded(row.captureStatus)).length;
}

export function DriftWorkbenchClient() {
  const { ianaTimeZoneId } = useIanaTimeZonePreference();
  const { productLine } = useProductLine();
  const partialCaptureReturnPath = useSecureNowPartialCaptureReturnPath();
  const pageTitle = resolveSecureNowPageHeading(
    productLine,
    GOVERNANCE_INFRASTRUCTURE_DRIFT_PAGE_TITLE,
    SECURENOW_INFRASTRUCTURE_DRIFT_PATH,
  );
  const buyerPolishedShell = useProductionEvalChrome();
  const router = useRouter();
  const pathname = usePathname() ?? "";
  const driftNavHref = driftWorkbenchNavHrefForPath(pathname);
  const searchParams = useSearchParams();
  const driftResourceIdOpenParam = searchParams.get(INFRA_DRIFT_RESOURCE_ID_DISCLOSURE_OPEN_PARAM);
  const driftChangeIdentifiersOpenParam = searchParams.get(INFRA_DRIFT_CHANGE_IDENTIFIERS_OPEN_PARAM);
  const [driftResourceIdOpen, setDriftResourceIdOpenState] = useState(() =>
    parseInfraDriftResourceIdDisclosureOpenFromSearch(driftResourceIdOpenParam),
  );
  const [driftChangeIdentifiersOpen, setDriftChangeIdentifiersOpenState] = useState(() =>
    parseInfraDriftChangeIdentifiersOpenFromSearch(driftChangeIdentifiersOpenParam),
  );
  const syncDriftResourceIdOpenToUrl = useCallback(
    (open: boolean) => {
      router.replace(infraDriftResourceIdDisclosureHrefFromSearch(searchParams.toString(), open, pathname), {
        scroll: false,
      });
    },
    [pathname, router, searchParams],
  );

  const setDriftResourceIdOpen = useCallback(
    (open: boolean) => {
      setDriftResourceIdOpenState(open);
      syncDriftResourceIdOpenToUrl(open);
    },
    [syncDriftResourceIdOpenToUrl],
  );

  const syncDriftChangeIdentifiersOpenToUrl = useCallback(
    (open: boolean) => {
      router.replace(infraDriftChangeIdentifiersDisclosureHrefFromSearch(searchParams.toString(), open, pathname), {
        scroll: false,
      });
    },
    [pathname, router, searchParams],
  );

  const setDriftChangeIdentifiersOpen = useCallback(
    (open: boolean) => {
      setDriftChangeIdentifiersOpenState(open);
      syncDriftChangeIdentifiersOpenToUrl(open);
    },
    [syncDriftChangeIdentifiersOpenToUrl],
  );

  useEffect(() => {
    setDriftResourceIdOpenState(parseInfraDriftResourceIdDisclosureOpenFromSearch(driftResourceIdOpenParam));
  }, [driftResourceIdOpenParam]);

  useEffect(() => {
    setDriftChangeIdentifiersOpenState(parseInfraDriftChangeIdentifiersOpenFromSearch(driftChangeIdentifiersOpenParam));
  }, [driftChangeIdentifiersOpenParam]);

  const changeDrawerRef = useRef<HTMLElement | null>(null);
  const snapshotsSectionRef = useRef<HTMLElement | null>(null);
  const userClearedDiffRef = useRef(false);
  const urlSnapshotId = parseInfraEvidenceWorkbenchQueryValue(searchParams.get(DRIFT_WORKBENCH_SNAPSHOT_ID_PARAM));
  const urlCloudResourceId = parseInfraEvidenceWorkbenchQueryValue(
    searchParams.get(DRIFT_WORKBENCH_CLOUD_RESOURCE_ID_PARAM),
  );
  const urlChangeId = parseInfraEvidenceWorkbenchQueryValue(searchParams.get(DRIFT_WORKBENCH_CHANGE_ID_PARAM));
  const urlDiffId = parseInfraEvidenceWorkbenchQueryValue(searchParams.get(DRIFT_WORKBENCH_DIFF_ID_PARAM));
  const urlSecurityEvidencePathId = parseInfraEvidenceWorkbenchQueryValue(
    searchParams.get(RESOURCE_HUB_SECURITY_EVIDENCE_PATH_ID_PARAM),
  );
  const urlLinkedRunId =
    parseInfraEvidenceWorkbenchQueryValue(searchParams.get(DRIFT_WORKBENCH_RUN_ID_PARAM))
    || parseInfraEvidenceWorkbenchQueryValue(searchParams.get(RESOURCE_HUB_RUN_ID_PARAM));
  const latestCapturePartial = useLatestSnapshotCaptureIsPartial(isSecureNowProductLine(productLine));
  const tableFilterState = useMemo(() => parseDriftTableFilterState(searchParams), [searchParams]);
  const snapshotTableFilterState = useMemo(
    () => parseDriftSnapshotsTableFilterState(searchParams),
    [searchParams],
  );

  const [snapshots, setSnapshots] = useState<InfraEvidenceSnapshotSummary[]>([]);
  const [snapshotsTotalCount, setSnapshotsTotalCount] = useState(0);
  const [snapshotsHasMore, setSnapshotsHasMore] = useState(false);
  const [diffs, setDiffs] = useState<InfraEvidenceDiffSummary[]>([]);
  const [changes, setChanges] = useState<InfraEvidenceDiffChange[]>([]);
  const [changesTotalCount, setChangesTotalCount] = useState(0);
  const [selectedSnapshotId, setSelectedSnapshotId] = useState<string>("");
  const [anchorSnapshotId, setAnchorSnapshotId] = useState<string>("");
  const [selectedDiffId, setSelectedDiffId] = useState<string>("");
  const [selectedChangeId, setSelectedChangeId] = useState<string | null>(null);
  const [loadingSnapshots, setLoadingSnapshots] = useState(true);
  const [loadingDiffs, setLoadingDiffs] = useState(false);
  const [loadingChanges, setLoadingChanges] = useState(false);
  const [exportBusy, setExportBusy] = useState(false);
  const [exportReceipt, setExportReceipt] = useState<{ snapshotId: string; exportedAtUtc: string } | null>(null);
  const [exportError, setExportError] = useState<string | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [subscriptionConfirmOpen, setSubscriptionConfirmOpen] = useState(false);
  const [subscriptionConfirmDescription, setSubscriptionConfirmDescription] = useState("");
  const [pendingSubscriptionConfirmation, setPendingSubscriptionConfirmation] =
    useState<PendingDriftSubscriptionConfirmation | null>(null);
  const [pendingDeleteSnapshotId, setPendingDeleteSnapshotId] = useState<string | null>(null);
  const [deletingSnapshotId, setDeletingSnapshotId] = useState<string | null>(null);
  const [snapshotsReloadNonce, setSnapshotsReloadNonce] = useState(0);
  const [workbenchRetryNonce, setWorkbenchRetryNonce] = useState(0);
  const [focusedSnapshotId, setFocusedSnapshotId] = useState("");
  const [resumeLastComparisonSelection, setResumeLastComparisonSelection] = useState(
    () => readDriftLastComparisonSelection(),
  );
  const pendingResumeComparisonRef = useRef<DriftLastComparisonSelection | null>(null);

  const retryWorkbenchLoad = useCallback(() => {
    setLoadError(null);
    setWorkbenchRetryNonce((value) => value + 1);
    setSnapshotsReloadNonce((value) => value + 1);
  }, []);

  const scopeStatusBadge = useMemo(() => {
    if (urlCloudResourceId.length > 0) {
      return (
        <StatusTag
          kind="ready"
          label={GOVERNANCE_INFRASTRUCTURE_TERRAFORM_SCOPE_SCOPED_LABEL}
          data-testid="infra-drift-scope-status"
        />
      );
    }

    if (selectedSnapshotId.length > 0) {
      return (
        <StatusTag
          kind="neutral"
          label="Snapshot selected"
          data-testid="infra-drift-scope-status"
        />
      );
    }

    return (
      <StatusTag
        kind="neutral"
        label={GOVERNANCE_INFRASTRUCTURE_TERRAFORM_SCOPE_NOT_SCOPED_LABEL}
        data-testid="infra-drift-scope-status"
      />
    );
  }, [selectedSnapshotId, urlCloudResourceId]);

  const selectedSnapshot = useMemo(
    () => snapshots.find((snapshot) => snapshot.snapshotId === selectedSnapshotId) ?? null,
    [selectedSnapshotId, snapshots],
  );
  const anchorSnapshot = useMemo(
    () => snapshots.find((snapshot) => snapshot.snapshotId === anchorSnapshotId) ?? null,
    [anchorSnapshotId, snapshots],
  );
  const visibleDiffs = useMemo(() => {
    if (anchorSnapshot == null) {
      return [];
    }

    return filterInfraEvidenceDiffsAfterAnchorSnapshot(diffs, anchorSnapshot, snapshots);
  }, [anchorSnapshot, diffs, snapshots]);
  const selectedDiff = useMemo(
    () => visibleDiffs.find((diff) => diff.diffId === selectedDiffId) ?? null,
    [selectedDiffId, visibleDiffs],
  );

  const visibleSnapshots = useMemo(() => {
    const filtered = filterDriftSnapshots(snapshots, snapshotTableFilterState, ianaTimeZoneId);

    return sortDriftSnapshots(filtered, snapshotTableFilterState.sortBy, snapshotTableFilterState.sortDir);
  }, [snapshots, snapshotTableFilterState, ianaTimeZoneId]);

  const laterSnapshotsPartition = useMemo(() => {
    if (selectedSnapshot == null) {
      return { sameSubscription: [], crossSubscription: [] };
    }

    return partitionInfraEvidenceLaterSnapshotsForAnchor(selectedSnapshot, snapshots);
  }, [selectedSnapshot, snapshots]);
  const validatedResumeLastComparison = useMemo(() => {
    if (resumeLastComparisonSelection == null) {
      return null;
    }

    return validateDriftLastComparisonSelection(resumeLastComparisonSelection, snapshots, diffs);
  }, [diffs, resumeLastComparisonSelection, snapshots]);
  const showResumeLastComparisonRow =
    selectedSnapshotId.length === 0
    && urlSnapshotId.length === 0
    && validatedResumeLastComparison != null;
  const showBuildProvenanceStrip =
    !buyerPolishedShell && !isAppShellWorkspaceFooterBuildFingerprintVisible(pathname);
  const isViewingSnapshotInventory = selectedSnapshotId.length > 0 && selectedDiffId.length === 0;
  const changesTableColumnCount = isViewingSnapshotInventory
    ? DRIFT_INVENTORY_TABLE_COLUMN_COUNT
    : DRIFT_CHANGES_TABLE_COLUMN_COUNT;

  const effectiveTableFilterState = useMemo(() => {
    if (!isViewingSnapshotInventory) {
      return tableFilterState;
    }

    const inventorySortBy =
      tableFilterState.sortBy === "change"
      || tableFilterState.sortBy === "property"
      || tableFilterState.sortBy === "risk"
        ? "resource"
        : tableFilterState.sortBy;

    return {
      ...tableFilterState,
      riskFilter: "",
      changeTypeFilter: "",
      propertyFilter: "",
      riskyOnly: false,
      sortBy: inventorySortBy,
    };
  }, [isViewingSnapshotInventory, tableFilterState]);

  const visibleChanges = useMemo(() => {
    const filtered = filterDriftChanges(changes, effectiveTableFilterState, selectedDiff);

    return sortDriftChanges(filtered, effectiveTableFilterState.sortBy, effectiveTableFilterState.sortDir);
  }, [changes, effectiveTableFilterState, selectedDiff]);

  const visibleResourceGroups = useMemo(() => {
    const groups = isViewingSnapshotInventory
      ? visibleChanges.map((change) => buildDriftResourceChangeGroup(resolveDriftResourceGroupKey(change), [change]))
      : groupDriftChangesByResource(visibleChanges);

    return sortDriftResourceChangeGroups(groups, effectiveTableFilterState.sortBy, effectiveTableFilterState.sortDir);
  }, [effectiveTableFilterState.sortBy, effectiveTableFilterState.sortDir, isViewingSnapshotInventory, visibleChanges]);

  const hasActiveSnapshotTableFilters = useMemo(
    () => hasActiveDriftSnapshotsTableFilters(snapshotTableFilterState),
    [snapshotTableFilterState],
  );

  const hasActiveTableFilters = useMemo(() => {
    if (isViewingSnapshotInventory) {
      return (
        effectiveTableFilterState.resourceFilter.trim().length > 0
        || effectiveTableFilterState.resourceGroupFilter.trim().length > 0
        || effectiveTableFilterState.resourceTypeFilter.trim().length > 0
      );
    }

    return hasActiveDriftTableFilters(tableFilterState);
  }, [effectiveTableFilterState, isViewingSnapshotInventory, tableFilterState]);

  const selectedResourceGroup = useMemo(
    () => findDriftResourceChangeGroupByChangeId(visibleResourceGroups, selectedChangeId ?? ""),
    [selectedChangeId, visibleResourceGroups],
  );

  const deepLinkedChangeMissing = useMemo(() => {
    if (urlChangeId.length === 0 || loadingChanges || isViewingSnapshotInventory) {
      return false;
    }

    return !visibleChanges.some((row) => row.changeId === urlChangeId);
  }, [isViewingSnapshotInventory, loadingChanges, urlChangeId, visibleChanges]);

  const auditScope = useMemo(() => parseInfraEvidenceWorkbenchAuditScopeFromSearch(searchParams), [searchParams]);
  const hasStaleAuditUrlParams = useMemo(
    () => hasStaleInfraEvidenceAuditUrlParams(searchParams),
    [searchParams],
  );
  const scopedSnapshotId = selectedSnapshotId.length > 0 ? selectedSnapshotId : urlSnapshotId;
  const workbenchHubScopePatch = useMemo(
    () => mergeWorkbenchHubScopePatch(scopedSnapshotId, auditScope),
    [auditScope, scopedSnapshotId],
  );
  const { hub: resourceHub } = useInfraEvidenceResourceHubAuditLineage(
    urlCloudResourceId,
    scopedSnapshotId,
  );
  const auditControlOptions = useMemo(
    () => buildInfraEvidenceAuditControlOptions(resourceHub),
    [resourceHub],
  );

  const replaceDriftUrl = useCallback(
    (patch: {
      readonly snapshotId?: string | null;
      readonly diffId?: string | null;
      readonly changeId?: string | null;
      readonly tableFilters?: Partial<typeof tableFilterState>;
      readonly snapshotTableFilters?: Partial<typeof snapshotTableFilterState>;
    }) => {
      router.replace(driftWorkbenchHrefFromSearch(searchParams, patch), { scroll: false });
    },
    [router, searchParams],
  );

  const pushDriftUrl = useCallback(
    (patch: {
      readonly snapshotId?: string | null;
      readonly diffId?: string | null;
      readonly changeId?: string | null;
      readonly tableFilters?: Partial<typeof tableFilterState>;
      readonly snapshotTableFilters?: Partial<typeof snapshotTableFilterState>;
    }) => {
      router.push(driftWorkbenchHrefFromSearch(searchParams, patch), { scroll: false });
    },
    [router, searchParams],
  );

  const onAuditControlChange = useCallback((match: CloudResourceAuditLineageMatch) => {
    router.replace(
      driftWorkbenchHrefFromSearch(searchParams, buildInfraEvidenceAuditControlScopePatch(match)),
      { scroll: false },
    );
  }, [router, searchParams]);

  const activateChange = useCallback(
    (changeId: string, historyMode: "push" | "replace") => {
      setSelectedChangeId(changeId);

      const sync = historyMode === "push" ? pushDriftUrl : replaceDriftUrl;
      sync({ changeId });

      window.requestAnimationFrame(() => {
        changeDrawerRef.current?.focus();
      });
    },
    [pushDriftUrl, replaceDriftUrl],
  );

  const clearSelectedChange = useCallback(() => {
    setSelectedChangeId(null);
    pushDriftUrl({ changeId: "" });
  }, [pushDriftUrl]);

  useEffect(() => {
    if (urlChangeId.length === 0 || selectedChangeId !== urlChangeId) {
      return;
    }

    const selectedGroup = findDriftResourceChangeGroupByChangeId(visibleResourceGroups, urlChangeId);
    const rowChangeId = selectedGroup?.representativeChange.changeId ?? urlChangeId;

    document
      .querySelector(`[data-testid="infra-drift-change-row-${rowChangeId}"]`)
      ?.scrollIntoView({ block: "nearest" });
  }, [selectedChangeId, urlChangeId, visibleResourceGroups]);

  useEffect(() => {
    let cancelled = false;

    async function loadSnapshots() {
      setLoadingSnapshots(true);
      setLoadError(null);

      try {
        const response = await fetchInfraEvidenceSnapshots(tableFilterState.snapshotsPage, SNAPSHOTS_PAGE_SIZE);
        const items = response.items ?? [];

        if (!cancelled) {
          setSnapshots((current) => {
            if (tableFilterState.snapshotsPage === 1) {
              return items;
            }

            const byId = new Map(current.map((snapshot) => [snapshot.snapshotId, snapshot]));
            for (const snapshot of items) {
              byId.set(snapshot.snapshotId, snapshot);
            }
            return [...byId.values()];
          });
          setSnapshotsTotalCount(response.totalCount ?? items.length);
          setSnapshotsHasMore(response.hasMore === true);

          if (items.length === 0 && tableFilterState.snapshotsPage === 1) {
            setSelectedSnapshotId("");
          }
        }
      } catch (error: unknown) {
        if (!cancelled) {
          setLoadError(formatInfraEvidenceApiError(error));
        }
      } finally {
        if (!cancelled) {
          setLoadingSnapshots(false);
        }
      }
    }

    void loadSnapshots();

    return () => {
      cancelled = true;
    };
  }, [tableFilterState.snapshotsPage, urlSnapshotId, snapshotsReloadNonce, workbenchRetryNonce]);

  const pendingDeleteSnapshot = useMemo(
    () => snapshots.find((snapshot) => snapshot.snapshotId === pendingDeleteSnapshotId) ?? null,
    [pendingDeleteSnapshotId, snapshots],
  );

  const handleConfirmDeleteSnapshot = useCallback(async () => {
    if (pendingDeleteSnapshotId == null || pendingDeleteSnapshotId.length === 0) {
      return;
    }

    setDeletingSnapshotId(pendingDeleteSnapshotId);
    setLoadError(null);

    try {
      await deleteInfraEvidenceSnapshot(pendingDeleteSnapshotId);
      setSnapshots((current) => current.filter((snapshot) => snapshot.snapshotId !== pendingDeleteSnapshotId));

      if (selectedSnapshotId === pendingDeleteSnapshotId) {
        setSelectedSnapshotId("");
        pushDriftUrl({ snapshotId: "" });
      }

      if (anchorSnapshotId === pendingDeleteSnapshotId) {
        setAnchorSnapshotId("");
      }

      setPendingDeleteSnapshotId(null);
      setSnapshotsReloadNonce((value) => value + 1);
    } catch (error: unknown) {
      setLoadError(formatInfraEvidenceApiError(error));
    } finally {
      setDeletingSnapshotId(null);
    }
  }, [anchorSnapshotId, pendingDeleteSnapshotId, pushDriftUrl, selectedSnapshotId]);

  useEffect(() => {
    if (urlSnapshotId.length === 0) {
      return;
    }

    setSelectedSnapshotId(urlSnapshotId);
    setAnchorSnapshotId(urlSnapshotId);
  }, [urlSnapshotId]);

  useEffect(() => {
    if (selectedSnapshotId.length === 0) {
      setFocusedSnapshotId("");
      return;
    }

    setFocusedSnapshotId((current) => (current.length > 0 ? current : selectedSnapshotId));
  }, [selectedSnapshotId]);

  useEffect(() => {
    writeDriftLastComparisonSelection({
      snapshotId: selectedSnapshotId,
      diffId: selectedDiffId,
      changeId: selectedChangeId ?? "",
    });
  }, [selectedChangeId, selectedDiffId, selectedSnapshotId]);

  useEffect(() => {
    setResumeLastComparisonSelection(readDriftLastComparisonSelection());
  }, [selectedSnapshotId, selectedDiffId, selectedChangeId]);

  useEffect(() => {
    if (selectedSnapshotId.length === 0) {
      setLoadingDiffs(false);
      setDiffs([]);
      setSelectedDiffId("");
      return;
    }

    let cancelled = false;

    async function loadDiffs() {
      setLoadingDiffs(true);
      setLoadError(null);

      try {
        const rows = await fetchInfraEvidenceDiffsForSnapshot(selectedSnapshotId);

        if (!cancelled) {
          setDiffs(rows);
        }
      } catch (error: unknown) {
        if (!cancelled) {
          setLoadError(formatInfraEvidenceApiError(error));
          setDiffs([]);
        }
      } finally {
        if (!cancelled) {
          setLoadingDiffs(false);
        }
      }
    }

    void loadDiffs();

    return () => {
      cancelled = true;
    };
  }, [selectedSnapshotId, workbenchRetryNonce]);

  useEffect(() => {
    if (selectedSnapshotId.length === 0) {
      return;
    }

    if (urlDiffId.length === 0) {
      userClearedDiffRef.current = false;
      setSelectedDiffId("");
      return;
    }

    if (userClearedDiffRef.current) {
      return;
    }

    if (visibleDiffs.some((row) => row.diffId === urlDiffId)) {
      setSelectedDiffId(urlDiffId);
    }
  }, [selectedSnapshotId, urlDiffId, visibleDiffs]);

  useEffect(() => {
    if (selectedDiffId.length === 0 || loadingDiffs) {
      return;
    }

    if (visibleDiffs.some((row) => row.diffId === selectedDiffId)) {
      return;
    }

    userClearedDiffRef.current = true;
    setSelectedDiffId("");
    setSelectedChangeId(null);
    replaceDriftUrl({ diffId: "", changeId: "", tableFilters: { changesPage: 1 } });
  }, [loadingDiffs, replaceDriftUrl, selectedDiffId, visibleDiffs]);

  useEffect(() => {
    if (selectedSnapshotId.length === 0) {
      setChanges([]);
      setLoadingChanges(false);
      setChangesTotalCount(0);
      setSelectedChangeId(null);
      return;
    }

    let cancelled = false;

    async function loadChanges() {
      setLoadingChanges(true);
      setLoadError(null);

      try {
        const response = isViewingSnapshotInventory
          ? await fetchInfraEvidenceSnapshotInventoryRows(
              selectedSnapshotId,
              tableFilterState.changesPage,
              tableFilterState.changesPageSize,
              {
                cloudResourceId: urlCloudResourceId.length > 0 ? urlCloudResourceId : null,
              },
            )
          : await fetchInfraEvidenceDiffChanges(selectedDiffId, tableFilterState.changesPage, tableFilterState.changesPageSize, {
              cloudResourceId: urlCloudResourceId.length > 0 ? urlCloudResourceId : null,
              includeUnchanged: tableFilterState.includeUnchanged,
            });

        if (!cancelled) {
          const items = response.items ?? [];
          setChanges(items);
          setChangesTotalCount(response.totalCount ?? items.length);

          if (!isViewingSnapshotInventory && urlChangeId.length > 0) {
            setSelectedChangeId(urlChangeId);
          } else {
            setSelectedChangeId(null);
          }
        }
      } catch (error: unknown) {
        if (!cancelled) {
          setLoadError(formatInfraEvidenceApiError(error));
          setChanges([]);
          setChangesTotalCount(0);
        }
      } finally {
        if (!cancelled) {
          setLoadingChanges(false);
        }
      }
    }

    void loadChanges();

    return () => {
      cancelled = true;
    };
  }, [
    isViewingSnapshotInventory,
    selectedDiffId,
    selectedSnapshotId,
    tableFilterState.changesPage,
    tableFilterState.changesPageSize,
    tableFilterState.includeUnchanged,
    urlChangeId,
    urlCloudResourceId,
    workbenchRetryNonce,
  ]);

  useEffect(() => {
    if (urlChangeId.length === 0 || loadingChanges) {
      return;
    }

    if (findDriftResourceChangeGroupByChangeId(visibleResourceGroups, urlChangeId) != null) {
      window.requestAnimationFrame(() => {
        changeDrawerRef.current?.focus();
      });
    }
  }, [loadingChanges, urlChangeId, visibleResourceGroups]);

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (visibleResourceGroups.length === 0) {
        return;
      }

      if (event.key === "Escape" && selectedChangeId != null) {
        event.preventDefault();
        clearSelectedChange();
        return;
      }

      if (event.key !== "ArrowDown" && event.key !== "ArrowUp") {
        return;
      }

      const activeElement = document.activeElement;
      const isFormControl =
        activeElement instanceof HTMLInputElement ||
        activeElement instanceof HTMLSelectElement ||
        activeElement instanceof HTMLTextAreaElement;

      if (isFormControl) {
        return;
      }

      event.preventDefault();

      const currentIndex = selectedChangeId == null
        ? -1
        : visibleResourceGroups.findIndex((group) =>
            group.changes.some((change) => change.changeId === selectedChangeId),
          );
      const nextIndex = event.key === "ArrowDown"
        ? Math.min(currentIndex + 1, visibleResourceGroups.length - 1)
        : Math.max(currentIndex - 1, 0);
      const nextGroup = visibleResourceGroups[nextIndex];

      if (nextGroup != null) {
        activateChange(nextGroup.representativeChange.changeId, "push");
      }
    };

    window.addEventListener("keydown", onKeyDown);

    return () => {
      window.removeEventListener("keydown", onKeyDown);
    };
  }, [activateChange, clearSelectedChange, selectedChangeId, visibleResourceGroups]);

  const runExport = useCallback(async () => {
    if (selectedSnapshotId.length === 0) {
      return;
    }

    setExportBusy(true);
    setExportError(null);

    try {
      await downloadInfraEvidenceTerraformAdvisoryZip(selectedSnapshotId);
      setExportReceipt({
        snapshotId: selectedSnapshotId,
        exportedAtUtc: new Date().toISOString(),
      });
    } catch (error: unknown) {
      setExportError(
        formatGovernanceInfrastructureInlineActionError(
          GOVERNANCE_INFRASTRUCTURE_DRIFT_EXPORT_ERROR_TITLE,
          formatInfraEvidenceApiError(error),
        ),
      );
    } finally {
      setExportBusy(false);
    }
  }, [selectedSnapshotId]);

  const selectionAnnouncement = useMemo(() => {
    if (selectedResourceGroup == null) {
      return null;
    }

    if (selectedResourceGroup.changes.length > 1) {
      return `Showing ${selectedResourceGroup.changes.length} drift changes for this resource.`;
    }

    const selectedChange = selectedResourceGroup.representativeChange;
    const propertyLabel = selectedChange.property ?? formatInfraEvidenceChangeTypeLabel(selectedChange.changeType);

    return `Showing drift change ${propertyLabel}.`;
  }, [selectedResourceGroup]);

  const snapshotsShowingLine = formatInventoryShowingLine(snapshots.length, snapshotsTotalCount, snapshotsHasMore);
  const exportDisabledReason =
    selectedSnapshotId.length === 0 ? GOVERNANCE_INFRASTRUCTURE_DRIFT_EXPORT_DISABLED_NO_SNAPSHOT : null;

  const handleSortColumn = (column: DriftTableSortKey) => {
    pushDriftUrl({
      tableFilters: toggleDriftTableSort(tableFilterState, column),
    });
  };

  const handleTableFiltersChange = (patch: Partial<DriftTableFilterState>) => {
    pushDriftUrl({
      tableFilters: patch,
    });
  };

  const handleClearTableFilters = () => {
    pushDriftUrl({
      tableFilters: clearDriftTableFilters(tableFilterState),
    });
  };

  const handleSnapshotSortColumn = (column: DriftSnapshotsTableSortKey) => {
    pushDriftUrl({
      snapshotTableFilters: toggleDriftSnapshotsTableSort(snapshotTableFilterState, column),
    });
  };

  const handleSnapshotTableFiltersChange = (patch: Partial<DriftSnapshotsTableFilterState>) => {
    pushDriftUrl({
      snapshotTableFilters: patch,
    });
  };

  const handleClearSnapshotTableFilters = () => {
    pushDriftUrl({
      snapshotTableFilters: clearDriftSnapshotsTableFilters(snapshotTableFilterState),
    });
  };

  const requestSubscriptionConfirmation = useCallback(
    (
      pending: PendingDriftSubscriptionConfirmation,
      anchorSnapshot: InfraEvidenceSnapshotSummary,
      nextSnapshot: InfraEvidenceSnapshotSummary,
    ) => {
      setPendingSubscriptionConfirmation(pending);
      setSubscriptionConfirmDescription(
        formatGovernanceInfrastructureDriftCrossSubscriptionDiffDialogDescription(
          resolveInfraEvidenceSnapshotSubscriptionLabel(anchorSnapshot),
          resolveInfraEvidenceSnapshotSubscriptionLabel(nextSnapshot),
        ),
      );
      setSubscriptionConfirmOpen(true);
    },
    [],
  );

  const applySnapshotSelect = useCallback(
    (nextSnapshotId: string) => {
      setSelectedSnapshotId(nextSnapshotId);
      setAnchorSnapshotId(nextSnapshotId);
      setSelectedDiffId("");
      setSelectedChangeId(null);
      pushDriftUrl({
        snapshotId: nextSnapshotId,
        diffId: "",
        changeId: "",
        tableFilters: { changesPage: 1 },
      });
    },
    [pushDriftUrl],
  );

  const applySnapshotClear = useCallback(() => {
    userClearedDiffRef.current = true;
    setSelectedSnapshotId("");
    setAnchorSnapshotId("");
    setSelectedDiffId("");
    setSelectedChangeId(null);
    pushDriftUrl({
      snapshotId: "",
      diffId: "",
      changeId: "",
      tableFilters: { changesPage: 1 },
    });
  }, [pushDriftUrl]);

  const applyDiffSelect = useCallback(
    (nextDiffId: string, changeId = "") => {
      userClearedDiffRef.current = false;
      setSelectedDiffId(nextDiffId);
      setSelectedChangeId(null);
      pushDriftUrl({ diffId: nextDiffId, changeId, tableFilters: { changesPage: 1 } });
    },
    [pushDriftUrl],
  );

  const handleSnapshotSelect = useCallback(
    (nextSnapshotId: string) => {
      if (nextSnapshotId === selectedSnapshotId) {
        return;
      }

      const nextSnapshot = snapshots.find((snapshot) => snapshot.snapshotId === nextSnapshotId) ?? null;

      if (nextSnapshot == null) {
        applySnapshotSelect(nextSnapshotId);
        return;
      }

      const subscriptionAnchor = anchorSnapshot ?? selectedSnapshot;

      if (subscriptionAnchor != null && !infraEvidenceSnapshotsShareSubscription(subscriptionAnchor, nextSnapshot)) {
        requestSubscriptionConfirmation({ kind: "snapshot", snapshotId: nextSnapshotId }, subscriptionAnchor, nextSnapshot);
        return;
      }

      applySnapshotSelect(nextSnapshotId);
    },
    [anchorSnapshot, applySnapshotSelect, requestSubscriptionConfirmation, selectedSnapshot, selectedSnapshotId, snapshots],
  );

  const handleDiffSelect = useCallback(
    (nextDiffId: string) => {
      if (nextDiffId.length === 0) {
        const restoreSnapshotId =
          anchorSnapshotId.length > 0 ? anchorSnapshotId : selectedSnapshotId;

        userClearedDiffRef.current = true;
        setSelectedDiffId("");
        setSelectedChangeId(null);

        if (restoreSnapshotId.length > 0 && restoreSnapshotId !== selectedSnapshotId) {
          setSelectedSnapshotId(restoreSnapshotId);
        }

        pushDriftUrl({
          snapshotId: restoreSnapshotId.length > 0 ? restoreSnapshotId : null,
          diffId: "",
          changeId: "",
          tableFilters: { changesPage: 1 },
        });

        window.requestAnimationFrame(() => {
          snapshotsSectionRef.current?.scrollIntoView({ block: "nearest" });
        });
        return;
      }

      if (nextDiffId === selectedDiffId) {
        return;
      }

      const nextDiff = visibleDiffs.find((diff) => diff.diffId === nextDiffId) ?? null;

      if (nextDiff == null || anchorSnapshot == null) {
        applyDiffSelect(nextDiffId);
        return;
      }

      const otherSnapshot = resolveInfraEvidenceDiffOtherSnapshot(nextDiff, anchorSnapshotId, snapshots);

      if (otherSnapshot != null && !infraEvidenceSnapshotsShareSubscription(anchorSnapshot, otherSnapshot)) {
        requestSubscriptionConfirmation({ kind: "diff", diffId: nextDiffId }, anchorSnapshot, otherSnapshot);
        return;
      }

      applyDiffSelect(nextDiffId);
    },
    [
      anchorSnapshot,
      anchorSnapshotId,
      applyDiffSelect,
      pushDriftUrl,
      requestSubscriptionConfirmation,
      selectedDiffId,
      selectedSnapshotId,
      snapshots,
      visibleDiffs,
    ],
  );

  const handleSubscriptionConfirm = useCallback(() => {
    const pending = pendingSubscriptionConfirmation;

    setSubscriptionConfirmOpen(false);
    setPendingSubscriptionConfirmation(null);

    if (pending == null) {
      return;
    }

    if (pending.kind === "snapshot") {
      applySnapshotSelect(pending.snapshotId);
      return;
    }

    applyDiffSelect(pending.diffId);
  }, [applyDiffSelect, applySnapshotSelect, pendingSubscriptionConfirmation]);

  const handleSubscriptionConfirmOpenChange = useCallback((open: boolean) => {
    setSubscriptionConfirmOpen(open);

    if (!open) {
      setPendingSubscriptionConfirmation(null);
    }
  }, []);

  const handleResumeLastComparison = useCallback(() => {
    if (validatedResumeLastComparison == null) {
      return;
    }

    pendingResumeComparisonRef.current = validatedResumeLastComparison;
    applySnapshotSelect(validatedResumeLastComparison.snapshotId);
  }, [applySnapshotSelect, validatedResumeLastComparison]);

  useEffect(() => {
    const pending = pendingResumeComparisonRef.current;

    if (pending == null || selectedSnapshotId !== pending.snapshotId || loadingDiffs) {
      return;
    }

    if (pending.diffId.length > 0) {
      if (!visibleDiffs.some((diff) => diff.diffId === pending.diffId)) {
        return;
      }

      applyDiffSelect(pending.diffId, pending.changeId);
    }

    pendingResumeComparisonRef.current = null;
  }, [
    applyDiffSelect,
    loadingDiffs,
    selectedSnapshotId,
    visibleDiffs,
  ]);

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (visibleSnapshots.length === 0) {
        return;
      }

      if (event.key !== "ArrowDown" && event.key !== "ArrowUp" && event.key !== "Enter") {
        return;
      }

      const activeElement = document.activeElement;
      const isFormControl =
        activeElement instanceof HTMLInputElement ||
        activeElement instanceof HTMLSelectElement ||
        activeElement instanceof HTMLTextAreaElement;

      if (isFormControl) {
        return;
      }

      const activeRow = activeElement?.closest("[data-testid^='infra-drift-snapshot-row-']");
      const inSnapshotsSection = activeElement?.closest("[data-testid='infra-drift-snapshots-section']");

      if (activeRow == null && inSnapshotsSection == null) {
        return;
      }

      event.preventDefault();

      const currentIndex = focusedSnapshotId.length === 0
        ? visibleSnapshots.findIndex((snapshot) => snapshot.snapshotId === selectedSnapshotId)
        : visibleSnapshots.findIndex((snapshot) => snapshot.snapshotId === focusedSnapshotId);
      const resolvedIndex = currentIndex >= 0 ? currentIndex : 0;
      const nextIndex = event.key === "ArrowDown"
        ? Math.min(resolvedIndex + 1, visibleSnapshots.length - 1)
        : event.key === "ArrowUp"
          ? Math.max(resolvedIndex - 1, 0)
          : resolvedIndex;
      const nextSnapshot = visibleSnapshots[nextIndex];

      if (nextSnapshot == null) {
        return;
      }

      setFocusedSnapshotId(nextSnapshot.snapshotId);

      window.requestAnimationFrame(() => {
        const row = document.querySelector(
          `[data-testid="infra-drift-snapshot-row-${nextSnapshot.snapshotId}"]`,
        ) as HTMLElement | null;
        row?.scrollIntoView({ block: "nearest" });
        row?.focus();
      });

      if (event.key === "Enter") {
        handleSnapshotSelect(nextSnapshot.snapshotId);
      }
    };

    window.addEventListener("keydown", onKeyDown);

    return () => {
      window.removeEventListener("keydown", onKeyDown);
    };
  }, [focusedSnapshotId, handleSnapshotSelect, selectedSnapshotId, visibleSnapshots]);

  const renderChangesEmptyState = () => {
    if (loadError != null) {
      return null;
    }

    if (loadingChanges) {
      return (
        <EnterpriseTableRow>
          <EnterpriseTableCell colSpan={changesTableColumnCount}>Loading changes…</EnterpriseTableCell>
        </EnterpriseTableRow>
      );
    }

    if (isViewingSnapshotInventory) {
      return (
        <EnterpriseTableRow>
          <EnterpriseTableCell colSpan={changesTableColumnCount}>
            <EnterpriseCompactEmptyState
              title={GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_INVENTORY_TITLE}
              description={
                urlCloudResourceId.length > 0
                  ? GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_INVENTORY_SCOPED_BODY
                  : GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_INVENTORY_BODY
              }
              testId="infra-drift-changes-empty-inventory"
              footer={
                <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-drift-inventory-empty-not-failure">
                  {DRIFT_WORKBENCH_EMPTY_INVENTORY_NOT_FAILURE_LINE}
                </p>
              }
            />
          </EnterpriseTableCell>
        </EnterpriseTableRow>
      );
    }

    if (hasActiveTableFilters && changes.length > 0) {
      return (
        <EnterpriseTableRow>
          <EnterpriseTableCell colSpan={changesTableColumnCount}>
            <EnterpriseCompactEmptyState
              title="No changes match this filter"
              description="Clear table filters or widen the change-type and risk filters. Other changes may still exist for this snapshot pair."
              testId="infra-drift-changes-empty-filtered"
            />
          </EnterpriseTableCell>
        </EnterpriseTableRow>
      );
    }

    return (
      <EnterpriseTableRow>
        <EnterpriseTableCell colSpan={changesTableColumnCount}>
          <EnterpriseCompactEmptyState
            title={GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_CHANGES_TITLE}
            description={
              urlCloudResourceId.length > 0
                ? GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_CHANGES_SCOPED_BODY
                : GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_CHANGES_BODY
            }
            testId="infra-drift-changes-empty-resolved"
          />
        </EnterpriseTableCell>
      </EnterpriseTableRow>
    );
  };

  return (
    <OperatorPageContainer
      variant="full"
      className="py-4"
      data-testid="infra-drift-workbench"
    >
      <a
        href={`#${GOVERNANCE_INFRASTRUCTURE_DRIFT_PRIMARY_CONTENT_ID}`}
        className={HELP_PAGE_LAYOUT.technicalReferenceSkipLink}
      >
        {GOVERNANCE_INFRASTRUCTURE_DRIFT_SKIP_LINK_LABEL}
      </a>

      <DriftBreadcrumb />

      <OperatorPageHeader
        navHref={driftNavHref}
        title={pageTitle}
        subtitle={
          <>
            {GOVERNANCE_INFRASTRUCTURE_DRIFT_PAGE_SUBTITLE_LEAD}{" "}
            <span data-testid="infra-drift-page-secondary-lead">
              {GOVERNANCE_INFRASTRUCTURE_DRIFT_PAGE_SUBTITLE_SECONDARY}
            </span>
          </>
        }
        subtitleTestId="infra-drift-page-lead"
        claimDiscipline={GOVERNANCE_INFRASTRUCTURE_DRIFT_CLAIM_DISCIPLINE}
        claimDisciplineTestId="infra-drift-claim-discipline"
        titleTestId="infra-drift-page-title"
        actions={
          <InfraEvidenceWorkbenchHeaderActions
            shortcutsTestId="infra-drift-page-shortcuts"
            shortcuts={DRIFT_WORKBENCH_PAGE_SHORTCUTS}
            scopeStatusBadge={scopeStatusBadge}
            contextualHelpTriggerText={pageTitle}
            extraShortcutHints={
              <>
                {" · snapshot rows "}
                <KeyboardShortcutBadge shortcut="↑" />
                <KeyboardShortcutBadge shortcut="↓" />
                <KeyboardShortcutBadge shortcut="Enter" />
              </>
            }
          />
        }
      />

      {buyerPolishedShell ? <OperatorHomeWorkingOpenGateStrip /> : null}

      <SecureNowDriftSecureNowCollectionPanel
        selectedSnapshotId={selectedSnapshotId.length > 0 ? selectedSnapshotId : urlSnapshotId}
      />

      <main
        id={GOVERNANCE_INFRASTRUCTURE_DRIFT_PRIMARY_CONTENT_ID}
        tabIndex={-1}
        className={cn("flex w-full flex-col gap-4 scroll-mt-24")}
        data-testid="infra-drift-primary-content"
      >
        <InfraEvidenceSelectionAnnouncer message={selectionAnnouncement} testId="infra-drift-selection-announcer" />

        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-drift-two-snapshots-stored-honesty">
          {DRIFT_TWO_SNAPSHOTS_STORED_HONESTY_LINE}
        </p>
        {isSecureNowProductLine(productLine) ? (
          <SecureNowInfraPartialCaptureStrip
            testId="infra-drift-partial-capture"
            middleLine={DRIFT_WORKBENCH_PARTIAL_CAPTURE_LINE}
            cloudConnectionsTestId="infra-drift-partial-capture-cloud"
            extractUploadTestId="infra-drift-partial-capture-extract"
          />
        ) : null}

        {showResumeLastComparisonRow && validatedResumeLastComparison != null ? (
          <DriftResumeLastComparisonRow onResume={handleResumeLastComparison} />
        ) : null}

        {urlCloudResourceId.length > 0 ? (
          <section
            className={cnCard}
            data-testid="infra-drift-resource-scope-banner"
            aria-label="Drift workbench resource scope"
          >
            <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>
              {GOVERNANCE_INFRASTRUCTURE_DRIFT_SCOPE_LABEL}.
            </p>
            <CollapsibleSection
              title="Resource id"
              sectionTestId="infra-drift-resource-id-disclosure"
              summaryLine="Cloud resource UUID from the scoped link"
              open={driftResourceIdOpen}
              onToggle={setDriftResourceIdOpen}
              className="mb-0"
            >
              <p className={cn("m-0 font-mono text-xs break-all text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                {urlCloudResourceId}
              </p>
            </CollapsibleSection>
            {auditScope != null || resourceHub?.auditLineageLink.available === false || hasStaleAuditUrlParams ? (
              <WorkbenchAuditLineageStatus
                auditScope={auditScope}
                hub={resourceHub}
                cloudResourceId={urlCloudResourceId}
                currentSearch={searchParams.toString()}
                snapshotId={scopedSnapshotId}
                activeTab="drift"
                hasStaleAuditUrlParams={hasStaleAuditUrlParams}
                auditControlOptions={auditControlOptions}
                onAuditControlChange={onAuditControlChange}
                provenanceTestId="infra-drift-audit-provenance"
                unavailableTestId="infra-drift-audit-unavailable"
              />
            ) : null}
            <WorkbenchHubScopeLinks
              cloudResourceId={urlCloudResourceId}
              primaryTab="drift"
              primaryHref={resourceHubFilterHrefFromSearch(urlCloudResourceId, "", {
                tab: "drift",
                ...workbenchHubScopePatch,
              })}
              primaryTestId="infra-drift-open-primary-hub"
              siblingTestIdPrefix="infra-drift"
              scopePatch={workbenchHubScopePatch}
              siblingTabs={["terraform", "findings", "remediation", "diagram"]}
              includeAuditTab={auditScope != null}
            />
          </section>
        ) : null}

        {deepLinkedChangeMissing ? (
          <p
            className={cn("m-0 text-sm text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="infra-drift-change-deep-link-missing"
            role="status"
          >
            The linked drift change is not in the selected diff
            {urlCloudResourceId.length > 0 ? " for this scoped resource" : ""}.
          </p>
        ) : null}

        {loadError != null ? (
          <div className="space-y-2" data-testid="infra-drift-load-error-panel">
            <EnterpriseCompactEmptyState
              role="alert"
              title={GOVERNANCE_INFRASTRUCTURE_DRIFT_LOAD_ERROR_TITLE}
              description={loadError}
              testId="infra-drift-load-error-empty"
              footer={
                <div className="flex flex-wrap items-center gap-2">
                  <Button type="button" size="sm" variant="primary" onClick={retryWorkbenchLoad}>
                    Retry load
                  </Button>
                  <Button type="button" size="sm" variant="outline" asChild>
                    <Link href={ADMINISTRATION_SYSTEM_HEALTH_PATH}>System health</Link>
                  </Button>
                </div>
              }
            />
            <OperatorErrorRecoveryContract
              presentation={errorRecoveryContractForScenario("api-problem", {
                failureSummary: loadError,
              })}
            />
          </div>
        ) : null}

        <section
          ref={snapshotsSectionRef}
          className={cn("flex flex-col gap-3", cnCard)}
          aria-label={GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_SECTION_TITLE}
          data-testid="infra-drift-snapshots-section"
        >
          <div>
            <h2 className={cn("m-0", OPERATOR_TYPOGRAPHY.sectionTitle)}>{GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_SECTION_TITLE}</h2>
            <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
              {GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_SECTION_BODY}
            </p>
            <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-drift-snapshot-roles">
              Current is what the later snapshot contains. Baseline is what it is compared with.
            </p>
          </div>

          <DriftSnapshotsTable
            snapshots={visibleSnapshots}
            selectedSnapshotId={selectedSnapshotId}
            focusedSnapshotId={focusedSnapshotId}
            loading={loadingSnapshots}
            tableFilterState={snapshotTableFilterState}
            hasActiveFilters={hasActiveSnapshotTableFilters}
            onSelectSnapshot={handleSnapshotSelect}
            onFocusSnapshot={setFocusedSnapshotId}
            onSortColumn={handleSnapshotSortColumn}
            onTableFiltersChange={handleSnapshotTableFiltersChange}
            onClearFilters={handleClearSnapshotTableFilters}
            pendingDeleteSnapshotId={pendingDeleteSnapshotId}
            deletingSnapshotId={deletingSnapshotId}
            onDeleteSnapshot={(snapshotId) => {
              if (pendingDeleteSnapshotId != null || deletingSnapshotId != null) {
                return;
              }

              setPendingDeleteSnapshotId(snapshotId);
            }}
          />

          {snapshotsShowingLine != null ? (
            <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-drift-snapshots-showing-line">
              {snapshotsShowingLine}
            </p>
          ) : null}

          {snapshotsHasMore ? (
            <Button
              type="button"
              size="sm"
              variant="outline"
              data-testid="infra-drift-load-more-snapshots"
              disabled={loadingSnapshots}
              onClick={() => {
                pushDriftUrl({
                  tableFilters: { snapshotsPage: tableFilterState.snapshotsPage + 1 },
                });
              }}
            >
              {loadingSnapshots ? "Loading…" : "Load more snapshots"}
            </Button>
          ) : null}

          {selectedSnapshotId.length > 0 ? (
            <div className="flex flex-col gap-3 border-t border-neutral-200 pt-3 dark:border-neutral-800">
              <div className="flex flex-wrap items-start justify-between gap-3">
                <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-drift-selected-snapshot-summary">
                  <span className="font-medium text-al-text-primary">{GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOT_LABEL}:</span>{" "}
                  {selectedSnapshot != null ? formatInfraEvidenceSnapshotLabel(selectedSnapshot) : selectedSnapshotId}
                  {selectedSnapshot != null ? (
                    <>
                      {" "}
                      <StatusTag
                        {...infraEvidenceSnapshotCaptureStatusTagProps(selectedSnapshot.captureStatus)}
                        data-testid="infra-drift-selected-snapshot-capture-status"
                      />
                    </>
                  ) : null}
                </p>
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  data-testid="infra-drift-clear-snapshot-selection"
                  onClick={applySnapshotClear}
                >
                  {GOVERNANCE_INFRASTRUCTURE_DRIFT_CLEAR_SNAPSHOT_SELECTION_LABEL}
                </Button>
              </div>

              <DriftLaterCapturesAvailability partition={laterSnapshotsPartition} />

              {isSecureNowProductLine(productLine) && !loadingSnapshots ? (
                <SecureNowAdoptionFrictionNextStepAuto testId="infra-drift-adoption-friction-next-step" />
              ) : null}

              {isSecureNowProductLine(productLine) &&
              !loadingSnapshots &&
              countSuccessfulInfraCaptures(snapshots) === 1 ? (
                <SecureNowSecondCapturePathDeltaHonestyStrip
                  testId="infra-drift-second-capture-path-delta"
                  returnPath={partialCaptureReturnPath}
                  middleLine={DRIFT_WORKBENCH_SECOND_CAPTURE_PATH_DELTA_LINE}
                  cloudConnectionsTestId="infra-drift-second-capture-cloud-connections"
                  extractUploadTestId="infra-drift-second-capture-extract-upload"
                />
              ) : null}

              <div className="flex flex-wrap items-start gap-3">
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  data-testid="infra-drift-export-terraform"
                  disabled={exportBusy || exportDisabledReason != null}
                  title={exportDisabledReason ?? undefined}
                  aria-describedby={
                    exportDisabledReason != null
                      ? "infra-drift-export-disabled-reason"
                      : exportError != null
                        ? "infra-drift-export-error"
                        : undefined
                  }
                  onClick={() => void runExport()}
                >
                  {exportBusy ? (
                    <span className="inline-flex items-center gap-2">
                      <Loader2 className="h-4 w-4 animate-spin" aria-hidden />
                      Exporting…
                    </span>
                  ) : (
                    "Export advisory Terraform"
                  )}
                </Button>
                {exportDisabledReason != null ? (
                  <p id="infra-drift-export-disabled-reason" className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
                    {exportDisabledReason}
                  </p>
                ) : null}
              </div>

              <SponsorExportSendHonestyStrip testIdPrefix="infra-drift-export-terraform" />
              <p
                className={cn("m-0 max-w-3xl text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                data-testid="infra-drift-export-terraform-not-apply"
              >
                {TERRAFORM_ADVISORY_PLAN_OUTPUT_NOT_APPLY_LINE}
              </p>

              <DriftSnapshotIdentifiers
                snapshotId={selectedSnapshotId}
                diffId={selectedDiffId}
              />

              {isSecureNowProductLine(productLine) ? (
                <DriftSnapshotEvidenceCoverage
                  key={`evidence-coverage:${selectedSnapshotId}`}
                  snapshotId={selectedSnapshotId}
                  linkedRunId={urlLinkedRunId}
                />
              ) : null}

              <OperationalDependencyCoveragePanel key={selectedSnapshotId} source="inventory" sourceId={selectedSnapshotId} />

              {exportReceipt?.snapshotId === selectedSnapshotId ? (
                <div
                  className="rounded-md border border-neutral-200 bg-neutral-50 px-3 py-2 dark:border-neutral-800 dark:bg-neutral-900/40"
                  data-testid="infra-drift-export-receipt"
                  role="status"
                >
                  <p className={cn("m-0 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
                    {GOVERNANCE_INFRASTRUCTURE_DRIFT_EXPORT_RECEIPT_TITLE}
                  </p>
                  <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                    {formatAbsoluteUpdatedAtTitle(exportReceipt.exportedAtUtc)}
                  </p>
                  <p
                    className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                    data-testid="infra-drift-export-receipt-advisory"
                  >
                    {DRIFT_TERRAFORM_EXPORT_RECEIPT_ADVISORY_LINE}
                  </p>
                </div>
              ) : null}

              {exportError != null ? (
                <OperatorMutationInlineError message={exportError} testId="infra-drift-export-error" />
              ) : null}
            </div>
          ) : null}
        </section>

        {selectedSnapshotId.length > 0 ? (
          <section className={cn("flex flex-col gap-3", cnCard)} aria-label={GOVERNANCE_INFRASTRUCTURE_DRIFT_DRIFT_ANALYSIS_SECTION_TITLE}>
            <div>
              <h2 className={cn("m-0", OPERATOR_TYPOGRAPHY.sectionTitle)}>
                {GOVERNANCE_INFRASTRUCTURE_DRIFT_DRIFT_ANALYSIS_SECTION_TITLE}
              </h2>
              <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                {GOVERNANCE_INFRASTRUCTURE_DRIFT_DRIFT_ANALYSIS_SECTION_BODY}
              </p>
            </div>

                  {isSecureNowProductLine(productLine) ? (
        <>
          <SecureNowCuttingEdgeSubstrateAuto testId="infra-drift-cutting-edge-substrate" />
          <SecureNowAgentReadinessSubstrateAuto testId="infra-drift-agent-readiness-substrate" />
        </>
      ) : null}

            {urlSecurityEvidencePathId.length > 0 && selectedSnapshotId.length > 0 ? (
              <RemediationFactoryRankedPathAskHandoff
                testId="infra-drift-ranked-path-ask-handoff"
                snapshotId={selectedSnapshotId}
                securityEvidencePathId={urlSecurityEvidencePathId}
                disabled={latestCapturePartial}
                hubTab="drift"
                scopeLine={DRIFT_WORKBENCH_RANKED_PATH_ASK_SCOPE_LINE}
              />
            ) : null}

            <div className="flex flex-wrap items-end gap-3">
              <div className="grid min-w-[16rem] max-w-xl gap-2">
                <Label htmlFor="infra-drift-diff-picker">{GOVERNANCE_INFRASTRUCTURE_DRIFT_DIFF_LABEL}</Label>
                <select
                  id="infra-drift-diff-picker"
                  className={cn(cnField, "w-full")}
                  data-testid="infra-drift-diff-picker"
                  disabled={loadingDiffs || visibleDiffs.length === 0}
                  value={selectedDiffId}
                  onChange={(event) => {
                    handleDiffSelect(event.target.value);
                  }}
                >
                  <option value="">Select a diff…</option>
                  {loadingDiffs ? <option value="" disabled>Loading diffs…</option> : null}
                  {!loadingDiffs && diffs.length === 0 ? <option value="" disabled>No diffs for this snapshot</option> : null}
                  {!loadingDiffs && diffs.length > 0 && visibleDiffs.length === 0 ? (
                    <option value="" disabled>No later inventory captures to compare</option>
                  ) : null}
                  {visibleDiffs.map((diff) => (
                    <option key={diff.diffId} value={diff.diffId}>
                      {formatInfraEvidenceDiffLabel(diff, anchorSnapshotId, snapshots)}
                    </option>
                  ))}
                </select>
              </div>

              {selectedDiffId.length > 0 ? (
                <Button asChild variant="outline" size="sm" data-testid="infra-drift-open-ask">
                  <Link
                    href={buildInfrastructureAskHandoffHref(pathname, searchParams.toString(), {
                      cloudResourceId: urlCloudResourceId.length > 0 ? urlCloudResourceId : undefined,
                      snapshotId: selectedSnapshotId,
                      diffId: selectedDiffId,
                      hubTab: "drift",
                      securityEvidencePathId: urlSecurityEvidencePathId.length > 0 ? urlSecurityEvidencePathId : undefined,
                      ...mergeInfrastructureAskAuditScope(auditScope),
                    })}
                  >
                    Ask about this diff
                  </Link>
                </Button>
              ) : null}
            </div>

            {selectedDiffId.length > 0 ? (
              <div className="flex flex-col gap-3">
                <div className="flex flex-col gap-1">
                  <div className="flex items-center gap-2">
                    <Checkbox
                      id="infra-drift-include-unchanged"
                      data-testid="infra-drift-include-unchanged"
                      checked={tableFilterState.includeUnchanged}
                      onCheckedChange={(checked) => {
                        handleTableFiltersChange({
                          includeUnchanged: checked === true,
                          changesPage: 1,
                        });
                      }}
                    />
                    <Label htmlFor="infra-drift-include-unchanged" className="cursor-pointer font-normal">
                      {GOVERNANCE_INFRASTRUCTURE_DRIFT_INCLUDE_UNCHANGED_LABEL}
                    </Label>
                  </div>
                  <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                    {GOVERNANCE_INFRASTRUCTURE_DRIFT_INCLUDE_UNCHANGED_HELPER}
                  </p>
                </div>

                <div className="flex flex-col gap-1">
                  <div className="flex items-center gap-2">
                    <Checkbox
                      id="infra-drift-risky-only"
                      data-testid="infra-drift-risky-only"
                      checked={tableFilterState.riskyOnly}
                      onCheckedChange={(checked) => {
                        const riskyOnly = checked === true;
                        const riskFilter = tableFilterState.riskFilter.trim().toLowerCase();
                        const clearsRiskFilter = riskyOnly && (riskFilter === "none" || riskFilter === "unknown");

                        handleTableFiltersChange({
                          riskyOnly,
                          riskFilter: clearsRiskFilter ? "" : tableFilterState.riskFilter,
                          changesPage: 1,
                        });
                      }}
                    />
                    <Label htmlFor="infra-drift-risky-only" className="cursor-pointer font-normal">
                      {GOVERNANCE_INFRASTRUCTURE_DRIFT_RISKY_ONLY_LABEL}
                    </Label>
                  </div>
                  <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                    {GOVERNANCE_INFRASTRUCTURE_DRIFT_RISKY_ONLY_HELPER}
                  </p>
                </div>
              </div>
            ) : null}

            <p className={cn("m-0 flex flex-wrap items-center gap-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
              <span>Row shortcuts:</span>
              <KeyboardShortcutBadge shortcut="↑" />
              <KeyboardShortcutBadge shortcut="↓" />
              <KeyboardShortcutBadge shortcut="Esc" />
            </p>
          </section>
        ) : null}

        {shouldShowInfraDriftSnapshotsEmptyState({
          loadingSnapshots,
          snapshotCount: snapshots.length,
          loadError,
        }) ? (
          <EnterpriseCompactEmptyState
            title={GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_SNAPSHOTS_TITLE}
            description={GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_SNAPSHOTS_BODY}
            testId="infra-drift-snapshots-empty-resolved"
            footer={
              <div className="flex flex-col gap-2">
                <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-drift-snapshots-empty-not-failure">
                  {DRIFT_WORKBENCH_EMPTY_NOT_LOAD_FAILURE_LINE}
                </p>
                <Button asChild size="sm" variant="primary">
                  <Link href={CLOUD_CONNECTIONS_PATH}>{GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_SNAPSHOTS_ACTION}</Link>
                </Button>
              </div>
            }
          />
        ) : null}

        {!loadingDiffs && loadError == null && selectedSnapshotId.length > 0 && diffs.length === 0 ? (
          <EnterpriseCompactEmptyState
            title={GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_DIFFS_TITLE}
            description={GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_DIFFS_BODY}
            testId="infra-drift-diffs-empty-resolved"
            footer={
              <div className="grid gap-1">
                <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-drift-diffs-empty-not-failure">
                  {DRIFT_WORKBENCH_EMPTY_DIFFS_NOT_FAILURE_LINE}
                </p>
                {shouldShowDriftEmptyDiffsUnchangedFilterOffHonesty(tableFilterState.includeUnchanged) ? (
                  <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-drift-diffs-empty-unchanged-filter-off">
                    {DRIFT_WORKBENCH_EMPTY_DIFFS_UNCHANGED_FILTER_OFF_LINE}
                  </p>
                ) : null}
              </div>
            }
          />
        ) : null}

        {!loadingDiffs && loadError == null && selectedSnapshotId.length > 0 && diffs.length > 0 && visibleDiffs.length === 0 ? (
          <EnterpriseCompactEmptyState
            title={GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_LATER_DIFFS_TITLE}
            description={GOVERNANCE_INFRASTRUCTURE_DRIFT_EMPTY_LATER_DIFFS_BODY}
            testId="infra-drift-diffs-empty-later-than-anchor"
            footer={
              isSecureNowProductLine(productLine) &&
              countSuccessfulInfraCaptures(snapshots) === 1 ? (
                <SecureNowTimeToValueNextStepAuto
                  testId="infra-drift-diffs-empty-later-time-to-value-next-step"
                  middleLine={DRIFT_WORKBENCH_SECOND_CAPTURE_PATH_DELTA_LINE}
                  cloudConnectionsTestId="infra-drift-diffs-empty-later-time-to-value-cloud-connections"
                  extractUploadTestId="infra-drift-diffs-empty-later-time-to-value-extract-upload"
                />
              ) : undefined
            }
          />
        ) : null}

        {selectedSnapshotId.length > 0 ? (
        <>
        {isViewingSnapshotInventory ? (
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-drift-inventory-view-scope">
            This view shows the selected snapshot’s inventory, not changes between snapshots.
          </p>
        ) : (
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-drift-snapshot-diff-honesty">
            {INFRA_EVIDENCE_DRIFT_SNAPSHOT_DIFF_HONESTY_LINE}
          </p>
        )}
        <EnterpriseTable
          ariaLabel={
            isViewingSnapshotInventory
              ? GOVERNANCE_INFRASTRUCTURE_DRIFT_INVENTORY_TABLE_ARIA_LABEL
              : GOVERNANCE_INFRASTRUCTURE_DRIFT_CHANGES_TABLE_ARIA_LABEL
          }
        >
          <DriftChangesTableHead
            tableFilterState={tableFilterState}
            hasActiveFilters={hasActiveTableFilters}
            showDiffColumns={!isViewingSnapshotInventory}
            onSortColumn={handleSortColumn}
            onTableFiltersChange={handleTableFiltersChange}
            onClearFilters={handleClearTableFilters}
          />
          <EnterpriseTableBody data-testid="infra-drift-changes-body">
            {visibleResourceGroups.length === 0 ? renderChangesEmptyState() : null}
            {visibleResourceGroups.map((group) => {
              const rowChange = group.representativeChange;
              const isSelected =
                !isViewingSnapshotInventory
                && group.changes.some((change) => change.changeId === selectedChangeId);

              return (
                <Fragment key={group.groupKey}>
                  <EnterpriseTableRow
                    data-testid={`infra-drift-change-row-${rowChange.changeId}`}
                    selected={isSelected}
                    tabIndex={isViewingSnapshotInventory ? undefined : 0}
                    aria-selected={isViewingSnapshotInventory ? undefined : isSelected}
                    aria-expanded={isViewingSnapshotInventory ? undefined : isSelected}
                    onClick={
                      isViewingSnapshotInventory
                        ? undefined
                        : () => {
                            activateChange(rowChange.changeId, "push");
                          }
                    }
                    onKeyDown={
                      isViewingSnapshotInventory
                        ? undefined
                        : (event) => {
                            if (event.key === "Enter" || event.key === " ") {
                              event.preventDefault();
                              activateChange(rowChange.changeId, "push");
                            }
                          }
                    }
                  >
                    <DriftChangeResourceCells azureResourceId={rowChange.azureResourceId} />
                    {!isViewingSnapshotInventory ? (
                      <>
                        <EnterpriseTableCell>
                          <StatusTag
                            kind={resolveInfraEvidenceChangeTypeStatusKind(rowChange.changeType)}
                            label={summarizeDriftResourceGroupChangeTypes(group)}
                          />
                        </EnterpriseTableCell>
                        <EnterpriseTableCell>{summarizeDriftResourceGroupProperties(group)}</EnterpriseTableCell>
                        <EnterpriseTableCell>
                          <DriftChangeRiskCell change={rowChange} />
                        </EnterpriseTableCell>
                      </>
                    ) : null}
                  </EnterpriseTableRow>
                  {isSelected && selectedResourceGroup != null ? (
                    <EnterpriseTableRow data-testid={`infra-drift-change-detail-row-${rowChange.changeId}`}>
                      <EnterpriseTableCell
                        colSpan={changesTableColumnCount}
                        className="bg-neutral-50 p-0 dark:bg-neutral-900/40"
                      >
                        <DriftChangeDetail
                          selectedChanges={selectedResourceGroup.changes}
                          changeDrawerRef={changeDrawerRef}
                          changeIdentifiersOpen={driftChangeIdentifiersOpen}
                          onChangeIdentifiersToggle={setDriftChangeIdentifiersOpen}
                          variant="inline"
                          hubHref={
                            rowChange.cloudResourceId != null
                              ? resourceHubFilterHrefFromSearch(rowChange.cloudResourceId, "", {
                                  tab: "drift",
                                  ...workbenchHubScopePatch,
                                })
                              : null
                          }
                        />
                      </EnterpriseTableCell>
                    </EnterpriseTableRow>
                  ) : null}
                </Fragment>
              );
            })}
          </EnterpriseTableBody>
        </EnterpriseTable>

        <DriftChangesPagination
          page={tableFilterState.changesPage}
          pageSize={tableFilterState.changesPageSize}
          totalCount={changesTotalCount}
          disabled={loadingChanges}
          onPageChange={(page) => {
            pushDriftUrl({
              tableFilters: { changesPage: page },
            });
          }}
          onPageSizeChange={(pageSize) => {
            pushDriftUrl({
              tableFilters: { changesPage: 1, changesPageSize: pageSize },
            });
          }}
        />

        </>
        ) : null}

        <DriftClaimOrientationStrip />
        {pathname.startsWith(SECURENOW_INFRASTRUCTURE_PATH) ? (
          <p className={OPERATOR_TYPOGRAPHY.body} data-testid="infrastructure-snapshots-drift-wayfinding">
            <Link className={OPERATOR_LINK.inline} href={SECURENOW_INFRASTRUCTURE_PATH}>
              Infrastructure hub
            </Link>
            {" · "}
            <Link className={OPERATOR_LINK.inline} href="/">
              Home
            </Link>
          </p>
        ) : null}
        {showBuildProvenanceStrip ? (
          <InfraEvidenceWorkbenchBuildProvenanceStrip testId="infra-drift-build-provenance-limitation" />
        ) : null}
      </main>

      <DriftCrossSubscriptionDiffConfirmDialog
        open={subscriptionConfirmOpen}
        description={subscriptionConfirmDescription}
        onOpenChange={handleSubscriptionConfirmOpenChange}
        onConfirm={handleSubscriptionConfirm}
      />

      <AlertDialog
        open={pendingDeleteSnapshotId != null}
        onOpenChange={(open) => {
          if (!open && deletingSnapshotId == null) {
            setPendingDeleteSnapshotId(null);
          }
        }}
      >
        <AlertDialogContent
          data-testid="infra-drift-delete-snapshot-dialog"
          onOpenAutoFocus={(event) => {
            event.preventDefault();
          }}
        >
          <AlertDialogHeader>
            <AlertDialogTitle>{GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_DELETE_CONFIRM_TITLE}</AlertDialogTitle>
            <AlertDialogDescription>
              {pendingDeleteSnapshot != null
                ? `${formatInfraEvidenceSnapshotLabel(pendingDeleteSnapshot)}. ${GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_DELETE_CONFIRM_BODY}`
                : GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_DELETE_CONFIRM_BODY}
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel autoFocus disabled={deletingSnapshotId != null}>Cancel</AlertDialogCancel>
            <Button
              type="button"
              variant="destructive"
              data-testid="infra-drift-delete-snapshot-confirm"
              disabled={deletingSnapshotId != null}
              aria-busy={deletingSnapshotId != null}
              onClick={() => {
                if (deletingSnapshotId != null) {
                  return;
                }

                void handleConfirmDeleteSnapshot();
              }}
            >
              {deletingSnapshotId != null
                ? GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_DELETE_CONFIRM_IN_PROGRESS_LABEL
                : GOVERNANCE_INFRASTRUCTURE_DRIFT_SNAPSHOTS_DELETE_CONFIRM_ACTION_LABEL}
            </Button>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </OperatorPageContainer>
  );
}
