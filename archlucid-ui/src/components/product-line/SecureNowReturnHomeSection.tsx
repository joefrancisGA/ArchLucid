"use client";

import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { useEffect, useState } from "react";

import { SecureNowHomeDestinationSection } from "@/components/product-line/SecureNowHomeDestinationSection";
import { SecureNowWorkspaceApiUnreachableNotice } from "@/components/product-line/SecureNowWorkspaceApiUnreachableNotice";
import { useSecureNowCollectionSetupInput } from "@/hooks/use-securenow-collection-setup-input";
import { useOperatorScopeQueryKey } from "@/hooks/use-operator-scope-query-key";
import { isSecureNowCollectionSetupComplete } from "@/lib/product-line/format-securenow-collection-setup-progress";
import { resolveSecureNowHomePrimaryReturnHref } from "@/lib/product-line/securenow-home-next-step";
import { fetchRankedSecurityEvidencePaths } from "@/lib/security-evidence-path-api";
import { fetchInfraEvidenceSnapshots } from "@/lib/infra-evidence/infra-evidence-drift-api";
import { isInfraEvidenceSnapshotCaptureSucceeded } from "@/lib/infra-evidence/infra-evidence-snapshot-capture-status";
import { fetchRemediationInstances } from "@/lib/infra-evidence/infra-evidence-remediation-api";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";
import {
  collectSecurityEvidencePathIdsFromAttackPathReport,
  computeSecureNowCapturePathDelta,
} from "@/lib/product-line/securenow-capture-path-delta";
import {
  SECURENOW_RETURN_HOME_SECTION_HEADING,
  SECURENOW_RETURN_HOME_SECTION_LEAD,
} from "@/lib/product-line/securenow-return-home-copy";
import {
  SECURENOW_RETURN_HOME_CANONICAL_GUIDE_HREF,
  SECURENOW_RETURN_HOME_CANONICAL_GUIDE_LABEL,
  SECURENOW_RETURN_HOME_EMPTY_LIVE_WORK_LINE,
} from "@/lib/product-line/securenow-return-home-empty-copy";
import { SECURENOW_RETURN_HOME_ROWS } from "@/lib/product-line/securenow-return-home-copy";
import { listSecureNowQuestions } from "@/lib/infra-evidence/securenow-question-queue-api";
import { countSecureNowOpenDiagramQuestions } from "@/lib/product-line/securenow-open-diagram-question-count";
import { fetchSecurityEvidencePathAttackPathReport } from "@/lib/security-evidence-path-api";
import {
  SECURENOW_RETURN_HOME_EMPTY,
  SECURENOW_RETURN_HOME_API_UNREACHABLE,
  buildSecureNowReturnHomeRows,
  markSecureNowReturnHomeRecommendedFirst,
  countRemediationInstancesAwaitingVerification,
  countSecureNowExtendDispositionsInBrowserCache,
  readSecureNowLastOpenedSnapshotId,
  readSecureNowPinnedPathId,
  resolveSecureNowPinnedPathStatus,
} from "@/lib/product-line/securenow-stickiness";
import { cn } from "@/lib/utils";

const SNAPSHOT_PAGE_SIZE = 20;

type SecureNowReturnHomeSectionProps = {
  /** Workspace status owns verification counts and the primary action when embedded. */
  readonly workspaceStatus?: { readonly primaryHref: string | null };
};

