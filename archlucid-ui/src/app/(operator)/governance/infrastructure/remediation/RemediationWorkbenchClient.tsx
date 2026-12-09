"use client";

import Link from "next/link";
import { useCallback, useEffect, useMemo, useRef, useState, type KeyboardEvent } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { Loader2 } from "lucide-react";

import { CollapsibleSection } from "@/components/CollapsibleSection";
import { EnterpriseCompactEmptyState } from "@/components/EnterpriseCompactEmptyState";
import { InfraEvidenceWorkbenchHeaderActions } from "@/components/infra-evidence/InfraEvidenceWorkbenchHeaderActions";
import { ShortcutHint } from "@/components/ShortcutHint";
import { useProductLine } from "@/components/product-line/ProductLineProvider";
import { SECURENOW_REMEDIATION_INSTANCES_PATH } from "@/lib/governance/governance-infrastructure-route-paths";
import {
  formatSecureNowPilotStopItsmDraftBody,
  parseSecureNowStopItsmOutboundDraftFromSearch,
  SECURENOW_PILOT_STOP_ITSM_FINDING_EXPORT_DRAFT_DISCIPLINE,
} from "@/lib/product-line/securenow-stop-itsm-handoff";
import { resolveSecureNowPageHeading } from "@/lib/product-line/securenow-page-heading";
import { OperatorPageContainer } from "@/components/operator/OperatorPageContainer";
import { OperatorPageHeader } from "@/components/operator/OperatorPageHeader";
import { OperatorSectionLoadFailure } from "@/components/operator/OperatorSectionLoadFailure";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { RefreshButton } from "@/components/ui/refresh-button";
import { Textarea } from "@/components/ui/textarea";
import { StatusTag } from "@/components/ui/status-tag";
import { OperatorErrorRecoveryContract } from "@/components/usability/OperatorErrorRecoveryContract";
import { WhyDisabledCtaHint } from "@/components/usability/WhyDisabledCtaHint";
import { useOperatorRelativeFreshnessNowMs } from "@/hooks/use-operator-relative-freshness-now-ms";
import { buildDiagramReconcileWorkbenchHref } from "@/lib/infra-evidence/infra-evidence-diagram-reconcile-filter-url";
import { buildInfraEvidenceAuditControlOptions, buildInfraEvidenceAuditControlScopePatch } from "@/lib/infra-evidence/infra-evidence-audit-control-options";
import type { CloudResourceAuditLineageMatch } from "@/lib/infra-evidence/infra-evidence-hub-types";
import { invalidateInfraEvidenceResourceHubCacheForResource } from "@/lib/infra-evidence/infra-evidence-resource-hub-cache";
import { buildInfrastructureAskHandoffHref } from "@/lib/infra-evidence/infrastructure-ask-drawer-url";
import { RemediationFactoryRankedPathAskHandoff } from "@/components/remediation-factory/RemediationFactoryRankedPathAskHandoff";
import { REMEDIATION_WORKBENCH_RANKED_PATH_ASK_SCOPE_LINE } from "@/lib/infra-evidence/remediation-workbench-ranked-path-ask-handoff-copy";
import { RESOURCE_HUB_SECURITY_EVIDENCE_PATH_ID_PARAM } from "@/lib/infra-evidence/infra-evidence-hub-filter-url";
import { resourceHubFilterHrefFromSearch } from "@/lib/infra-evidence/infra-evidence-hub-filter-url";
import {
  INFRA_REMEDIATION_FINDING_ID_DISCLOSURE_OPEN_PARAM,
  infraRemediationFindingIdDisclosureHrefFromSearch,
  parseInfraRemediationFindingIdDisclosureOpenFromSearch,
} from "@/lib/infra-evidence/infra-remediation-finding-id-disclosure-url";
import {
  INFRA_REMEDIATION_RESOURCE_ID_DISCLOSURE_OPEN_PARAM,
  infraRemediationResourceIdDisclosureHrefFromSearch,
  parseInfraRemediationResourceIdDisclosureOpenFromSearch,
} from "@/lib/infra-evidence/infra-remediation-resource-id-disclosure-url";
import {
  INFRA_REMEDIATION_VERIFY_HINT_DISCLOSURE_OPEN_PARAM,
  infraRemediationVerifyHintDisclosureHrefFromSearch,
  parseInfraRemediationVerifyHintDisclosureOpenFromSearch,
} from "@/lib/infra-evidence/infra-remediation-verify-hint-disclosure-url";
import {
  hasStaleInfraEvidenceAuditUrlParams,
  mergeInfrastructureAskAuditScope,
  mergeWorkbenchHubScopePatch,
  parseInfraEvidenceWorkbenchAuditScopeFromSearch,
} from "@/lib/infra-evidence/infra-evidence-workbench-hub-scope";
import { InfraEvidenceSelectionAnnouncer } from "@/components/infra-evidence/InfraEvidenceSelectionAnnouncer";
import { ItsmOutboundCreateIssueDialog } from "@/components/itsm/ItsmOutboundCreateIssueDialog";
import { WorkbenchAuditLineageStatus } from "@/components/infra-evidence/WorkbenchAuditLineageStatus";
import { WorkbenchHubScopeLinks } from "@/components/infra-evidence/WorkbenchHubScopeLinks";
import { useInfraEvidenceResourceHubAuditLineage } from "@/hooks/use-infra-evidence-resource-hub-audit-lineage";
import { useProductionEvalChrome } from "@/hooks/useProductionDeskChrome";
import { remediationWorkbenchHrefFromSearch } from "@/lib/infra-evidence/infra-evidence-remediation-filter-url";
import { formatResourceHubTabViewLabel } from "@/lib/infra-evidence/infra-evidence-hub-tab-labels";
import {
  GOVERNANCE_INFRASTRUCTURE_REMEDIATION_CLAIM_DISCIPLINE,
  GOVERNANCE_INFRASTRUCTURE_REMEDIATION_FINDING_ID_LABEL,
  GOVERNANCE_INFRASTRUCTURE_REMEDIATION_FINDING_SCOPE_LABEL,
  GOVERNANCE_INFRASTRUCTURE_REMEDIATION_LOAD_ERROR_TITLE,
  GOVERNANCE_INFRASTRUCTURE_REMEDIATION_PAGE_LEAD,
  GOVERNANCE_INFRASTRUCTURE_REMEDIATION_PAGE_TITLE,
  GOVERNANCE_INFRASTRUCTURE_REMEDIATION_PRIMARY_CONTENT_ID,
  GOVERNANCE_INFRASTRUCTURE_REMEDIATION_SCOPE_LABEL,
  GOVERNANCE_INFRASTRUCTURE_REMEDIATION_SKIP_LINK_LABEL,
  GOVERNANCE_INFRASTRUCTURE_REMEDIATION_SNAPSHOT_LABEL,
  GOVERNANCE_INFRASTRUCTURE_TERRAFORM_SCOPE_NOT_SCOPED_LABEL,
  GOVERNANCE_INFRASTRUCTURE_TERRAFORM_SCOPE_SCOPED_LABEL,
} from "@/lib/governance/governance-infrastructure-copy";
import { REMEDIATION_WORKBENCH_PAGE_SHORTCUTS } from "@/lib/infra-evidence/infra-evidence-remediation-page-shortcuts";
import { REMEDIATION_WORKBENCH_WORKFLOW_HONESTY_LINE } from "@/lib/infra-evidence/remediation-workbench-workflow-honesty-copy";
import { REMEDIATION_WORKBENCH_EXECUTE_ADVISORY_HONESTY_LINE } from "@/lib/infra-evidence/remediation-workbench-execute-advisory-honesty-copy";
import { RemediationWorkbenchWavesEmptyPartialHonesty } from "@/app/(operator)/governance/infrastructure/remediation/RemediationWorkbenchWavesEmptyPartialHonesty";
import { RemediationWorkbenchStatusFilterEmptyPartialHonesty } from "@/app/(operator)/governance/infrastructure/remediation/RemediationWorkbenchStatusFilterEmptyPartialHonesty";
import { RemediationWorkbenchWaveFilterEmptyPartialHonesty } from "@/app/(operator)/governance/infrastructure/remediation/RemediationWorkbenchWaveFilterEmptyPartialHonesty";
import { RemediationWorkbenchCombinedFilterEmptyPartialHonesty } from "@/app/(operator)/governance/infrastructure/remediation/RemediationWorkbenchCombinedFilterEmptyPartialHonesty";
import { RemediationWorkbenchActiveFiltersSummaryLine } from "@/app/(operator)/governance/infrastructure/remediation/RemediationWorkbenchActiveFiltersSummaryLine";
import { REMEDIATION_WORKBENCH_STATUS_FILTER_EMPTY_NOT_LOAD_FAILURE_LINE } from "@/lib/infra-evidence/remediation-workbench-status-filter-empty-partial-capture-copy";
import { REMEDIATION_WORKBENCH_WAVE_FILTER_EMPTY_NOT_LOAD_FAILURE_LINE } from "@/lib/infra-evidence/remediation-workbench-wave-filter-empty-not-load-failure-copy";
import { REMEDIATION_WORKBENCH_COMBINED_FILTER_EMPTY_NOT_LOAD_FAILURE_LINE } from "@/lib/infra-evidence/remediation-workbench-combined-filter-empty-not-load-failure-copy";
import { REMEDIATION_WORKBENCH_EXECUTE_PARTIAL_CAPTURE_LINE } from "@/lib/infra-evidence/remediation-workbench-partial-capture-honesty-copy";
import { SecureNowRemediationWorkbenchPartialCaptureStrip } from "@/components/product-line/SecureNowRemediationWorkbenchPartialCaptureStrip";
import { SecureNowAgentReadinessSubstrateAuto } from "@/components/product-line/SecureNowAgentReadinessSubstrateAuto";
import { SecureNowCuttingEdgeSubstrateAuto } from "@/components/product-line/SecureNowCuttingEdgeSubstrateAuto";
import { useLatestSnapshotCaptureIsPartial } from "@/hooks/use-latest-snapshot-capture-partial";
import { isSecureNowProductLine } from "@/lib/product-line/securenow-cloud-platform-policy";
import { HELP_PAGE_LAYOUT } from "@/lib/help/help-page-layout";
import {
  fetchInfraEvidenceSnapshots,
} from "@/lib/infra-evidence/infra-evidence-drift-api";
import { formatInfraEvidenceSnapshotLabel } from "@/lib/infra-evidence/format-infra-evidence-snapshot-label";
import type { InfraEvidenceSnapshotSummary } from "@/lib/infra-evidence/infra-evidence-drift-types";
import {
  approveRemediationInstance,
  attestChangeImplemented,
  assignRemediationWave,
  closeRemediationInstance,
  createRemediationInstance,
  executeRemediationInstance,
  fetchRemediationFactorySummary,
  fetchRemediationInstanceDetail,
  fetchRemediationInstances,
  fetchRemediationPrioritizedFindings,
  fetchRemediationWaves,
  formatInfraEvidenceRemediationApiError,
  matchOperationalFinding,
  runRemediationPreflight,
  verifyRemediationInstance,
} from "@/lib/infra-evidence/infra-evidence-remediation-api";
import {
  canApproveRemediationInstance,
  canAssignRemediationWave,
  canAttestChangeImplemented,
  canCloseRemediationInstance,
  canExecuteRemediationInstance,
  canVerifyRemediationInstance,
  isRemediationTransitionBlocked,
  mapRemediationInstanceStatusToColumn,
} from "@/lib/infra-evidence/infra-evidence-remediation-stages";
import {
  REMEDIATION_EXECUTE_DISCLAIMER,
  REMEDIATION_WORKBENCH_COLUMNS,
  parseRemediationInstanceStatusFilter,
  remediationInstanceStatusLabel,
  type RemediationInstanceDetail,
  type RemediationInstanceSummary,
  type RemediationPortfolioAdvisory,
  type RemediationSecondOrderPlanningAdvisory,
  type RemediationWorkbenchColumn,
} from "@/lib/infra-evidence/infra-evidence-remediation-types";
import {
  buildResourceHubWorkbenchHref,
  parseInfraEvidenceWorkbenchQueryValue,
  REMEDIATION_WORKBENCH_CLOUD_RESOURCE_ID_PARAM,
  REMEDIATION_WORKBENCH_CORRESPONDENCE_ID_PARAM,
  REMEDIATION_WORKBENCH_FINDING_ID_PARAM,
  REMEDIATION_WORKBENCH_RUN_ID_PARAM,
  REMEDIATION_WORKBENCH_SNAPSHOT_ID_PARAM,
  REMEDIATION_WORKBENCH_STATUS_PARAM,
  REMEDIATION_WORKBENCH_WAVE_PARAM,
} from "@/lib/infra-evidence/infra-evidence-workbench-url";
import { remediationInstanceMutationBlockedReason } from "@/lib/infra-evidence/remediation-instance-mutation-blocked-reason";
import {
  remediationLifecycleActionBlockedReason,
  type RemediationLifecycleAction,
} from "@/lib/infra-evidence/remediation-lifecycle-action-blocked-reason";
import { remediationInstancesPathForProductLine } from "@/lib/product-line/securenow-remediation-instances-route";
import { SECURENOW_REMEDIATION_WAVES_EMPTY_LABEL } from "@/lib/product-line/securenow-remediation-waves-empty-copy";
import { auditEvidencePathForProductLine } from "@/lib/product-line/securenow-compliance-routes";
import { errorRecoveryContractForScenario } from "@/lib/error-recovery-contract-copy";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  formatRemediationWaveCapLine,
  formatRemediationWaveMembershipLine,
  REMEDIATION_WAVES_EMPTY_HELPER,
  REMEDIATION_WAVES_EMPTY_LABEL,
  REMEDIATION_WAVES_HEADING,
  REMEDIATION_WAVES_SECTION_ID,
} from "@/lib/remediation-wave-list-copy";
import { cn } from "@/lib/utils";

