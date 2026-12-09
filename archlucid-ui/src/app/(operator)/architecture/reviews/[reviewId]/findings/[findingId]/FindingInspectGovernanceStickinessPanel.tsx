"use client";

import { cn } from "@/lib/utils";
import { usePathname, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";

import { OPERATOR_LAYOUT, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  findingInspectDispositionConfirmHrefFromSearch,
  parseFindingInspectDispositionConfirmFromSearch,
  type FindingInspectDispositionConfirmUrlValue,
} from "@/lib/findings/finding-inspect-disposition-confirm-url";
import {
  findingInspectGovernancePanelHrefFromSearch,
  parseFindingInspectGovernancePanelFromSearch,
  parseFindingInspectWaiverConfirmOpenFromSearch,
  parseFindingInspectWaiverRevokeConfirmOpenFromSearch,
  type FindingInspectGovernancePanelId,
} from "@/lib/findings/finding-inspect-governance-panel-url";
import { resolveScopedReviewPath } from "@/lib/architecture/review-url-state-pathname";
import { commitHrefIfChanged, readWindowLocationSearch } from "@/lib/navigation/replace-if-href-changed";

import { FindingInspectDispositionControls } from "./FindingInspectDispositionControls";
import { FindingInspectDispositionBlockedCallout } from "./FindingInspectDispositionBlockedCallout";
import { FindingInspectConditionalRiskSuppressionCallout } from "./FindingInspectConditionalRiskSuppressionCallout";
import { FindingInspectStickinessSummary } from "./FindingInspectStickinessSummary";
import {
  useFindingInspectGovernanceStickiness,
  type FindingInspectGovernanceStickinessPanelProps,
} from "./use-finding-inspect-governance-stickiness";

export type { FindingInspectGovernanceStickinessPanelProps };

/** TB-058/TB-059 operator workflow on the evidence trace page (governance action region). */
export function FindingInspectGovernanceStickinessPanel(
  props: FindingInspectGovernanceStickinessPanelProps,
) {
  const pathnameFromRoute = usePathname();
  const pathname =
    pathnameFromRoute ??
    resolveScopedReviewPath(`/findings/${props.findingId}/inspect`, {
      runId: props.runId,
      pathname: null,
    });
  const searchParams = useSearchParams();
  const searchParamsString = searchParams.toString();
  const readUrlStateFromParams = useCallback((params: URLSearchParams) => {
    return {
      govPanel: parseFindingInspectGovernancePanelFromSearch(params.get("govPanel")),
      waiverConfirm: parseFindingInspectWaiverConfirmOpenFromSearch(params.get("waiverConfirm")),
      waiverRevokeConfirm: parseFindingInspectWaiverRevokeConfirmOpenFromSearch(params.get("waiverRevokeConfirm")),
      dispConfirm: parseFindingInspectDispositionConfirmFromSearch(params.get("dispConfirm")),
    };
  }, []);
  const readUrlState = useCallback(() => {
    return readUrlStateFromParams(
      new URLSearchParams(typeof window === "undefined" ? "" : window.location.search),
    );
  }, [readUrlStateFromParams]);
  const urlStateFromSearchParams = useMemo(
    () => readUrlStateFromParams(searchParams),
    [readUrlStateFromParams, searchParamsString],
  );
  const [urlState, setUrlState] = useState(readUrlState);
  const urlStateRef = useRef(urlState);
  urlStateRef.current = urlState;
  const { govPanel: urlGovPanel, waiverConfirm: urlWaiverConfirm, waiverRevokeConfirm: urlWaiverRevokeConfirm, dispConfirm: urlDispConfirm } = urlState;
  const stickiness = useFindingInspectGovernanceStickiness(props);
  const scrolledPanelRef = useRef<FindingInspectGovernancePanelId | null>(null);

  const syncGovernancePanelToUrl = useCallback(
    (
      panel: FindingInspectGovernancePanelId | null,
      waiverConfirmOpen: boolean,
      dispConfirm: FindingInspectDispositionConfirmUrlValue | null = urlStateRef.current.dispConfirm,
      waiverRevokeConfirmOpen: boolean = urlStateRef.current.waiverRevokeConfirm,
    ): void => {
      const panelHref = findingInspectGovernancePanelHrefFromSearch(
        readWindowLocationSearch(),
        { panel, waiverConfirmOpen, waiverRevokeConfirmOpen },
        pathname,
      );
      const questionIndex = panelHref.indexOf("?");
      const panelPath = questionIndex >= 0 ? panelHref.slice(0, questionIndex) : panelHref;
      const panelSearch = questionIndex >= 0 ? panelHref.slice(questionIndex + 1) : "";

      if (commitHrefIfChanged(
        findingInspectDispositionConfirmHrefFromSearch(panelSearch, dispConfirm, panelPath),
        { notify: false },
      )) {
        const next = readUrlState();
        urlStateRef.current = next;
        setUrlState(next);
      }
    },
    [pathname, readUrlState],
  );

  useEffect(() => {
    const syncFromUrl = (): void => {
      const next = readUrlState();

      if (
        urlStateRef.current.govPanel === next.govPanel
        && urlStateRef.current.waiverConfirm === next.waiverConfirm
        && urlStateRef.current.waiverRevokeConfirm === next.waiverRevokeConfirm
        && urlStateRef.current.dispConfirm === next.dispConfirm
      ) {
        return;
      }

      urlStateRef.current = next;
      setUrlState(next);
    };

    syncFromUrl();
    window.addEventListener("popstate", syncFromUrl);

    return () => {
      window.removeEventListener("popstate", syncFromUrl);
    };
  }, [readUrlState]);

  useEffect(() => {
    const next = urlStateFromSearchParams;

    if (
      urlStateRef.current.govPanel === next.govPanel
      && urlStateRef.current.waiverConfirm === next.waiverConfirm
      && urlStateRef.current.waiverRevokeConfirm === next.waiverRevokeConfirm
      && urlStateRef.current.dispConfirm === next.dispConfirm
    ) {
      return;
    }

    urlStateRef.current = next;
    setUrlState(next);
  }, [urlStateFromSearchParams]);

  useEffect(() => {
    stickiness.setPendingRevokeWaiverConfirm(urlWaiverRevokeConfirm);
  }, [stickiness.setPendingRevokeWaiverConfirm, urlWaiverRevokeConfirm]);

  useEffect(() => {
    stickiness.setPendingWaiverCreateConfirm(urlWaiverConfirm);
  }, [stickiness.setPendingWaiverCreateConfirm, urlWaiverConfirm]);

  useEffect(() => {
    stickiness.setPendingDispositionConfirm(urlDispConfirm);
  }, [stickiness.setPendingDispositionConfirm, urlDispConfirm]);

  useEffect(() => {
    if (urlGovPanel === null || scrolledPanelRef.current === urlGovPanel) {
      return;
    }

    scrolledPanelRef.current = urlGovPanel;
    const targetId =
      urlGovPanel === "waiver"
        ? "finding-inspect-waiver-panel"
        : urlGovPanel === "remediation"
          ? "finding-inspect-remediation-panel"
          : "finding-inspect-disposition-panel";

    document.getElementById(targetId)?.scrollIntoView({ behavior: "smooth", block: "start" });
  }, [urlGovPanel]);

  const setPendingRevokeWaiverConfirmWithUrl = (open: boolean) => {
    stickiness.setPendingRevokeWaiverConfirm(open);
    syncGovernancePanelToUrl(urlStateRef.current.govPanel, urlStateRef.current.waiverConfirm, urlStateRef.current.dispConfirm, open);
  };

  const setPendingWaiverCreateConfirmWithUrl = (open: boolean) => {
    stickiness.setPendingWaiverCreateConfirm(open);
    syncGovernancePanelToUrl(urlStateRef.current.govPanel, open, urlStateRef.current.dispConfirm, urlStateRef.current.waiverRevokeConfirm);
  };

  const setPendingDispositionConfirmWithUrl = (
    confirm: FindingInspectDispositionConfirmUrlValue | null,
  ) => {
    stickiness.setPendingDispositionConfirm(confirm);
    syncGovernancePanelToUrl(urlStateRef.current.govPanel, urlStateRef.current.waiverConfirm, confirm, urlStateRef.current.waiverRevokeConfirm);
  };

  return (
    <div className={cn(OPERATOR_LAYOUT.sectionStack, "rounded-lg border border-neutral-200 bg-white p-4 dark:border-neutral-800 dark:bg-neutral-950/40", OPERATOR_TYPOGRAPHY.body)}>
      <FindingInspectDispositionBlockedCallout
        blockedReason={stickiness.dispositionHistoryBlockedReason}
        failure={stickiness.dispositionHistoryFailure}
      />
      <FindingInspectConditionalRiskSuppressionCallout
        findingSuppressed={stickiness.conditionalRiskAcceptanceFindingSuppressed}
        lifecycleOutcomeWire={stickiness.conditionalRiskAcceptanceLifecycleOutcomeWire}
      />
      <FindingInspectStickinessSummary
        recentDispositionActors={stickiness.recentDispositionActors}
        dispositionHistoryAsOfUtc={stickiness.dispositionHistoryAsOfUtc}
        onRefreshDispositionHistory={() => {
          void stickiness.refreshDispositionHistory();
        }}
        mutationDisabledHintId={stickiness.mutationDisabledHintId}
        mutationDisabledReason={stickiness.mutationDisabledReason}
        sponsorSynopsisPackageTitle={stickiness.sponsorSynopsisPackageTitle}
        sponsorSynopsisCounts={stickiness.sponsorSynopsisCounts}
        runId={stickiness.runId}
        statusMessage={stickiness.statusMessage}
        errorMessage={stickiness.errorMessage}
      />
      <FindingInspectDispositionControls
        findingId={stickiness.findingId}
        runId={stickiness.runId}
        canMutate={stickiness.canMutate}
        history={stickiness.history}
        dispositionHistoryLoading={stickiness.dispositionHistoryLoading}
        activeWaiver={stickiness.activeWaiver}
        assignedToUserId={stickiness.assignedToUserId}
        setAssignedToUserId={stickiness.setAssignedToUserId}
        remediationDueUtc={stickiness.remediationDueUtc}
        setRemediationDueUtc={stickiness.setRemediationDueUtc}
        disposition={stickiness.disposition}
        setDisposition={stickiness.setDisposition}
        rationale={stickiness.rationale}
        setRationale={stickiness.setRationale}
        revisitDueUtc={stickiness.revisitDueUtc}
        setRevisitDueUtc={stickiness.setRevisitDueUtc}
        evidenceRequestText={stickiness.evidenceRequestText}
        setEvidenceRequestText={stickiness.setEvidenceRequestText}
        waiverRationale={stickiness.waiverRationale}
        setWaiverRationale={stickiness.setWaiverRationale}
        waiverOwnerUserId={stickiness.waiverOwnerUserId}
        setWaiverOwnerUserId={stickiness.setWaiverOwnerUserId}
        waiverExpiresAtUtc={stickiness.waiverExpiresAtUtc}
        setWaiverExpiresAtUtc={stickiness.setWaiverExpiresAtUtc}
        waiverEvidenceRef={stickiness.waiverEvidenceRef}
        setWaiverEvidenceRef={stickiness.setWaiverEvidenceRef}
        remediationOwnerError={stickiness.remediationOwnerError}
        setRemediationOwnerError={stickiness.setRemediationOwnerError}
        waiverOwnerError={stickiness.waiverOwnerError}
        setWaiverOwnerError={stickiness.setWaiverOwnerError}
        busyAction={stickiness.busyAction}
        pendingDispositionConfirm={stickiness.pendingDispositionConfirm}
        setPendingDispositionConfirm={setPendingDispositionConfirmWithUrl}
        pendingRevokeWaiverConfirm={stickiness.pendingRevokeWaiverConfirm}
        setPendingRevokeWaiverConfirm={setPendingRevokeWaiverConfirmWithUrl}
        pendingWaiverCreateConfirm={stickiness.pendingWaiverCreateConfirm}
        setPendingWaiverCreateConfirm={setPendingWaiverCreateConfirmWithUrl}
        applyChangePreviewOverride={stickiness.applyChangePreviewOverride}
        setApplyChangePreviewOverride={stickiness.setApplyChangePreviewOverride}
        tradeOffAcknowledgment={stickiness.tradeOffAcknowledgment}
        setTradeOffAcknowledgment={stickiness.setTradeOffAcknowledgment}
        architectRestatement={stickiness.architectRestatement}
        setArchitectRestatement={stickiness.setArchitectRestatement}
        showIncrementalRereviewLink={stickiness.showIncrementalRereviewLink}
        submitRemediationAssignment={stickiness.submitRemediationAssignment}
        submitDisposition={stickiness.submitDisposition}
        submitExplicitRemediation={stickiness.submitExplicitRemediation}
        submitWaiver={stickiness.submitWaiver}
        revokeWaiver={stickiness.revokeWaiver}
        currentDisposition={stickiness.currentDisposition}
        mutationDisabledHintId={stickiness.mutationDisabledHintId}
        mutationDisabledReason={stickiness.mutationDisabledReason}
        pendingDispositionKind={stickiness.pendingDispositionKind}
        pendingDispositionBlockedReason={stickiness.pendingDispositionBlockedReason}
        remediationLastSavedUtc={stickiness.remediationLastSavedUtc}
        remediationInlineSaveError={stickiness.remediationInlineSaveError}
        remediationBaseline={stickiness.remediationBaseline}
        dispositionLastSavedUtc={stickiness.dispositionLastSavedUtc}
        dispositionInlineSaveError={stickiness.dispositionInlineSaveError}
        dispositionConflict={stickiness.dispositionConflict}
        reloadDispositionConflict={stickiness.reloadDispositionConflict}
        dismissDispositionConflict={stickiness.dismissDispositionConflict}
        dispositionBaseline={stickiness.dispositionBaseline}
        waiverBaseline={stickiness.waiverBaseline}
      />
    </div>
  );
}