/** SecureNow Home — unfinished work that can require a later return. */
export function SecureNowReturnHomeSection({ workspaceStatus }: SecureNowReturnHomeSectionProps = {}): React.JSX.Element | null {
  const standalone = workspaceStatus === undefined;
  const heading = standalone ? SECURENOW_RETURN_HOME_SECTION_HEADING : "Resume work";
  const scope = useOperatorScopeQueryKey();
  const [browserMemoryReady, setBrowserMemoryReady] = useState(false);
  const collectionSetupQuery = useSecureNowCollectionSetupInput({
    snapshotCaptureSucceeded: null,
    enabled: standalone,
  });
  const snapshotsQuery = useQuery({
    queryKey: operatorQueryKeys.infraEvidenceSnapshotsList(1, SNAPSHOT_PAGE_SIZE),
    queryFn: () => fetchInfraEvidenceSnapshots(1, SNAPSHOT_PAGE_SIZE),
    retry: false,
  });
  const instancesQuery = useQuery({
    queryKey: ["securenow", "home", "remediation-instances", scope.workspaceId, scope.projectId],
    queryFn: () => fetchRemediationInstances(),
    enabled: standalone,
    retry: false,
  });
  const rankedPathsQuery = useQuery({
    queryKey: ["securenow", "home", "ranked-paths-return", scope.workspaceId, scope.projectId],
    queryFn: () => fetchRankedSecurityEvidencePaths(1, 1),
    enabled: standalone,
    retry: false,
  });
  const eligibleSnapshots = (snapshotsQuery.data?.items ?? []).filter((row) =>
    isInfraEvidenceSnapshotCaptureSucceeded(row.captureStatus),
  );
  const deltaTargets = eligibleSnapshots.slice(0, 2);
  const latestReportQuery = useQuery({
    queryKey: ["securenow", "home", "capture-path-delta", scope.workspaceId, scope.projectId, deltaTargets[0]?.snapshotId ?? "none"],
    queryFn: async () => collectSecurityEvidencePathIdsFromAttackPathReport(
      await fetchSecurityEvidencePathAttackPathReport(deltaTargets[0]?.snapshotId ?? ""),
    ),
    enabled: deltaTargets.length >= 2 && deltaTargets[0] !== undefined,
    retry: false,
  });
  const previousReportQuery = useQuery({
    queryKey: ["securenow", "home", "capture-path-delta", scope.workspaceId, scope.projectId, deltaTargets[1]?.snapshotId ?? "none"],
    queryFn: async () => collectSecurityEvidencePathIdsFromAttackPathReport(
      await fetchSecurityEvidencePathAttackPathReport(deltaTargets[1]?.snapshotId ?? ""),
    ),
    enabled: deltaTargets.length >= 2 && deltaTargets[1] !== undefined,
    retry: false,
  });


  const latestSnapshotForQuestions = deltaTargets[0]?.snapshotId ?? "";
  const openQuestionsQuery = useQuery({
    queryKey: [
      "securenow",
      "home",
      "open-diagram-questions",
      scope.workspaceId,
      scope.projectId,
      latestSnapshotForQuestions,
    ],
    queryFn: async () => {
      if (latestSnapshotForQuestions.length === 0) {
        return 0;
      }

      const questions = await listSecureNowQuestions(latestSnapshotForQuestions);
      return countSecureNowOpenDiagramQuestions(questions);
    },
    enabled: latestSnapshotForQuestions.length > 0,
    retry: false,
  });

  useEffect(() => {
    setBrowserMemoryReady(true);
  }, []);

  const reportsPending =
    deltaTargets.length >= 2 && (latestReportQuery.isPending || previousReportQuery.isPending);
  const openQuestionsPending = latestSnapshotForQuestions.length > 0 && openQuestionsQuery.isPending;
  const pending = snapshotsQuery.isPending || (standalone && instancesQuery.isPending) || reportsPending || openQuestionsPending;

  if (pending) {
    return (
      <section aria-labelledby="securenow-return-home-heading" data-testid="securenow-return-home-section">
        <h2 id="securenow-return-home-heading" className={cn("m-0", OPERATOR_TYPOGRAPHY.sectionTitle)}>
          {heading}
        </h2>
        <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)} data-testid="securenow-return-home-status">
          Checking unfinished work…
        </p>
      </section>
    );
  }

  if (snapshotsQuery.isError) {
    if (!standalone) {
      return null;
    }
    return (
      <section aria-labelledby="securenow-return-home-heading" data-testid="securenow-return-home-section">
        <h2 id="securenow-return-home-heading" className={cn("m-0", OPERATOR_TYPOGRAPHY.sectionTitle)}>
          {heading}
        </h2>
        <div className="mt-2">
          <SecureNowWorkspaceApiUnreachableNotice
            message={SECURENOW_RETURN_HOME_API_UNREACHABLE}
            testId="securenow-return-home-unreachable"
          />
        </div>
      </section>
    );
  }

  const canCompareReports = deltaTargets.length >= 2 && latestReportQuery.isSuccess && previousReportQuery.isSuccess;
  const latestPathIds = latestReportQuery.data ?? [];
  const previousPathIds = previousReportQuery.data ?? [];
  const delta = canCompareReports ? computeSecureNowCapturePathDelta(previousPathIds, latestPathIds) : null;
  const stickinessScope = { tenantId: scope.tenantId, workspaceId: scope.workspaceId };
  const pinnedPathId = browserMemoryReady ? readSecureNowPinnedPathId(stickinessScope) : null;
  const pinnedPathStatus = pinnedPathId !== null && canCompareReports
    ? resolveSecureNowPinnedPathStatus(pinnedPathId, latestPathIds, previousPathIds)
    : null;
  const lastOpenedSnapshotId = browserMemoryReady ? readSecureNowLastOpenedSnapshotId(stickinessScope) : null;
  const builtRows = buildSecureNowReturnHomeRows({
    awaitingVerificationCount: !standalone || instancesQuery.isError
      ? 0
      : countRemediationInstancesAwaitingVerification(instancesQuery.data ?? []),
    addedCount: delta?.added.length ?? 0,
    goneCount: delta?.gone.length ?? 0,
    openDiagramQuestionCount: openQuestionsQuery.isSuccess ? openQuestionsQuery.data : 0,
    latestSnapshotId: eligibleSnapshots[0]?.snapshotId ?? null,
    // Browser memory is workspace-scoped, not project-scoped. Require current scope evidence here.
    lastOpenedSnapshotId: standalone || eligibleSnapshots.some((row) => row.snapshotId === lastOpenedSnapshotId)
      ? lastOpenedSnapshotId
      : null,
    pinnedPathId,
    pinnedPathStatus: !standalone && pinnedPathStatus === "not-in-latest" ? null : pinnedPathStatus,
    extendDispositionCount: standalone && browserMemoryReady ? countSecureNowExtendDispositionsInBrowserCache() : 0,
  });
  const collectionInput = collectionSetupQuery.collectionInput;
  const collectionComplete =
    collectionInput !== null && isSecureNowCollectionSetupComplete(collectionInput);
  const firstRankedPathId = rankedPathsQuery.data?.items[0]?.pathId ?? "";
  const homeAlignedPrimaryHref = workspaceStatus === undefined
    ? resolveSecureNowHomePrimaryReturnHref({ collectionComplete, selectedPathId: "", firstRankedPathId })
    : workspaceStatus.primaryHref;
  const rows = markSecureNowReturnHomeRecommendedFirst(builtRows, homeAlignedPrimaryHref);

  if (rows.length === 0) {
    if (!standalone) {
      return null;
    }
    return (
      <section aria-labelledby="securenow-return-home-heading" data-testid="securenow-return-home-section">
        <h2 id="securenow-return-home-heading" className={cn("m-0", OPERATOR_TYPOGRAPHY.sectionTitle)}>
          {SECURENOW_RETURN_HOME_SECTION_HEADING}
        </h2>
        {instancesQuery.isError ? (
          <div className="mt-2">
            <SecureNowWorkspaceApiUnreachableNotice
              message="Unfinished remediation work could not be checked."
              testId="securenow-return-home-remediation-unavailable"
            />
          </div>
        ) : (
          <div className="mt-2 space-y-4" data-testid="securenow-return-home-canonical-fallback">
            <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>{SECURENOW_RETURN_HOME_SECTION_LEAD}</p>
            <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)} data-testid="securenow-return-home-empty">
              {SECURENOW_RETURN_HOME_EMPTY_LIVE_WORK_LINE} {SECURENOW_RETURN_HOME_EMPTY}
            </p>
            <SecureNowHomeDestinationSection
              heading="Four standard return reasons"
              lead="These destinations stay available even when no live row fired on Home."
              rows={SECURENOW_RETURN_HOME_ROWS}
              sectionTestId="securenow-return-home-canonical"
              headingId="securenow-return-home-canonical-heading"
              tableAriaLabel="SecureNow canonical return reasons"
              linkTestIdPrefix="securenow-return-home-canonical-link"
            />
            <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
              <Link href={SECURENOW_RETURN_HOME_CANONICAL_GUIDE_HREF} className={OPERATOR_LINK.inline} data-testid="securenow-return-home-canonical-guide">
                {SECURENOW_RETURN_HOME_CANONICAL_GUIDE_LABEL}
              </Link>
            </p>
          </div>
        )}
      </section>
    );
  }
  return (
    <SecureNowHomeDestinationSection
      heading={heading}
      lead={SECURENOW_RETURN_HOME_SECTION_LEAD}
      rows={rows}
      sectionTestId="securenow-return-home-section"
      headingId="securenow-return-home-heading"
      tableAriaLabel="SecureNow return reasons"
      linkTestIdPrefix="securenow-return-home-link"
    />
  );
}