import { RemediationBreadcrumb } from "./RemediationBreadcrumb";
import { RemediationClaimOrientationStrip } from "./RemediationClaimOrientationStrip";
import { ReviewedPortfolioReportPanel } from "./ReviewedPortfolioReportPanel";
import { RemediationWorkbenchContextStrip } from "./RemediationWorkbenchContextStrip";
import {
  remediationWorkbenchDataStaleCue,
  remediationWorkbenchFreshnessLabel,
} from "./remediation-workbench-freshness";

const cnCard =
  "rounded-md border border-neutral-200 bg-white p-4 dark:border-neutral-800 dark:bg-neutral-950";

const cnField =
  "rounded-md border border-neutral-200 bg-white px-3 py-2 dark:border-neutral-800 dark:bg-neutral-950";

const REMEDIATION_DETAIL_SECTION_ID = "infra-remediation-detail-section";

function activateSelectableCard(event: KeyboardEvent, onActivate: () => void): void {
  if (event.key === "Enter" || event.key === " ") {
    event.preventDefault();
    onActivate();
  }
}

function formatRemediationWorkbenchApiError(error: unknown): string {
  const failure = toApiLoadFailure(error);
  const blocked = remediationInstanceMutationBlockedReason(failure);

  return blocked ?? formatInfraEvidenceRemediationApiError(error);
}

function buildDiagramReconcileHref(context: {
  readonly correspondenceId: string | null;
  readonly runId?: string | null;
  readonly snapshotId?: string | null;
  readonly cloudResourceId?: string | null;
}): string | null {
  if (context.correspondenceId == null || context.correspondenceId.trim().length === 0) {
    return null;
  }

  return buildDiagramReconcileWorkbenchHref({
    reconcileFilter: "Conflict",
    correspondenceId: context.correspondenceId,
    runId: context.runId,
    snapshotId: context.snapshotId,
    cloudResourceId: context.cloudResourceId,
  });
}

function buildDiagramHubHref(context: {
  readonly cloudResourceId: string;
  readonly runId?: string | null;
  readonly snapshotId?: string | null;
  readonly assessmentId?: string | null;
  readonly auditEvidenceSnapshotId?: string | null;
  readonly controlId?: string | null;
}): string {
  const trimmedRunId = context.runId?.trim() ?? "";
  const trimmedSnapshotId = context.snapshotId?.trim() ?? "";

  return resourceHubFilterHrefFromSearch(context.cloudResourceId.trim(), "", {
    tab: "diagram",
    snapshotId: trimmedSnapshotId.length > 0 ? trimmedSnapshotId : undefined,
    runId: trimmedRunId.length > 0 ? trimmedRunId : undefined,
    assessmentId: context.assessmentId?.trim().length ? context.assessmentId?.trim() : undefined,
    auditEvidenceSnapshotId: context.auditEvidenceSnapshotId?.trim().length
      ? context.auditEvidenceSnapshotId?.trim()
      : undefined,
    controlId: context.controlId?.trim().length ? context.controlId?.trim() : undefined,
  });
}

export function RemediationWorkbenchClient() {
  const buyerPolishedShell = useProductionEvalChrome();
  const { productLine } = useProductLine();
  const partialCapture = useLatestSnapshotCaptureIsPartial(isSecureNowProductLine(productLine));
  const nowMs = useOperatorRelativeFreshnessNowMs();
  const router = useRouter();
  const pathname = usePathname() ?? "";
  const navHref = useMemo(() => remediationInstancesPathForProductLine(productLine), [productLine]);
  const pageTitle = resolveSecureNowPageHeading(
    productLine,
    GOVERNANCE_INFRASTRUCTURE_REMEDIATION_PAGE_TITLE,
    SECURENOW_REMEDIATION_INSTANCES_PATH,
  );
  const searchParams = useSearchParams();
  const boardNavRef = useRef<HTMLDivElement>(null);
  const [focusedBoardIndex, setFocusedBoardIndex] = useState(0);
  const remediationResourceIdOpenParam = searchParams.get(INFRA_REMEDIATION_RESOURCE_ID_DISCLOSURE_OPEN_PARAM);
  const remediationFindingIdOpenParam = searchParams.get(INFRA_REMEDIATION_FINDING_ID_DISCLOSURE_OPEN_PARAM);
  const remediationVerifyHintOpenParam = searchParams.get(INFRA_REMEDIATION_VERIFY_HINT_DISCLOSURE_OPEN_PARAM);
  const [remediationResourceIdOpen, setRemediationResourceIdOpenState] = useState(() =>
    parseInfraRemediationResourceIdDisclosureOpenFromSearch(remediationResourceIdOpenParam),
  );
  const [remediationFindingIdOpen, setRemediationFindingIdOpenState] = useState(() =>
    parseInfraRemediationFindingIdDisclosureOpenFromSearch(remediationFindingIdOpenParam),
  );
  const [remediationVerifyHintOpen, setRemediationVerifyHintOpenState] = useState(() =>
    parseInfraRemediationVerifyHintDisclosureOpenFromSearch(remediationVerifyHintOpenParam),
  );

  const syncRemediationResourceIdOpenToUrl = useCallback(
    (open: boolean) => {
      router.replace(
        infraRemediationResourceIdDisclosureHrefFromSearch(searchParams.toString(), open, pathname),
        { scroll: false },
      );
    },
    [pathname, router, searchParams],
  );

  const setRemediationResourceIdOpen = useCallback(
    (open: boolean) => {
      setRemediationResourceIdOpenState(open);
      syncRemediationResourceIdOpenToUrl(open);
    },
    [syncRemediationResourceIdOpenToUrl],
  );

  const syncRemediationFindingIdOpenToUrl = useCallback(
    (open: boolean) => {
      router.replace(
        infraRemediationFindingIdDisclosureHrefFromSearch(searchParams.toString(), open, pathname),
        { scroll: false },
      );
    },
    [pathname, router, searchParams],
  );

  const setRemediationFindingIdOpen = useCallback(
    (open: boolean) => {
      setRemediationFindingIdOpenState(open);
      syncRemediationFindingIdOpenToUrl(open);
    },
    [syncRemediationFindingIdOpenToUrl],
  );

  const syncRemediationVerifyHintOpenToUrl = useCallback(
    (open: boolean) => {
      router.replace(
        infraRemediationVerifyHintDisclosureHrefFromSearch(searchParams.toString(), open, pathname),
        { scroll: false },
      );
    },
    [pathname, router, searchParams],
  );

  const setRemediationVerifyHintOpen = useCallback(
    (open: boolean) => {
      setRemediationVerifyHintOpenState(open);
      syncRemediationVerifyHintOpenToUrl(open);
    },
    [syncRemediationVerifyHintOpenToUrl],
  );

  useEffect(() => {
    setRemediationResourceIdOpenState(parseInfraRemediationResourceIdDisclosureOpenFromSearch(remediationResourceIdOpenParam));
  }, [remediationResourceIdOpenParam]);

  useEffect(() => {
    setRemediationFindingIdOpenState(parseInfraRemediationFindingIdDisclosureOpenFromSearch(remediationFindingIdOpenParam));
  }, [remediationFindingIdOpenParam]);

  useEffect(() => {
    setRemediationVerifyHintOpenState(parseInfraRemediationVerifyHintDisclosureOpenFromSearch(remediationVerifyHintOpenParam));
  }, [remediationVerifyHintOpenParam]);

  const urlFindingId = parseInfraEvidenceWorkbenchQueryValue(searchParams.get(REMEDIATION_WORKBENCH_FINDING_ID_PARAM));
  const pilotStopItsmDraft = useMemo(
    () => parseSecureNowStopItsmOutboundDraftFromSearch(searchParams),
    [searchParams],
  );
  const showPilotStopFindingItsmExport = urlFindingId.length > 0 && pilotStopItsmDraft != null;
  const urlInstanceId = searchParams.get("instanceId")?.trim() ?? "";
  const urlCorrespondenceId = parseInfraEvidenceWorkbenchQueryValue(
    searchParams.get(REMEDIATION_WORKBENCH_CORRESPONDENCE_ID_PARAM),
  );
  const urlReconcileRunId = parseInfraEvidenceWorkbenchQueryValue(searchParams.get(REMEDIATION_WORKBENCH_RUN_ID_PARAM));
  const urlReconcileSnapshotId = parseInfraEvidenceWorkbenchQueryValue(
    searchParams.get(REMEDIATION_WORKBENCH_SNAPSHOT_ID_PARAM),
  );
  const urlCloudResourceId = parseInfraEvidenceWorkbenchQueryValue(
    searchParams.get(REMEDIATION_WORKBENCH_CLOUD_RESOURCE_ID_PARAM),
  );
  const urlStatus = parseInfraEvidenceWorkbenchQueryValue(searchParams.get(REMEDIATION_WORKBENCH_STATUS_PARAM));
  const urlWaveId = parseInfraEvidenceWorkbenchQueryValue(searchParams.get(REMEDIATION_WORKBENCH_WAVE_PARAM));
  const urlSecurityEvidencePathId = parseInfraEvidenceWorkbenchQueryValue(
    searchParams.get(RESOURCE_HUB_SECURITY_EVIDENCE_PATH_ID_PARAM),
  );

  const [instances, setInstances] = useState<RemediationInstanceSummary[]>([]);
  const [selectedInstanceId, setSelectedInstanceId] = useState(urlInstanceId);
  const [loadedDetail, setLoadedDetail] = useState<{
    instanceId: string;
    data: RemediationInstanceDetail;
  } | null>(null);
  const detail = loadedDetail?.instanceId === selectedInstanceId ? loadedDetail.data : null;
  const detailRequestVersion = useRef(0);
  const workbenchRequestVersion = useRef(0);
  const [snapshots, setSnapshots] = useState<InfraEvidenceSnapshotSummary[]>([]);
  const [selectedSnapshotId, setSelectedSnapshotId] = useState("");
  const [waves, setWaves] = useState<Array<{ waveId: string; name: string }>>([]);
  const [selectedWaveId, setSelectedWaveId] = useState("");
  const [summaryOpenFindings, setSummaryOpenFindings] = useState(0);
  const [summaryRemediatedWeek, setSummaryRemediatedWeek] = useState(0);
  const [summaryBlocked, setSummaryBlocked] = useState(0);
  const [portfolioAdvisory, setPortfolioAdvisory] = useState<RemediationPortfolioAdvisory | null>(null);
  const [secondOrderPlanningAdvisory, setSecondOrderPlanningAdvisory] =
    useState<RemediationSecondOrderPlanningAdvisory | null>(null);
  const [rankedFindings, setRankedFindings] = useState<Array<{ findingId: string; explanationSummary: string }>>([]);
  const [wavePlanner, setWavePlanner] = useState<Array<{ waveId: string; name: string; memberCount: number; targetSize: number | null }>>([]);
  const [findingIdInput, setFindingIdInput] = useState(urlFindingId);
  const [pilotStopFindingItsmDraftBody, setPilotStopFindingItsmDraftBody] = useState("");
  const [loading, setLoading] = useState(true);
  const [detailLoading, setDetailLoading] = useState(false);
  const [actionBusy, setActionBusy] = useState(false);
  const [pendingAction, setPendingAction] = useState<RemediationLifecycleAction | null>(null);
  const [lastRefreshedAt, setLastRefreshedAt] = useState<Date | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [actionMessage, setActionMessage] = useState<string | null>(null);

  const instancesAfterStatusFilter = useMemo(() => {
    if (urlStatus.length === 0) {
      return instances;
    }

    return instances.filter((instance) => instance.status === urlStatus);
  }, [instances, urlStatus]);

  const visibleInstances = useMemo(() => {
    if (urlWaveId.length === 0) {
      return instancesAfterStatusFilter;
    }

    return instancesAfterStatusFilter.filter((instance) => instance.waveId === urlWaveId);
  }, [instancesAfterStatusFilter, urlWaveId]);

  const findingScopedInstance = useMemo(
    () => (urlFindingId.length > 0 ? visibleInstances[0] ?? null : null),
    [urlFindingId, visibleInstances],
  );

  const groupedInstances = useMemo(() => {
    const groups = new Map<RemediationWorkbenchColumn, RemediationInstanceSummary[]>();

    for (const column of REMEDIATION_WORKBENCH_COLUMNS) {
      groups.set(column.id, []);
    }

    for (const instance of visibleInstances) {
      const column = mapRemediationInstanceStatusToColumn(instance.status);
      groups.get(column)?.push(instance);
    }

    return groups;
  }, [visibleInstances]);

  const auditScope = useMemo(() => parseInfraEvidenceWorkbenchAuditScopeFromSearch(searchParams), [searchParams]);
  const hasStaleAuditUrlParams = useMemo(
    () => hasStaleInfraEvidenceAuditUrlParams(searchParams),
    [searchParams],
  );
  const remediationSnapshotId = urlReconcileSnapshotId.length > 0 ? urlReconcileSnapshotId : selectedSnapshotId;
  const workbenchHubScopePatch = useMemo(
    () => mergeWorkbenchHubScopePatch(remediationSnapshotId, auditScope, urlReconcileRunId),
    [auditScope, remediationSnapshotId, urlReconcileRunId],
  );
  const { hub: resourceHub } = useInfraEvidenceResourceHubAuditLineage(
    urlCloudResourceId,
    remediationSnapshotId,
  );
  const auditControlOptions = useMemo(
    () => buildInfraEvidenceAuditControlOptions(resourceHub),
    [resourceHub],
  );
  const onAuditControlChange = useCallback((match: CloudResourceAuditLineageMatch) => {
    router.replace(
      remediationWorkbenchHrefFromSearch(searchParams, buildInfraEvidenceAuditControlScopePatch(match)),
      { scroll: false },
    );
  }, [router, searchParams]);

  const syncRemediationUrl = useCallback(
    (patch: { readonly instanceId?: string | null }) => {
      router.replace(remediationWorkbenchHrefFromSearch(searchParams, patch), { scroll: false });
    },
    [router, searchParams],
  );

  const deepLinkedInstanceMissing = useMemo(() => {
    if (urlInstanceId.length === 0 || loading) {
      return false;
    }

    return !visibleInstances.some((instance) => instance.instanceId === urlInstanceId);
  }, [loading, urlInstanceId, visibleInstances]);

  const remediationScopeExtraLinks = useMemo(() => {
    if (urlCorrespondenceId.length === 0) {
      return [];
    }

    return [
      {
        testId: "infra-remediation-open-diagram-hub",
        href: buildDiagramHubHref({
          cloudResourceId: urlCloudResourceId,
          runId: urlReconcileRunId,
          snapshotId: urlReconcileSnapshotId,
          assessmentId: auditScope?.assessmentId ?? null,
          auditEvidenceSnapshotId: auditScope?.auditEvidenceSnapshotId ?? null,
          controlId: auditScope?.controlId ?? null,
        }),
        label: "View diagram correspondence in hub",
      },
    ];
  }, [auditScope, urlCloudResourceId, urlCorrespondenceId, urlReconcileRunId, urlReconcileSnapshotId]);

  const loadWorkbench = useCallback(async () => {
    const requestVersion = ++workbenchRequestVersion.current;
    setLoading(true);
    setLoadError(null);
    setPortfolioAdvisory(null);
    setSecondOrderPlanningAdvisory(null);

    try {
      const [instanceRows, summary, prioritized, waveRows, snapshotResponse] = await Promise.all([
        fetchRemediationInstances({
          cloudResourceId: urlCloudResourceId.length > 0 ? urlCloudResourceId : null,
          findingId: urlFindingId.length > 0 ? urlFindingId : null,
        }),
        fetchRemediationFactorySummary(),
        fetchRemediationPrioritizedFindings(),
        fetchRemediationWaves(),
        fetchInfraEvidenceSnapshots(1, 20),
      ]);

      if (requestVersion !== workbenchRequestVersion.current) {
        return;
      }

      setInstances(instanceRows);
      setSummaryOpenFindings(summary.factoryMetrics.openFindings);
      setSummaryRemediatedWeek(summary.factoryMetrics.remediatedThisWeek);
      setSummaryBlocked(summary.factoryMetrics.businessBlockedCount);
      setPortfolioAdvisory(summary.portfolioAdvisory ?? null);
      setSecondOrderPlanningAdvisory(summary.secondOrderPlanningAdvisory ?? null);
      setRankedFindings(
        prioritized.map((row) => ({
          findingId: row.findingId,
          explanationSummary: row.explanationSummary,
        })),
      );
      setWavePlanner(
        summary.waves.map((wave) => ({
          waveId: wave.waveId,
          name: wave.name,
          memberCount: wave.memberCount,
          targetSize: wave.targetSize,
        })),
      );
      setWaves(waveRows);
      setSnapshots(snapshotResponse.items ?? []);

      if (selectedSnapshotId.length === 0 && (snapshotResponse.items?.length ?? 0) > 0) {
        setSelectedSnapshotId(snapshotResponse.items![0].snapshotId);
      }

      if (selectedWaveId.length === 0 && waveRows.length > 0) {
        setSelectedWaveId(waveRows[0].waveId);
      }

      setLastRefreshedAt(new Date());
    } catch (error: unknown) {
      if (requestVersion === workbenchRequestVersion.current) {
        setLoadError(formatRemediationWorkbenchApiError(error));
      }
    } finally {
      if (requestVersion === workbenchRequestVersion.current) {
        setLoading(false);
      }
    }
  }, [selectedSnapshotId, selectedWaveId, urlCloudResourceId, urlFindingId]);

  const loadDetail = useCallback(async (instanceId: string) => {
    const requestVersion = ++detailRequestVersion.current;
    if (instanceId.length === 0) {
      setLoadedDetail(null);
      setDetailLoading(false);
      return;
    }

    setDetailLoading(true);

    try {
      const response = await fetchRemediationInstanceDetail(instanceId);
      if (requestVersion === detailRequestVersion.current) {
        setLoadedDetail({ instanceId, data: response });
      }
    } catch (error: unknown) {
      if (requestVersion === detailRequestVersion.current) {
        setLoadError(formatRemediationWorkbenchApiError(error));
        setLoadedDetail(null);
      }
    } finally {
      if (requestVersion === detailRequestVersion.current) {
        setDetailLoading(false);
      }
    }
  }, []);

  useEffect(() => {
    void loadWorkbench();
  }, [loadWorkbench]);

  useEffect(() => {
    setFindingIdInput(urlFindingId);
  }, [urlFindingId]);

  useEffect(() => {
    if (pilotStopItsmDraft == null) {
      setPilotStopFindingItsmDraftBody("");

      return;
    }

    setPilotStopFindingItsmDraftBody(
      formatSecureNowPilotStopItsmDraftBody(pilotStopItsmDraft.pathId, pilotStopItsmDraft.rationale),
    );
  }, [pilotStopItsmDraft?.pathId, pilotStopItsmDraft?.rationale, pilotStopItsmDraft]);

  useEffect(() => {
    if (urlInstanceId.length > 0) {
      setSelectedInstanceId(urlInstanceId);
      return;
    }

    if (findingScopedInstance != null) {
      setSelectedInstanceId(findingScopedInstance.instanceId);
      return;
    }

    if (urlCloudResourceId.length > 0 && visibleInstances.length > 0) {
      setSelectedInstanceId(visibleInstances[0].instanceId);
    }
  }, [findingScopedInstance, urlCloudResourceId, urlInstanceId, visibleInstances]);

  useEffect(() => {
    void loadDetail(selectedInstanceId);
  }, [loadDetail, selectedInstanceId]);

  const refreshAfterAction = async (instanceId: string | null) => {
    await loadWorkbench();

    if (instanceId != null && instanceId.length > 0) {
      setSelectedInstanceId(instanceId);
      await loadDetail(instanceId);
    }
  };

  const runCreateFromFinding = async () => {
    const findingId = findingIdInput.trim();

    if (findingId.length === 0) {
      return;
    }

    setActionBusy(true);
    setPendingAction("create");
    setActionMessage(null);

    try {
      await matchOperationalFinding(findingId);
      const result = await createRemediationInstance(findingId);

      if (!result.succeeded) {
        setActionMessage(result.blockers.join(" ") || result.errorMessage || "Create failed.");
        return;
      }

      if (result.instanceId != null) {
        setSelectedInstanceId(result.instanceId);
      }

      if (urlCloudResourceId.length > 0) {
        invalidateInfraEvidenceResourceHubCacheForResource(urlCloudResourceId);
      }

      await refreshAfterAction(result.instanceId);
    } catch (error: unknown) {
      setActionMessage(formatRemediationWorkbenchApiError(error));
    } finally {
      setActionBusy(false);
      setPendingAction(null);
    }
  };

  const runLifecycleAction = async (
    lifecycleAction: RemediationLifecycleAction,
    action: () => Promise<{ succeeded: boolean; instanceId: string | null; blockers: string[]; errorMessage: string | null }>,
  ) => {
    setActionBusy(true);
    setPendingAction(lifecycleAction);
    setActionMessage(null);

    try {
      const result = await action();

      if (!result.succeeded) {
        setActionMessage(result.blockers.join(" ") || result.errorMessage || "Action blocked.");
      }

      await refreshAfterAction(result.instanceId ?? selectedInstanceId);
    } catch (error: unknown) {
      setActionMessage(formatRemediationWorkbenchApiError(error));
    } finally {
      setActionBusy(false);
      setPendingAction(null);
    }
  };

  const selectedStatus = detail?.instance.status ?? null;
  const executionSnapshotId = detail?.instance.executionSnapshotId ?? null;
  const blockers = detail?.instance.status === "PreflightBlocked" ? ["Preflight blocked"] : [];
  const transitionsBlocked = selectedStatus != null && isRemediationTransitionBlocked(selectedStatus, blockers);

  const snapshotOptions = useMemo(() => {
    if (selectedStatus !== "Executed" || executionSnapshotId == null || executionSnapshotId.length === 0) {
      return snapshots;
    }

    return snapshots.filter((snapshot) => snapshot.snapshotId !== executionSnapshotId);
  }, [executionSnapshotId, selectedStatus, snapshots]);

  useEffect(() => {
    if (selectedStatus !== "Executed" || snapshotOptions.length === 0) {
      return;
    }

    const currentIsEligible = snapshotOptions.some((snapshot) => snapshot.snapshotId === selectedSnapshotId);

    if (!currentIsEligible) {
      setSelectedSnapshotId(snapshotOptions[0].snapshotId);
    }
  }, [selectedSnapshotId, selectedStatus, snapshotOptions]);

  const diagramReconcileHref = buildDiagramReconcileHref({
    correspondenceId: urlCorrespondenceId,
    runId: urlReconcileRunId,
    snapshotId: urlReconcileSnapshotId,
    cloudResourceId: urlCloudResourceId,
  });

  const remediationAskHref = useMemo(() => {
    const scopedCloudResourceId = urlCloudResourceId.length > 0
      ? urlCloudResourceId
      : detail?.instance.cloudResourceId?.trim() ?? "";

    if (scopedCloudResourceId.length === 0) {
      return null;
    }

    const scopedFindingId = urlFindingId.length > 0
      ? urlFindingId
      : detail?.finding?.findingId?.trim() ?? "";
    const scopedInstanceId = selectedInstanceId.length > 0 ? selectedInstanceId : urlInstanceId;

    return buildInfrastructureAskHandoffHref(pathname, searchParams.toString(), {
      cloudResourceId: scopedCloudResourceId,
      snapshotId: urlReconcileSnapshotId.length > 0 ? urlReconcileSnapshotId : undefined,
      findingId: scopedFindingId.length > 0 ? scopedFindingId : undefined,
      instanceId: scopedInstanceId.length > 0 ? scopedInstanceId : undefined,
      correspondenceId: urlCorrespondenceId.length > 0 ? urlCorrespondenceId : undefined,
      runId: urlReconcileRunId.length > 0 ? urlReconcileRunId : undefined,
      hubTab: "remediation",
      ...mergeInfrastructureAskAuditScope(auditScope),
    });
  }, [
    auditScope,
    detail,
    pathname,
    searchParams,
    selectedInstanceId,
    urlCloudResourceId,
    urlCorrespondenceId,
    urlFindingId,
    urlInstanceId,
    urlReconcileRunId,
    urlReconcileSnapshotId,
  ]);

  const selectionAnnouncement = useMemo(() => {
    if (selectedInstanceId == null || selectedInstanceId.length === 0) {
      return null;
    }

    const selectedInstance = visibleInstances.find((instance) => instance.instanceId === selectedInstanceId);

    if (selectedInstance == null) {
      return `Showing remediation instance ${selectedInstanceId}.`;
    }

    return `Showing remediation instance ${selectedInstance.patternKey}.`;
  }, [selectedInstanceId, visibleInstances]);

  const flatBoardInstances = useMemo(
    () => REMEDIATION_WORKBENCH_COLUMNS.flatMap((column) => groupedInstances.get(column.id) ?? []),
    [groupedInstances],
  );

  useEffect(() => {
    const nextIndex = flatBoardInstances.findIndex((instance) => instance.instanceId === selectedInstanceId);

    if (nextIndex >= 0) {
      setFocusedBoardIndex(nextIndex);
    }
  }, [flatBoardInstances, selectedInstanceId]);

  const lifecycleBlockedContext = useMemo(
    () => ({
      actionBusy,
      selectedStatus,
      transitionsBlocked,
      findingIdInput,
      selectedWaveId,
      selectedSnapshotId,
      secondOrderBlocksApproval: secondOrderPlanningAdvisory?.blocksApproval === true,
      secondOrderVerdict: secondOrderPlanningAdvisory?.verdict ?? null,
    }),
    [
      actionBusy,
      findingIdInput,
      secondOrderPlanningAdvisory,
      selectedSnapshotId,
      selectedStatus,
      selectedWaveId,
      transitionsBlocked,
    ],
  );

  const createBlockedReason = remediationLifecycleActionBlockedReason("create", lifecycleBlockedContext);
  const preflightBlockedReason = remediationLifecycleActionBlockedReason("preflight", lifecycleBlockedContext);
  const approveBlockedReason = remediationLifecycleActionBlockedReason("approve", lifecycleBlockedContext);
  const assignWaveBlockedReason = remediationLifecycleActionBlockedReason("assignWave", lifecycleBlockedContext);
  const executeBlockedReason = remediationLifecycleActionBlockedReason("execute", lifecycleBlockedContext);
  const attestChangeImplementedBlockedReason = remediationLifecycleActionBlockedReason(
    "attestChangeImplemented",
    lifecycleBlockedContext,
  );
  const verifyBlockedReason = remediationLifecycleActionBlockedReason("verify", lifecycleBlockedContext);

  const freshnessLabel = remediationWorkbenchFreshnessLabel({
    lastRefreshedAt,
    refreshing: loading,
  });
  const staleCue = remediationWorkbenchDataStaleCue(lastRefreshedAt, nowMs);
  const loadRecovery = errorRecoveryContractForScenario("api-problem", {
    failureSummary: "Remediation instances could not be loaded.",
    productLineId: productLine,
  });

  const scopeStatusBadge = useMemo(() => {
    if (urlCloudResourceId.length > 0 || urlFindingId.length > 0) {
      return (
        <StatusTag
          kind="ready"
          label={GOVERNANCE_INFRASTRUCTURE_TERRAFORM_SCOPE_SCOPED_LABEL}
          data-testid="infra-remediation-scope-status"
        />
      );
    }

    return (
      <StatusTag
        kind="needs-attention"
        label={GOVERNANCE_INFRASTRUCTURE_TERRAFORM_SCOPE_NOT_SCOPED_LABEL}
        data-testid="infra-remediation-scope-status"
      />
    );
  }, [urlCloudResourceId, urlFindingId]);

  const workbenchScopeLabel = useMemo(() => {
    if (urlCloudResourceId.length > 0 && urlFindingId.length > 0) {
      return "Resource + finding scoped remediation instances";
    }

    if (urlCloudResourceId.length > 0) {
      return "Resource scoped remediation instances";
    }

    if (urlFindingId.length > 0) {
      return "Finding scoped remediation instances";
    }

    return "Remediation instances · current workspace scope";
  }, [urlCloudResourceId, urlFindingId]);

  const workbenchSelectionLabel = useMemo(() => {
    if (selectedInstanceId.length === 0) {
      return null;
    }

    const selectedInstance = visibleInstances.find((instance) => instance.instanceId === selectedInstanceId);

    if (selectedInstance == null) {
      return `Instance ${selectedInstanceId.slice(0, 8)}…`;
    }

    return `${selectedInstance.patternKey} · ${selectedInstance.status}`;
  }, [selectedInstanceId, visibleInstances]);

  const onBoardKeyDown = useCallback(
    (event: KeyboardEvent) => {
      if (flatBoardInstances.length === 0) {
        return;
      }

      if (event.key === "j" || event.key === "ArrowDown") {
        event.preventDefault();
        const nextIndex = Math.min(focusedBoardIndex + 1, flatBoardInstances.length - 1);
        const nextInstance = flatBoardInstances[nextIndex];

        if (nextInstance !== undefined) {
          setFocusedBoardIndex(nextIndex);
          setSelectedInstanceId(nextInstance.instanceId);
          syncRemediationUrl({ instanceId: nextInstance.instanceId });
        }

        return;
      }

      if (event.key === "k" || event.key === "ArrowUp") {
        event.preventDefault();
        const nextIndex = Math.max(focusedBoardIndex - 1, 0);
        const nextInstance = flatBoardInstances[nextIndex];

        if (nextInstance !== undefined) {
          setFocusedBoardIndex(nextIndex);
          setSelectedInstanceId(nextInstance.instanceId);
          syncRemediationUrl({ instanceId: nextInstance.instanceId });
        }
      }
    },
    [flatBoardInstances, focusedBoardIndex, syncRemediationUrl],
  );

  return (
    <OperatorPageContainer
      variant="full"
      className="py-4"
      data-testid="infra-remediation-workbench"
    >
      <a
        href={`#${GOVERNANCE_INFRASTRUCTURE_REMEDIATION_PRIMARY_CONTENT_ID}`}
        className={HELP_PAGE_LAYOUT.technicalReferenceSkipLink}
      >
        {GOVERNANCE_INFRASTRUCTURE_REMEDIATION_SKIP_LINK_LABEL}
      </a>

      <OperatorPageHeader
        navHref={navHref}
        title={pageTitle}
        subtitle={GOVERNANCE_INFRASTRUCTURE_REMEDIATION_PAGE_LEAD}
        claimDiscipline={GOVERNANCE_INFRASTRUCTURE_REMEDIATION_CLAIM_DISCIPLINE}
        claimDisciplineTestId="infra-remediation-claim-discipline"
        titleTestId="infra-remediation-page-title"
        metadata={
          <div className="flex flex-wrap items-center gap-3">
            <RemediationBreadcrumb />
            {staleCue !== null ? (
              <span data-testid="infra-remediation-stale-cue">
                <StatusTag kind="needs-attention" label={staleCue} />
              </span>
            ) : null}
          </div>
        }
        actions={
          <div className="flex flex-col items-end gap-2">
            <div className="flex flex-wrap items-center justify-end gap-2">
              <InfraEvidenceWorkbenchHeaderActions
                shortcutsTestId="infra-remediation-page-shortcuts"
                shortcuts={REMEDIATION_WORKBENCH_PAGE_SHORTCUTS}
                scopeStatusBadge={scopeStatusBadge}
                extraShortcutHints={
                  <>
                    {" "}
                    <ShortcutHint shortcut="j" />/<ShortcutHint shortcut="k" /> move lifecycle cards.
                  </>
                }
              />
              <RefreshButton
                busy={loading}
                data-testid="infra-remediation-refresh-button"
                onClick={() => void loadWorkbench()}
              />
            </div>
          </div>
        }
      />

      <main
        id={GOVERNANCE_INFRASTRUCTURE_REMEDIATION_PRIMARY_CONTENT_ID}
        className="flex w-full flex-col gap-4 scroll-mt-24 space-y-4"
        data-testid="infra-remediation-primary-content"
      >
      <InfraEvidenceSelectionAnnouncer message={selectionAnnouncement} testId="infra-remediation-selection-announcer" />

      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-remediation-workflow-honesty">
        {REMEDIATION_WORKBENCH_WORKFLOW_HONESTY_LINE}
      </p>

      {isSecureNowProductLine(productLine) ? (
        <>
          <SecureNowCuttingEdgeSubstrateAuto testId="infra-remediation-cutting-edge-substrate" />
          <SecureNowAgentReadinessSubstrateAuto testId="infra-remediation-agent-readiness-substrate" />
        </>
      ) : null}

      {urlSecurityEvidencePathId.length > 0 && (selectedSnapshotId.length > 0 || urlReconcileSnapshotId.length > 0) ? (
        <RemediationFactoryRankedPathAskHandoff
          testId="infra-remediation-ranked-path-ask-handoff"
          snapshotId={selectedSnapshotId.length > 0 ? selectedSnapshotId : urlReconcileSnapshotId}
          securityEvidencePathId={urlSecurityEvidencePathId}
          disabled={partialCapture}
          hubTab="remediation"
          scopeLine={REMEDIATION_WORKBENCH_RANKED_PATH_ASK_SCOPE_LINE}
        />
      ) : null}
      {isSecureNowProductLine(productLine) ? <SecureNowRemediationWorkbenchPartialCaptureStrip /> : null}

      <RemediationWorkbenchContextStrip
        freshnessLabel={freshnessLabel}
        lastRefreshedAt={lastRefreshedAt}
        scopeLabel={workbenchScopeLabel}
        selectionLabel={workbenchSelectionLabel}
        detailAnchorId={REMEDIATION_DETAIL_SECTION_ID}
      />
      {isSecureNowProductLine(productLine) ? <ReviewedPortfolioReportPanel /> : null}

      {urlCloudResourceId.length > 0 ? (
        <section
          className={cnCard}
          data-testid="infra-remediation-resource-scope-banner"
          aria-label="Remediation factory resource scope"
        >
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>
            {buyerPolishedShell ? (
              GOVERNANCE_INFRASTRUCTURE_REMEDIATION_SCOPE_LABEL
            ) : (
              <>
                Showing remediation instances for resource <span className="font-mono text-xs">{urlCloudResourceId}</span>.
              </>
            )}
            {buyerPolishedShell ? "." : null}
          </p>
          {buyerPolishedShell ? (
            <CollapsibleSection
              title="Resource id"
              sectionTestId="infra-remediation-resource-id-disclosure"
              summaryLine="Cloud resource UUID from the scoped link"
              open={remediationResourceIdOpen}
              onToggle={setRemediationResourceIdOpen}
            >
              <p className={cn("m-0 font-mono text-xs break-all text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                {urlCloudResourceId}
              </p>
            </CollapsibleSection>
          ) : null}
          {(auditScope != null || resourceHub?.auditLineageLink.available === false || hasStaleAuditUrlParams) ? (
            <WorkbenchAuditLineageStatus
              auditScope={auditScope}
              hub={resourceHub}
              cloudResourceId={urlCloudResourceId}
              currentSearch={searchParams.toString()}
              snapshotId={remediationSnapshotId}
              runId={urlReconcileRunId}
              activeTab="remediation"
              hasStaleAuditUrlParams={hasStaleAuditUrlParams}
              auditControlOptions={auditControlOptions}
              onAuditControlChange={onAuditControlChange}
              provenanceTestId="infra-remediation-audit-provenance"
              unavailableTestId="infra-remediation-audit-unavailable"
            />
          ) : null}
          <WorkbenchHubScopeLinks
            cloudResourceId={urlCloudResourceId}
            primaryTab="remediation"
            primaryHref={buildResourceHubWorkbenchHref({
              cloudResourceId: urlCloudResourceId,
              tab: "remediation",
              ...workbenchHubScopePatch,
            })}
            primaryTestId="infra-remediation-open-primary-hub"
            siblingTestIdPrefix="infra-remediation"
            scopePatch={workbenchHubScopePatch}
            siblingTabs={["findings", "drift", "terraform"]}
            includeAuditTab={auditScope != null}
            extraLinks={remediationScopeExtraLinks}
          />
        </section>
      ) : null}

      {urlFindingId.length > 0 ? (
        <section
          className={cnCard}
          data-testid="infra-remediation-finding-scope-banner"
          aria-label="Remediation factory finding scope"
        >
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>
            {buyerPolishedShell ? (
              <>
                {GOVERNANCE_INFRASTRUCTURE_REMEDIATION_FINDING_SCOPE_LABEL}.
              </>
            ) : (
              <>
                Linked from finding <span className="font-mono text-xs">{urlFindingId}</span>.
              </>
            )}
            {findingScopedInstance == null
              ? " No remediation instance exists yet — use Match + create below."
              : " Matching remediation instance is selected on the board."}
          </p>
          {buyerPolishedShell ? (
            <CollapsibleSection
              title="Finding id"
              sectionTestId="infra-remediation-finding-id-disclosure"
              summaryLine="Operational finding UUID from the scoped link"
              open={remediationFindingIdOpen}
              onToggle={setRemediationFindingIdOpen}
            >
              <p className={cn("m-0 font-mono text-xs break-all text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                {urlFindingId}
              </p>
            </CollapsibleSection>
          ) : null}
          {urlCloudResourceId.length > 0 ? (
            <>
              <Link
                className="mt-2 inline-block text-sm text-al-link hover:underline"
                href={buildResourceHubWorkbenchHref({
                  cloudResourceId: urlCloudResourceId,
                  tab: "findings",
                  snapshotId: urlReconcileSnapshotId.length > 0 ? urlReconcileSnapshotId : null,
                  ...workbenchHubScopePatch,
                })}
                data-testid="infra-remediation-finding-open-findings-hub"
              >
                Open findings in resource hub
              </Link>
              <Link
                className="mt-2 ml-4 inline-block text-sm text-al-link hover:underline"
                href={buildResourceHubWorkbenchHref({
                  cloudResourceId: urlCloudResourceId,
                  tab: "terraform",
                  snapshotId: urlReconcileSnapshotId.length > 0 ? urlReconcileSnapshotId : null,
                  ...workbenchHubScopePatch,
                })}
                data-testid="infra-remediation-finding-open-terraform-hub"
              >
                Open terraform mapping in resource hub
              </Link>
            </>
          ) : null}
        </section>
      ) : null}

      {showPilotStopFindingItsmExport ? (
        <section
          className={cnCard}
          data-testid="infra-remediation-pilot-stop-finding-itsm-export"
          aria-labelledby="infra-remediation-pilot-stop-finding-itsm-export-heading"
        >
          <h2
            id="infra-remediation-pilot-stop-finding-itsm-export-heading"
            className={cn("m-0", OPERATOR_TYPOGRAPHY.sectionTitle)}
          >
            Pilot Stop — finding ITSM export draft
          </h2>
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>{SECURENOW_PILOT_STOP_ITSM_FINDING_EXPORT_DRAFT_DISCIPLINE}</p>
          <div className="space-y-2 pt-2">
            <Label htmlFor="infra-remediation-pilot-stop-itsm-draft-body">Draft body (paste into the ticket if needed)</Label>
            <Textarea
              id="infra-remediation-pilot-stop-itsm-draft-body"
              readOnly
              value={pilotStopFindingItsmDraftBody}
              rows={4}
              data-testid="infra-remediation-pilot-stop-itsm-draft-body"
            />
          </div>
          <div className="flex flex-wrap items-center gap-3 pt-3">
            <ItsmOutboundCreateIssueDialog findingId={urlFindingId} prominent />
          </div>
        </section>
      ) : null}

      <section className="grid gap-3 md:grid-cols-3" aria-label="Remediation factory metrics">
        <div className={cnCard}>
          <p className={OPERATOR_TYPOGRAPHY.helper}>Open findings</p>
          <p className={OPERATOR_TYPOGRAPHY.sectionTitle}>{summaryOpenFindings}</p>
        </div>
        <div className={cnCard}>
          <p className={OPERATOR_TYPOGRAPHY.helper}>Remediated this week</p>
          <p className={OPERATOR_TYPOGRAPHY.sectionTitle}>{summaryRemediatedWeek}</p>
        </div>
        <div className={cnCard}>
          <p className={OPERATOR_TYPOGRAPHY.helper}>Preflight blocked</p>
          <p className={OPERATOR_TYPOGRAPHY.sectionTitle}>{summaryBlocked}</p>
        </div>
      </section>

      {secondOrderPlanningAdvisory && secondOrderPlanningAdvisory.verdict !== "not_reviewed" ? (
        <section className={cnCard} aria-label="Second-order operational planning advisory">
          <h2 className={OPERATOR_TYPOGRAPHY.sectionTitle}>Second-order operational risk</h2>
          <p className={OPERATOR_TYPOGRAPHY.helper}>
            Reviewed contingency planning only. This does not approve or execute remediation.
          </p>
          <p>
            {secondOrderPlanningAdvisory.verdict === "eligible"
              ? "Modeled second-order checks passed within the reviewed evidence."
              : secondOrderPlanningAdvisory.verdict === "blocked"
                ? "Approval is blocked: correlated contingency failure exceeds reviewed operational bounds."
                : secondOrderPlanningAdvisory.verdict === "hold"
                  ? "Approval is on hold until second-order evidence gaps are resolved."
                  : "Second-order operational review is inconclusive within the reviewed model."}
          </p>
          {secondOrderPlanningAdvisory.reasons.length ? (
            <ul className="list-disc pl-5" aria-label="Second-order review reasons">
              {secondOrderPlanningAdvisory.reasons.map((reason, index) => (
                <li key={`${index}:${reason}`}>{reason}</li>
              ))}
            </ul>
          ) : null}
        </section>
      ) : null}

      {portfolioAdvisory ? (
        <section className={cnCard} aria-label="Portfolio planning advisory">
          <h2 className={OPERATOR_TYPOGRAPHY.sectionTitle}>Portfolio planning advisory</h2>
          <p className={OPERATOR_TYPOGRAPHY.helper}>Planning only. This does not approve or start remediation.</p>
          {portfolioAdvisory.stagedAlternative ? (
            <>
              <p>Feasible staged alternative within the reviewed model. {portfolioAdvisory.stagedAlternative.actionCount} actions
                and up to {portfolioAdvisory.stagedAlternative.worstCaseServiceSeconds} service-seconds of modeled disruption.</p>
              <ol className="list-decimal pl-5" aria-label="Modeled stage order">
                {portfolioAdvisory.stagedAlternative.stageIds.map((stage) => <li key={stage}>{stage}</li>)}
              </ol>
            </>
          ) : (
            <p>{portfolioAdvisory.status === "insufficient_evidence" ? "Insufficient reviewed evidence to recommend a plan."
              : portfolioAdvisory.status === "infeasible_within_modeled_bounds" ? "No feasible alternative within the reviewed bounds."
                : "No feasible staged alternative in this review."}</p>
          )}
          {portfolioAdvisory.evidenceGaps.length ? (
            <ul className="list-disc pl-5" aria-label="Evidence still needed">
              {portfolioAdvisory.evidenceGaps.map((gap) => <li key={gap}>{gap.replace(/[_-]/g, " ")}</li>)}
            </ul>
          ) : null}
        </section>
      ) : null}

      {diagramReconcileHref != null ? (
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>
          <Link className="text-al-link hover:underline" href={diagramReconcileHref}>
            Open diagram reconciliation for the originating conflict row
          </Link>
        </p>
      ) : null}

      {remediationAskHref != null ? (
        <Button asChild variant="outline" size="sm" data-testid="infra-remediation-open-ask">
          <Link href={remediationAskHref}>Ask about this remediation scope</Link>
        </Button>
      ) : null}

      <section className={cn("grid gap-3", cnCard)} aria-label="Create remediation instance">
        <h2 className={OPERATOR_TYPOGRAPHY.sectionTitle}>Create from finding</h2>
        <div className="flex flex-wrap gap-2">
          {buyerPolishedShell ? (
            <div className="grid min-w-[280px] flex-1 gap-2">
              <Label htmlFor="infra-remediation-finding-id">{GOVERNANCE_INFRASTRUCTURE_REMEDIATION_FINDING_ID_LABEL}</Label>
              <Input
                id="infra-remediation-finding-id"
                data-testid="infra-remediation-finding-id"
                value={findingIdInput}
                onChange={(event) => setFindingIdInput(event.target.value)}
                placeholder="00000000-0000-0000-0000-000000000000"
              />
            </div>
          ) : (
            <input
              className={cn("min-w-[280px] flex-1 text-sm", cnField)}
              data-testid="infra-remediation-finding-id"
              value={findingIdInput}
              onChange={(event) => setFindingIdInput(event.target.value)}
              placeholder="Operational finding id"
            />
          )}
          <Button
            type="button"
            size="sm"
            variant="primary"
            data-testid="infra-remediation-create"
            disabled={actionBusy || findingIdInput.trim().length === 0}
            aria-describedby={createBlockedReason ? "infra-remediation-create-blocked-reason" : undefined}
            onClick={() => void runCreateFromFinding()}
          >
            {pendingAction === "create" ? "Creating instance…" : "Match + create instance"}
          </Button>
        </div>
        <WhyDisabledCtaHint
          id="infra-remediation-create-blocked-reason"
          reason={createBlockedReason ? { kind: "incomplete-input", message: createBlockedReason } : null}
          testId="infra-remediation-create-blocked-reason"
        />
        {rankedFindings.length > 0 ? (
          <div className="flex flex-wrap gap-2">
            {rankedFindings.slice(0, 3).map((finding) => (
              <Button
                key={finding.findingId}
                type="button"
                variant="outline"
                size="sm"
                onClick={() => setFindingIdInput(finding.findingId)}
              >
                Use ranked finding {finding.findingId.slice(0, 8)}…
              </Button>
            ))}
          </div>
        ) : null}
      </section>

      {deepLinkedInstanceMissing ? (
        <p
          className={cn("m-0 text-sm text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="infra-remediation-instance-deep-link-missing"
          role="status"
        >
          The linked remediation instance is not in the current factory scope
          {urlCloudResourceId.length > 0 ? " for this scoped resource" : ""}.
        </p>
      ) : null}

      {loadError != null ? (
        buyerPolishedShell ? (
          <div className="space-y-2" data-testid="infra-remediation-load-error-panel" role="alert">
            <OperatorSectionLoadFailure
              message={`${GOVERNANCE_INFRASTRUCTURE_REMEDIATION_LOAD_ERROR_TITLE} ${loadError}`}
              onRetry={() => void loadWorkbench()}
              retrying={loading}
              testId="infra-remediation-load-error-panel"
            />
            <OperatorErrorRecoveryContract presentation={loadRecovery} />
          </div>
        ) : (
          <div className="space-y-2" data-testid="infra-remediation-load-error-panel" role="alert">
            <OperatorSectionLoadFailure
              message={loadError}
              onRetry={() => void loadWorkbench()}
              retrying={loading}
              testId="infra-remediation-load-error-panel"
            />
            <OperatorErrorRecoveryContract presentation={loadRecovery} />
          </div>
        )
      ) : null}

      {loading ? (
        <p className={cn("m-0 inline-flex items-center gap-2", OPERATOR_TYPOGRAPHY.helper)}>
          <Loader2 className="h-4 w-4 animate-spin" aria-hidden />
          Loading remediation factory…
        </p>
      ) : (
        <>
          {urlStatus.length > 0 && urlWaveId.length > 0 ? (
            <RemediationWorkbenchActiveFiltersSummaryLine
              statusLabel={(() => {
                const parsedStatus = parseRemediationInstanceStatusFilter(urlStatus);

                if (parsedStatus == null) {
                  return urlStatus;
                }

                return remediationInstanceStatusLabel(parsedStatus);
              })()}
              waveId={urlWaveId}
            />
          ) : null}
          {urlStatus.length > 0 ? (
            <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-remediation-status-filter">
              {(() => {
                const parsedStatus = parseRemediationInstanceStatusFilter(urlStatus);

                if (parsedStatus == null) {
                  return "Status filter was not recognized; showing all instances in scope.";
                }

                return `Showing remediation instances with status: ${remediationInstanceStatusLabel(parsedStatus)}.`;
              })()}
            </p>
          ) : null}
          {urlStatus.length > 0 && instances.length > 0 && instancesAfterStatusFilter.length === 0 ? (
            <div className="space-y-2" data-testid="infra-remediation-status-filter-empty">
              <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-remediation-status-filter-empty-not-failure">
                {REMEDIATION_WORKBENCH_STATUS_FILTER_EMPTY_NOT_LOAD_FAILURE_LINE}
              </p>
              <Link
                className="text-al-link hover:underline"
                href={remediationWorkbenchHrefFromSearch(searchParams, { status: null })}
                data-testid="infra-remediation-status-filter-clear"
              >
                Clear status filter
              </Link>
              {isSecureNowProductLine(productLine) ? <RemediationWorkbenchStatusFilterEmptyPartialHonesty /> : null}
            </div>
          ) : null}
          {urlWaveId.length > 0 ? (
            <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-remediation-wave-filter">
              Showing remediation instances in wave {urlWaveId}.
            </p>
          ) : null}
          {urlStatus.length > 0
          && urlWaveId.length > 0
          && instances.length > 0
          && visibleInstances.length === 0 ? (
            <div className="space-y-2" data-testid="infra-remediation-combined-filter-empty">
              <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-remediation-combined-filter-empty-not-failure">
                {REMEDIATION_WORKBENCH_COMBINED_FILTER_EMPTY_NOT_LOAD_FAILURE_LINE}
              </p>
              <Link
                className="text-al-link hover:underline"
                href={remediationWorkbenchHrefFromSearch(searchParams, { status: null, waveId: null })}
                data-testid="infra-remediation-combined-filter-clear"
              >
                Clear status and wave filters
              </Link>
              {isSecureNowProductLine(productLine) ? <RemediationWorkbenchCombinedFilterEmptyPartialHonesty /> : null}
            </div>
          ) : null}
          {urlWaveId.length > 0
          && urlStatus.length === 0
          && instancesAfterStatusFilter.length > 0
          && visibleInstances.length === 0 ? (
            <div className="space-y-2" data-testid="infra-remediation-wave-filter-empty">
              <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-remediation-wave-filter-empty-not-failure">
                {REMEDIATION_WORKBENCH_WAVE_FILTER_EMPTY_NOT_LOAD_FAILURE_LINE}
              </p>
              <Link
                className="text-al-link hover:underline"
                href={remediationWorkbenchHrefFromSearch(searchParams, { waveId: null })}
                data-testid="infra-remediation-wave-filter-clear"
              >
                Clear wave filter
              </Link>
              {isSecureNowProductLine(productLine) ? <RemediationWorkbenchWaveFilterEmptyPartialHonesty /> : null}
            </div>
          ) : null}
          <section
            className="grid gap-3 xl:grid-cols-8"
            aria-label="Remediation instance lifecycle board"
            data-testid="infra-remediation-board"
            ref={boardNavRef}
            tabIndex={flatBoardInstances.length > 0 ? 0 : undefined}
            onKeyDown={onBoardKeyDown}
          >
            {REMEDIATION_WORKBENCH_COLUMNS.map((column) => (
              <div key={column.id} className={cn("p-3", cnCard)} data-testid={`infra-remediation-column-${column.id}`}>
                <h3 className={OPERATOR_TYPOGRAPHY.sectionTitle}>{column.label}</h3>
                <ul className="m-0 grid gap-2 p-0">
                  {(groupedInstances.get(column.id) ?? []).map((instance) => {
                    const flatIndex = flatBoardInstances.findIndex((row) => row.instanceId === instance.instanceId);
                    const isFocused = flatIndex === focusedBoardIndex;

                    return (
                    <li key={instance.instanceId}>
                      <button
                        type="button"
                        className={cn(
                          "w-full rounded-md border border-neutral-200 px-2 py-2 text-left text-sm hover:bg-neutral-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[var(--al-accent-border-focus)] dark:border-neutral-800 dark:hover:bg-neutral-900",
                          selectedInstanceId === instance.instanceId ? "bg-neutral-100 dark:bg-neutral-900/40" : undefined,
                          isFocused ? "ring-1 ring-inset ring-neutral-400" : undefined,
                        )}
                        data-testid={`infra-remediation-card-${instance.instanceId}`}
                        aria-selected={selectedInstanceId === instance.instanceId}
                        onClick={() => {
                          setSelectedInstanceId(instance.instanceId);
                          syncRemediationUrl({ instanceId: instance.instanceId });
                        }}
                        onKeyDown={(event) =>
                          activateSelectableCard(event, () => {
                            setSelectedInstanceId(instance.instanceId);
                            syncRemediationUrl({ instanceId: instance.instanceId });
                          })
                        }
                      >
                        <div className="font-medium">{instance.patternKey}</div>
                        <div className="text-xs text-al-text-secondary">
                          {remediationInstanceStatusLabel(instance.status)}
                        </div>
                      </button>
                    </li>
                    );
                  })}
                </ul>
              </div>
            ))}
          </section>
        </>
      )}

      {selectedInstanceId.length > 0 ? (
        <section
          id={REMEDIATION_DETAIL_SECTION_ID}
          className={cn("grid gap-4", cnCard)}
          aria-label="Remediation instance detail"
          data-testid="infra-remediation-detail"
        >
          {detailLoading || detail == null ? (
            <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>Loading instance detail…</p>
          ) : (
            <>
              <div className="flex flex-wrap items-center gap-2">
                <h2 className={OPERATOR_TYPOGRAPHY.sectionTitle}>{detail.instance.patternKey}</h2>
                <StatusTag kind="in-progress" label={remediationInstanceStatusLabel(detail.instance.status)} />
              </div>

              {detail.timingAdvisory != null ? (
                <div className="grid gap-1 text-sm" data-testid="infra-remediation-timing-advisory">
                  <h3 className="m-0 font-medium">Timing and rollback advice</h3>
                  <p className="m-0">{detail.timingAdvisory.recommendation}</p>
                  <p className="m-0">
                    {detail.timingAdvisory.timingAndRollbackReady
                      ? "Timing and rollback were ready for review at the last check."
                      : detail.timingAdvisory.rollback === "Expired"
                        ? "Rollback rehearsal evidence expired. Refresh it before relying on readiness."
                        : "Timing and rollback are not verified as ready for review."}
                  </p>
                </div>
              ) : null}

              {detail.finding != null ? (
                <dl className="grid gap-2 text-sm">
                  <div>
                    <dt className="font-medium">Finding</dt>
                    <dd>{detail.finding.title}</dd>
                  </div>
                  <div>
                    <dt className="font-medium">Severity</dt>
                    <dd>{detail.finding.severity ?? "Severity was not stored."}</dd>
                  </div>
                  {detail.finding.cloudResourceId != null ? (
                    <div>
                      <dt className="font-medium">Resource hub</dt>
                      <dd>
                        <Link
                          className="text-al-link hover:underline"
                          href={buildResourceHubWorkbenchHref({
                            cloudResourceId: detail.finding.cloudResourceId,
                            tab: "remediation",
                            ...workbenchHubScopePatch,
                          })}
                        >
                          {formatResourceHubTabViewLabel("remediation")}
                        </Link>
                      </dd>
                    </div>
                  ) : null}
                  {detail.finding.controlId != null && detail.finding.controlId.trim().length > 0 ? (
                    <div>
                      <dt className="font-medium">Framework control</dt>
                      <dd>
                        <Link
                          className="text-al-link hover:underline"
                          href={`${auditEvidencePathForProductLine(productLine)}?controlId=${encodeURIComponent(detail.finding.controlId)}`}
                          data-testid="infra-remediation-open-audit-evidence"
                        >
                          Open Audit evidence for {detail.finding.controlId}
                        </Link>
                      </dd>
                    </div>
                  ) : null}
                </dl>
              ) : null}

              {(detail.verifiedRemediationAssociations?.length ?? 0) > 0 ? (
                <dl
                  className="grid gap-3 text-sm"
                  data-testid="infra-remediation-verified-associations"
                >
                  {detail.verifiedRemediationAssociations.map((association) => (
                    <div
                      key={association.associationId.length > 0 ? association.associationId : association.instanceId}
                      className="grid gap-2 rounded-md border border-neutral-200 p-3 dark:border-neutral-800"
                    >
                      <div>
                        <dt className="font-medium">Framework control</dt>
                        <dd className="font-mono text-xs break-all">
                          {association.assessmentId != null ? (
                            <Link
                              className="text-al-link hover:underline"
                              href={`${auditEvidencePathForProductLine(productLine)}?controlId=${encodeURIComponent(association.controlId)}`}
                              data-testid="infra-remediation-association-audit-evidence"
                            >
                              {association.controlId}
                            </Link>
                          ) : (
                            association.controlId
                          )}
                        </dd>
                      </div>
                      <div>
                        <dt className="font-medium">Recorded verification snapshot</dt>
                        <dd
                          className="font-mono text-xs break-all"
                          data-testid="infra-remediation-association-verification-snapshot"
                        >
                          {association.verificationSnapshotId}
                        </dd>
                        <dd className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
                          This recorded check does not verify a newer deployment.
                          {selectedSnapshotId && selectedSnapshotId !== association.verificationSnapshotId
                            ? " It does not cover the selected inventory snapshot."
                            : " Check the current deployment before relying on this result."}
                        </dd>
                      </div>
                    </div>
                  ))}
                </dl>
              ) : null}

              {detail.activeMatch != null ? (
                <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>
                  Match: {detail.activeMatch.matchKind} — {detail.activeMatch.explainText}
                </p>
              ) : null}

              {buyerPolishedShell ? (
                <div className="grid max-w-md gap-2">
                  <Label htmlFor="infra-remediation-snapshot-picker">{GOVERNANCE_INFRASTRUCTURE_REMEDIATION_SNAPSHOT_LABEL}</Label>
                  <select
                    id="infra-remediation-snapshot-picker"
                    className={cnField}
                    data-testid="infra-remediation-snapshot-picker"
                    value={selectedSnapshotId}
                    onChange={(event) => setSelectedSnapshotId(event.target.value)}
                  >
                    {snapshotOptions.map((snapshot) => (
                      <option key={snapshot.snapshotId} value={snapshot.snapshotId}>
                        {formatInfraEvidenceSnapshotLabel(snapshot)}
                      </option>
                    ))}
                  </select>
                </div>
              ) : (
                <label className="grid max-w-md gap-1 text-sm">
                  <span className="font-medium">Inventory snapshot</span>
                  <select
                    className={cnField}
                    data-testid="infra-remediation-snapshot-picker"
                    value={selectedSnapshotId}
                    onChange={(event) => setSelectedSnapshotId(event.target.value)}
                  >
                    {snapshotOptions.map((snapshot) => (
                      <option key={snapshot.snapshotId} value={snapshot.snapshotId}>
                        {formatInfraEvidenceSnapshotLabel(snapshot)}
                      </option>
                    ))}
                  </select>
                </label>
              )}

              {selectedStatus === "Executed" && executionSnapshotId != null ? (
                buyerPolishedShell ? (
                  <CollapsibleSection
                    title="Verify snapshot hint"
                    sectionTestId="infra-remediation-verify-hint-disclosure"
                    summaryLine="Execution snapshot excluded from verify picker"
                    open={remediationVerifyHintOpen}
                    onToggle={setRemediationVerifyHintOpen}
                  >
                    <p className={cn("m-0 text-sm text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-remediation-verify-hint">
                      Verify requires a snapshot captured after execute ({executionSnapshotId.slice(0, 8)}…). Execution
                      snapshot is excluded from the picker.
                    </p>
                  </CollapsibleSection>
                ) : (
                  <p className={cn("m-0 text-sm", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-remediation-verify-hint">
                    Verify requires a snapshot captured after execute ({executionSnapshotId.slice(0, 8)}…). Execution
                    snapshot is excluded from the picker.
                  </p>
                )
              ) : null}

              <div className="flex flex-wrap gap-2">
                <Button
                  type="button"
                  size="sm"
                  variant="primary"
                  data-testid="infra-remediation-preflight"
                  disabled={preflightBlockedReason !== null}
                  aria-describedby={preflightBlockedReason ? "infra-remediation-preflight-blocked-reason" : undefined}
                  onClick={() =>
                    void runLifecycleAction("preflight", () =>
                      runRemediationPreflight(detail.instance.instanceId, selectedSnapshotId),
                    )
                  }
                >
                  {pendingAction === "preflight" ? "Running preflight…" : "Run preflight"}
                </Button>
                <Button
                  type="button"
                  size="sm"
                  data-testid="infra-remediation-approve"
                  disabled={actionBusy || transitionsBlocked || selectedStatus == null || !canApproveRemediationInstance(selectedStatus)}
                  aria-describedby={approveBlockedReason ? "infra-remediation-approve-blocked-reason" : undefined}
                  onClick={() => void runLifecycleAction("approve", () => approveRemediationInstance(detail.instance.instanceId))}
                >
                  {pendingAction === "approve" ? "Approving…" : "Approve"}
                </Button>
                <label className="inline-flex items-center gap-2 text-sm">
                  <span>Wave</span>
                  <select
                    className={cn("px-2 py-1", cnField)}
                    value={selectedWaveId}
                    onChange={(event) => setSelectedWaveId(event.target.value)}
                  >
                    {waves.map((wave) => (
                      <option key={wave.waveId} value={wave.waveId}>{wave.name}</option>
                    ))}
                  </select>
                </label>
                <Button
                  type="button"
                  size="sm"
                  data-testid="infra-remediation-assign-wave"
                  disabled={actionBusy || transitionsBlocked || selectedStatus == null || !canAssignRemediationWave(selectedStatus) || selectedWaveId.length === 0}
                  aria-describedby={assignWaveBlockedReason ? "infra-remediation-assign-wave-blocked-reason" : undefined}
                  onClick={() =>
                    void runLifecycleAction("assignWave", () =>
                      assignRemediationWave(detail.instance.instanceId, selectedWaveId),
                    )
                  }
                >
                  {pendingAction === "assignWave" ? "Assigning wave…" : "Assign wave"}
                </Button>
                <Button
                  type="button"
                  size="sm"
                  data-testid="infra-remediation-execute"
                  disabled={actionBusy || transitionsBlocked || selectedStatus == null || !canExecuteRemediationInstance(selectedStatus)}
                  aria-describedby={executeBlockedReason ? "infra-remediation-execute-blocked-reason" : undefined}
                  onClick={() =>
                    void runLifecycleAction("execute", () =>
                      executeRemediationInstance(detail.instance.instanceId, selectedSnapshotId),
                    )
                  }
                >
                  {pendingAction === "execute" ? "Executing…" : "Execute (emit advisory)"}
                </Button>
                {selectedStatus != null && canAttestChangeImplemented(selectedStatus) ? (
                  <Button
                    type="button"
                    size="sm"
                    data-testid="infra-remediation-attest-change-implemented"
                    disabled={actionBusy || transitionsBlocked}
                    aria-describedby={
                      attestChangeImplementedBlockedReason
                        ? "infra-remediation-attest-change-implemented-blocked-reason"
                        : undefined
                    }
                    onClick={() =>
                      void runLifecycleAction("attestChangeImplemented", () =>
                        attestChangeImplemented(detail.instance.instanceId),
                      )
                    }
                  >
                    {pendingAction === "attestChangeImplemented" ? "Attesting…" : "Attest change implemented"}
                  </Button>
                ) : null}
                <Button
                  type="button"
                  size="sm"
                  data-testid="infra-remediation-verify"
                  disabled={actionBusy || transitionsBlocked || selectedStatus == null || !canVerifyRemediationInstance(selectedStatus)}
                  aria-describedby={verifyBlockedReason ? "infra-remediation-verify-blocked-reason" : undefined}
                  onClick={() =>
                    void runLifecycleAction("verify", () =>
                      verifyRemediationInstance(detail.instance.instanceId, selectedSnapshotId),
                    )
                  }
                >
                  {pendingAction === "verify" ? "Verifying…" : "Verify"}
                </Button>
                {selectedStatus != null && canCloseRemediationInstance(selectedStatus) ? (
                  <Button
                    type="button"
                    size="sm"
                    variant="outline"
                    data-testid="infra-remediation-close"
                    disabled={actionBusy}
                    onClick={() =>
                      void runLifecycleAction("close", () => closeRemediationInstance(detail.instance.instanceId))
                    }
                  >
                    {pendingAction === "close" ? "Closing…" : "Close"}
                  </Button>
                ) : null}
              </div>
              <p
                className={cn("m-0 text-sm", OPERATOR_TYPOGRAPHY.helper)}
                data-testid="infra-remediation-execute-advisory-honesty"
              >
                {REMEDIATION_WORKBENCH_EXECUTE_ADVISORY_HONESTY_LINE}
              </p>
              <p
                className={cn("m-0 text-sm", OPERATOR_TYPOGRAPHY.helper)}
                data-testid="infra-remediation-regional-capacity-unverified"
              >
                Regional capacity is unverified here. Collect current capacity evidence for the target region
                before treating this recommendation as feasible. Inventory does not establish available capacity.
              </p>
              {isSecureNowProductLine(productLine) && partialCapture ? (
                <p
                  className={cn("m-0 text-sm", OPERATOR_TYPOGRAPHY.helper)}
                  data-testid="infra-remediation-execute-partial-capture-honesty"
                >
                  {REMEDIATION_WORKBENCH_EXECUTE_PARTIAL_CAPTURE_LINE}
                </p>
              ) : null}
              {buyerPolishedShell ? (
                <div className="space-y-1">
                  <WhyDisabledCtaHint
                    id="infra-remediation-preflight-blocked-reason"
                    reason={preflightBlockedReason ? { kind: "policy", message: preflightBlockedReason } : null}
                    testId="infra-remediation-preflight-blocked-reason"
                  />
                  <WhyDisabledCtaHint
                    id="infra-remediation-approve-blocked-reason"
                    reason={approveBlockedReason ? { kind: "policy", message: approveBlockedReason } : null}
                    testId="infra-remediation-approve-blocked-reason"
                  />
                  <WhyDisabledCtaHint
                    id="infra-remediation-assign-wave-blocked-reason"
                    reason={assignWaveBlockedReason ? { kind: "policy", message: assignWaveBlockedReason } : null}
                    testId="infra-remediation-assign-wave-blocked-reason"
                  />
                  <WhyDisabledCtaHint
                    id="infra-remediation-execute-blocked-reason"
                    reason={executeBlockedReason ? { kind: "policy", message: executeBlockedReason } : null}
                    testId="infra-remediation-execute-blocked-reason"
                  />
                  {selectedStatus === "Executed" ? (
                    <WhyDisabledCtaHint
                      id="infra-remediation-attest-change-implemented-blocked-reason"
                      reason={
                        attestChangeImplementedBlockedReason
                          ? { kind: "policy", message: attestChangeImplementedBlockedReason }
                          : null
                      }
                      testId="infra-remediation-attest-change-implemented-blocked-reason"
                    />
                  ) : null}
                  <WhyDisabledCtaHint
                    id="infra-remediation-verify-blocked-reason"
                    reason={verifyBlockedReason ? { kind: "policy", message: verifyBlockedReason } : null}
                    testId="infra-remediation-verify-blocked-reason"
                  />
                </div>
              ) : null}

              <p className={cn("m-0 rounded-md border border-amber-300 bg-amber-50 px-3 py-2 text-sm text-amber-950 dark:border-amber-700 dark:bg-amber-950/40 dark:text-amber-100", OPERATOR_TYPOGRAPHY.helper)} data-testid="infra-remediation-execute-disclaimer">
                {REMEDIATION_EXECUTE_DISCLAIMER}
              </p>

              {detail.evidence.length > 0 ? (
                <div className="grid gap-2">
                  <h3 className={OPERATOR_TYPOGRAPHY.sectionTitle}>Advisory evidence</h3>
                  {detail.evidence.map((item) => (
                    <pre
                      key={item.evidenceId}
                      className="overflow-x-auto rounded-md border border-neutral-200 bg-neutral-50 p-2 text-xs dark:border-neutral-800 dark:bg-neutral-900/40"
                      data-testid={`infra-remediation-evidence-${item.phase}`}
                    >
                      {item.payloadJson}
                    </pre>
                  ))}
                </div>
              ) : null}
            </>
          )}
        </section>
      ) : null}

      <section id={REMEDIATION_WAVES_SECTION_ID} className={cnCard} aria-label={REMEDIATION_WAVES_HEADING}>
        <h2 className={OPERATOR_TYPOGRAPHY.sectionTitle}>{REMEDIATION_WAVES_HEADING}</h2>
        {wavePlanner.length === 0 ? (
          <div className="space-y-1">
            <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
              {productLine === "security" ? SECURENOW_REMEDIATION_WAVES_EMPTY_LABEL : REMEDIATION_WAVES_EMPTY_LABEL}
            </p>
            <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>{REMEDIATION_WAVES_EMPTY_HELPER}</p>
            {isSecureNowProductLine(productLine) ? <RemediationWorkbenchWavesEmptyPartialHonesty /> : null}
          </div>
        ) : (
          <ul className="m-0 grid gap-2 pl-5">
            {wavePlanner.map((wave) => (
              <li key={wave.waveId}>
                <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>
                  {formatRemediationWaveMembershipLine(wave.name, wave.memberCount)}{" "}
                  <Link
                    className="text-al-link hover:underline"
                    href={remediationWorkbenchHrefFromSearch(searchParams, { waveId: wave.waveId })}
                    data-testid={`infra-remediation-wave-filter-link-${wave.waveId}`}
                  >
                    Filter board to this wave
                  </Link>
                </p>
                {wave.targetSize != null ? (
                  <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>{formatRemediationWaveCapLine(wave.targetSize)}</p>
                ) : null}
              </li>
            ))}
          </ul>
        )}
      </section>

      {actionMessage != null ? (
        <p className={cn("m-0 text-sm text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} role="status">{actionMessage}</p>
      ) : null}

        {buyerPolishedShell ? <RemediationClaimOrientationStrip /> : null}
      </main>
    </OperatorPageContainer>
  );
}
