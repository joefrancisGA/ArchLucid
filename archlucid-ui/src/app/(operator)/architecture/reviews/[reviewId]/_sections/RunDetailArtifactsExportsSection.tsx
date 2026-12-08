"use client";

import { cn } from "@/lib/utils";
import Link from "next/link";
import type { ReactElement } from "react";
import { useCallback, useEffect, useId, useRef, useState } from "react";
import { usePathname, useSearchParams } from "next/navigation";

import { DecisionReceiptExportButton } from "@/components/draft-intake/DecisionReceiptExportButton";
import { ArtifactListTable } from "@/components/ArtifactListTable";
import { BuyerDeliverablesArtifactTabs } from "@/components/BuyerDeliverablesArtifactTabs";
import { CollapsibleSection } from "@/components/CollapsibleSection";
import { ConsultingDocxExportButton } from "@/components/ConsultingDocxExportButton";
import { EnterpriseCompactEmptyState } from "@/components/EnterpriseCompactEmptyState";
import { ExportTerraformAdvisoryButton } from "@/components/ExportTerraformAdvisoryButton";
import { ExportFormatWhenToUseHint } from "@/components/ExportFormatWhenToUseHint";
import { GoldenManifestExportMenu } from "@/components/GoldenManifestExportMenu";
import { ReviewBoardWhitelabelConsultingExportButton } from "@/components/ReviewBoardWhitelabelConsultingExportButton";
import { RunScopedAuditExportButton } from "@/components/runs/RunScopedAuditExportButton";
import { OperatorApiProblem } from "@/components/operator/OperatorApiProblem";
import { FatalPageReportProblemSupportRow } from "@/components/support/FatalPageReportProblemAction";
import {
  OperatorMalformedCallout,
} from "@/components/operator/OperatorShellMessage";
import { OperatorSectionRetryButton } from "@/components/operator/OperatorSectionRetryButton";
import { Button, buttonVariants } from "@/components/ui/button";
import { downloadArchitectureRequestJson } from "@/lib/api/downloads-blob-trigger-architecture-request";
import { downloadArtifactBundleZip } from "@/lib/api/downloads-blob-trigger-artifact-bundle";
import { downloadRunExportZip } from "@/lib/api/downloads-blob-trigger-run-export";
import { downloadRunPackageExport } from "@/lib/api/downloads-blob-trigger-run-package";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { artifactBundleMutationBlockedReason } from "@/lib/runs/artifact-bundle-mutation-blocked-reason";
import { architectureRequestJsonMutationBlockedReason } from "@/lib/runs/architecture-request-json-mutation-blocked-reason";
import { runExportZipMutationBlockedReason } from "@/lib/runs/run-export-zip-mutation-blocked-reason";
import { readZipFindingEngineEvidence, runZipCareerBlockedReason } from "@/lib/exports/run-zip-career-readiness";
import { useRunExportHistoryQuery } from "@/hooks/use-run-export-history-query";
import { runPackageExportMutationBlockedReason } from "@/lib/runs/run-package-export-mutation-blocked-reason";
import { SAMPLE_REVIEW_EXPORT_UNAVAILABLE_HINT } from "@/lib/api/downloads-blob-urls";
import { FIRST_REVIEW_SAMPLE_EXPORT_BADGE_LINE } from "@/lib/architecture/first-review-sample-export-badge-copy";
import { REVIEW_COMMIT_EVIDENCE_BEFORE_SEAL_LINE } from "@/lib/reviews/review-commit-evidence-before-seal-copy";
import { showError } from "@/lib/toast";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { BUYER_MANIFEST_DELIVERABLES_HEADING } from "@/lib/buyer/buyer-polish-copy";
import { buildCompareTwoReviewsHref } from "@/lib/compare-two-reviews-route";
import { isExportableDecisionVerdict } from "@/lib/decision-receipt-export";
import type { ArtifactDescriptor, ManifestSummary, RunSummary, RunTrustEvidenceCard } from "@/types/authority";
import type { ManifestFeasibilityVerdict } from "@/types/feasibility-verdict";
import { OPERATOR_LINK, OPERATOR_SHORT_HELPER_MEASURE_CLASS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { BUYER_REVIEW_DETAIL_IN_PROGRESS_FINALIZE_ANCHOR } from "@/lib/first-week-route-guidance";
import {
  RUN_DELIVERABLES_PENDING_FINALIZE_COMPACT,
  RUN_DELIVERABLES_SEALED_EMPTY_COMPACT,
  resolveRunDetailDecisionReceiptEmptyCompact,
} from "@/lib/enterprise-compact-empty-state-presets";
import {
  RUN_DETAIL_DELIVERABLES_BUYER_TABLE_LEAD,
  RUN_DETAIL_DELIVERABLES_INTRO,
  RUN_DETAIL_DELIVERABLES_PENDING_FINALIZE_INTRO,
} from "@/lib/runs/run-detail-deliverables-copy";
import {
  RUN_DELIVERABLES_OPEN_PARAM,
  parseRunDeliverablesOpenFromSearch,
  runDetailDeliverablesDisclosureHrefFromSearch,
} from "@/lib/runs/run-detail-deliverables-disclosure-url";
import { commitHrefIfChanged } from "@/lib/navigation/replace-if-href-changed";
import { manifestSummarySealedVersionForCopyGuard, runCollateralSealedManifestCopyBlockedReason } from "@/lib/runs/run-collateral-sealed-manifest-guard";

import { RunDetailExportRecordCompareCallout } from "./RunDetailExportRecordCompareCallout";
import { RunDetailExportRecordStatusCallout } from "./RunDetailExportRecordStatusCallout";
import { RunDetailExportHistoryCallout } from "./RunDetailExportHistoryCallout";
import { RunDetailExportRecordComparisonHistoryCallout } from "./RunDetailExportRecordComparisonHistoryCallout";
import { RunDetailAssuranceGuardCallouts } from "./RunDetailAssuranceGuardCallouts";
import { RunDetailExportBlobPushPanel } from "@/components/runs/RunDetailExportBlobPushPanel";
import { SponsorExportSendHonestyStrip } from "@/components/exports/SponsorExportSendHonestyStrip";
import { ExportPartialCaptureRecoveryHonesty } from "@/components/exports/ExportPartialCaptureRecoveryHonesty";
import { RunDetailDeliverablesBlockedExportFinalizeAndPartialHonesty } from "@/components/runs/RunDetailDeliverablesBlockedExportFinalizeAndPartialHonesty";
import { RunDetailDeliverablesBlockedPrerequisiteLine } from "@/components/runs/RunDetailDeliverablesBlockedPrerequisiteLine";
import { RUN_DETAIL_DELIVERABLES_BLOCKED_EXPORT_FINALIZE_AND_PARTIAL_CAPTURE_LINE } from "@/lib/runs/run-detail-deliverables-blocked-export-finalize-and-partial-capture-copy";
import { RUN_DETAIL_DELIVERABLES_PRIMARY_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/runs/run-detail-deliverables-primary-export-finalize-not-load-failure-copy";
import { RUN_DETAIL_DELIVERABLES_SECONDARY_EXPORTS_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/runs/run-detail-deliverables-secondary-exports-finalize-not-load-failure-copy";
import { RUN_DETAIL_ARCHITECTURE_REQUEST_JSON_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/runs/run-detail-architecture-request-json-finalize-not-load-failure-copy";
import { RUN_DETAIL_REVIEW_EXPORT_ZIP_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/runs/run-detail-review-export-zip-finalize-not-load-failure-copy";
import { RUN_DETAIL_EVIDENCE_BUNDLE_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/runs/run-detail-evidence-bundle-export-finalize-not-load-failure-copy";
import { RUN_DETAIL_MANIFEST_BUNDLE_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/runs/run-detail-manifest-bundle-export-finalize-not-load-failure-copy";
import { RUN_DETAIL_ARCHITECTURE_REVIEW_DOCX_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/runs/run-detail-architecture-review-docx-export-finalize-not-load-failure-copy";

import type { AnalysisCoverage } from "@/lib/analysis-coverage";
import { resolveRunDetailAssessmentCorrectionPin } from "@/lib/historical-revalidation/assessment-correction-status-run-detail";
import { runDetailDeliverablesEvidenceConflictExportBlockedReason } from "@/lib/runs/run-detail-deliverables-evidence-conflict-export-blocked-reason";

import { RunDetailAssessmentCorrectionStatusArtifactsAffordance } from "./RunDetailAssessmentCorrectionStatusArtifactsAffordance";

export type RunDetailArtifactsExportsSectionProps = {
  readonly manifestId: string;
  readonly runId: string;
  readonly buyerPolishedArtifactTable: boolean;
  readonly artifacts: ArtifactDescriptor[];
  readonly artifactsFailure: ApiLoadFailureState | null;
  readonly artifactsMalformed: string | null;
  readonly goldenManifestJsonForExport: unknown | null;
  readonly manifestSummaryForUi: ManifestSummary | null;
  readonly manifestSummary: ManifestSummary | null;
  readonly trustEvidenceCard: RunTrustEvidenceCard | null | undefined;
  readonly requestId?: string | null;
  /** When set, overrides buyer-polished default collapsed deliverables accordion. */
  readonly deliverablesDefaultOpen?: boolean;
  /** Curated sample review — no backend export target for architecture-review-board DOCX. */
  readonly usedStaticDemoRun?: boolean;
  /** When manifest summaries omit a verdict, use this pre-finalize payload verdict (RS-03). */
  readonly feasibilityVerdict?: ManifestFeasibilityVerdict | null;
  readonly enginesSucceeded?: number | null;
  readonly findingEngineRecoveryNote?: string | null;
  readonly progressSummary?: RunSummary | null;
  readonly graphSnapshot?: unknown;
  readonly findingsSnapshot?: unknown;
  readonly contextSnapshot?: unknown;
  readonly analysisCoverage?: AnalysisCoverage | null;
  /** Sealed assessment pin for FND-110 correction status export (defaults to runId + manifest hash). */
  readonly assessmentCorrectionAssessmentId?: string | null;
  readonly assessmentCorrectionDescriptorSha256?: string | null;
};

function resolveFeasibilityVerdict(
  manifestSummaryForUi: ManifestSummary | null,
  manifestSummary: ManifestSummary | null,
  feasibilityVerdictOverride: ManifestFeasibilityVerdict | null | undefined,
): ManifestFeasibilityVerdict | null {
  const verdict =
    feasibilityVerdictOverride ??
    manifestSummaryForUi?.feasibilityVerdict ??
    manifestSummary?.feasibilityVerdict;

  if (verdict === undefined || verdict === null) {
    return null;
  }

  return verdict;
}

export function RunDetailArtifactsExportsSection(
  props: RunDetailArtifactsExportsSectionProps,
): ReactElement {
  const {
    manifestId,
    runId,
    buyerPolishedArtifactTable,
    artifacts,
    artifactsFailure,
    artifactsMalformed,
    goldenManifestJsonForExport,
    manifestSummaryForUi,
    manifestSummary,
    trustEvidenceCard,
    requestId,
    deliverablesDefaultOpen,
    usedStaticDemoRun = false,
    feasibilityVerdict: feasibilityVerdictOverride,
  } = props;

  const feasibilityVerdict = resolveFeasibilityVerdict(
    manifestSummaryForUi,
    manifestSummary,
    feasibilityVerdictOverride,
  );
  const pathname = usePathname() ?? "/";
  const searchParams = useSearchParams();
  const deliverablesSectionDefaultOpen =
    deliverablesDefaultOpen ?? !buyerPolishedArtifactTable;
  const urlDeliverablesOpen = parseRunDeliverablesOpenFromSearch(
    searchParams.get(RUN_DELIVERABLES_OPEN_PARAM),
  );
  const resolvedDeliverablesOpen = urlDeliverablesOpen ?? deliverablesSectionDefaultOpen;
  const readDeliverablesOpenFromUrl = (): boolean | null =>
    parseRunDeliverablesOpenFromSearch(
      new URLSearchParams(window.location.search).get(RUN_DELIVERABLES_OPEN_PARAM),
    );
  const [deliverablesOpen, setDeliverablesOpenState] = useState(resolvedDeliverablesOpen);
  const deliverablesOpenRef = useRef(deliverablesOpen);
  deliverablesOpenRef.current = deliverablesOpen;
  const sealedManifestVersion = manifestSummarySealedVersionForCopyGuard(manifestSummaryForUi ?? manifestSummary);
  const collateralExportBlockedReason = runCollateralSealedManifestCopyBlockedReason({
    runId,
    manifestVersion: sealedManifestVersion,
  });
  const evidenceConflictExportBlockedReason =
    runDetailDeliverablesEvidenceConflictExportBlockedReason(props.analysisCoverage);
  const deliverablesExportBlockedReason =
    collateralExportBlockedReason ?? evidenceConflictExportBlockedReason;
  const showDecisionReceipt =
    feasibilityVerdict !== null && isExportableDecisionVerdict(feasibilityVerdict.kind);
  const packageSealedForDeliverables = sealedManifestVersion !== null;
  const showZipReadiness = deliverablesOpen && !buyerPolishedArtifactTable
    && !usedStaticDemoRun && deliverablesExportBlockedReason === null;
  const zipReadiness = useRunExportHistoryQuery(runId, { enabled: showZipReadiness });
  const zipStatusId = useId();
  const zipCareerBlock = showZipReadiness ? zipReadiness.careerBlockedReason : null;
  const checkingZip = showZipReadiness && zipReadiness.isFetching;
  const zipReadinessMessage = zipCareerBlock ?? (checkingZip
    ? "Checking Career export eligibility…"
    : showZipReadiness && zipReadiness.failure !== null
      ? "Career export eligibility could not be checked in advance. The download request will check it again."
      : null);
  const zipEngineEvidence = showZipReadiness ? readZipFindingEngineEvidence(props.findingsSnapshot) : null;

  const syncDeliverablesOpenToUrl = useCallback(
    (open: boolean) => {
      commitHrefIfChanged(
        runDetailDeliverablesDisclosureHrefFromSearch(searchParams.toString(), open, pathname),
        { notify: false },
      );
    },
    [pathname, searchParams],
  );

  const setDeliverablesOpen = useCallback(
    (open: boolean) => {
      if (deliverablesOpenRef.current === open) {
        return;
      }

      deliverablesOpenRef.current = open;
      setDeliverablesOpenState(open);
      syncDeliverablesOpenToUrl(open);
    },
    [syncDeliverablesOpenToUrl],
  );

  useEffect(() => {
    const syncDeliverablesOpenFromUrl = (): void => {
      const fromUrl = readDeliverablesOpenFromUrl();
      const next = fromUrl ?? deliverablesSectionDefaultOpen;

      if (deliverablesOpenRef.current === next) {
        return;
      }

      deliverablesOpenRef.current = next;
      setDeliverablesOpenState(next);
    };

    syncDeliverablesOpenFromUrl();
    window.addEventListener("popstate", syncDeliverablesOpenFromUrl);

    return () => {
      window.removeEventListener("popstate", syncDeliverablesOpenFromUrl);
    };
  }, [deliverablesSectionDefaultOpen]);

  useEffect(() => {
    const next = urlDeliverablesOpen ?? deliverablesSectionDefaultOpen;

    if (deliverablesOpenRef.current === next) {
      return;
    }

    deliverablesOpenRef.current = next;
    setDeliverablesOpenState(next);
  }, [deliverablesSectionDefaultOpen, urlDeliverablesOpen]);

  const [bundleBusy, setBundleBusy] = useState(false);
  const [reviewExportBusy, setReviewExportBusy] = useState(false);
  const [docxExportBusy, setDocxExportBusy] = useState(false);
  const [requestJsonBusy, setRequestJsonBusy] = useState(false);
  const activeRunIdRef = useRef(runId);
  activeRunIdRef.current = runId;

  useEffect(() => {
    setBundleBusy(false);
    setReviewExportBusy(false);
    setDocxExportBusy(false);
    setRequestJsonBusy(false);
  }, [runId]);

  const onDownloadEvidenceBundle = useCallback(() => {
    if (deliverablesExportBlockedReason !== null) {
      return;
    }

    setBundleBusy(true);

    void downloadArtifactBundleZip(manifestId)
      .catch((error: unknown) => {
        if (activeRunIdRef.current !== runId) {
          return;
        }

        const failure = toApiLoadFailure(error);
        const blocked = artifactBundleMutationBlockedReason(failure);

        showError("Evidence bundle", blocked ?? failure.message);
      })
      .finally(() => {
        if (activeRunIdRef.current === runId) {
          setBundleBusy(false);
        }
      });
  }, [deliverablesExportBlockedReason, manifestId, runId]);

  const onDownloadReviewExportZip = useCallback(() => {
    if (deliverablesExportBlockedReason !== null || zipCareerBlock !== null || checkingZip) {
      return;
    }

    setReviewExportBusy(true);

    void downloadRunExportZip(runId)
      .catch((error: unknown) => {
        if (activeRunIdRef.current !== runId) {
          return;
        }

        const failure = toApiLoadFailure(error);
        const blocked = runZipCareerBlockedReason(failure) ?? runExportZipMutationBlockedReason(failure);

        showError("Review export", blocked ?? failure.message);
      })
      .finally(() => {
        if (activeRunIdRef.current === runId) {
          setReviewExportBusy(false);
        }
      });
  }, [checkingZip, deliverablesExportBlockedReason, runId, zipCareerBlock]);

  const onDownloadRunPackageDocx = useCallback(() => {
    if (deliverablesExportBlockedReason !== null) {
      return;
    }

    setDocxExportBusy(true);

    void downloadRunPackageExport(runId, "docx")
      .catch((error: unknown) => {
        if (activeRunIdRef.current !== runId) {
          return;
        }

        const failure = toApiLoadFailure(error);
        const blocked = runPackageExportMutationBlockedReason(failure);

        showError("Architecture review report", blocked ?? failure.message);
      })
      .finally(() => {
        if (activeRunIdRef.current === runId) {
          setDocxExportBusy(false);
        }
      });
  }, [deliverablesExportBlockedReason, runId]);

  const onDownloadManifestBundleZip = useCallback(() => {
    if (deliverablesExportBlockedReason !== null) {
      return;
    }

    setBundleBusy(true);

    void downloadArtifactBundleZip(manifestId)
      .catch((error: unknown) => {
        if (activeRunIdRef.current !== runId) {
          return;
        }

        const failure = toApiLoadFailure(error);
        const blocked = artifactBundleMutationBlockedReason(failure);

        showError("Artifact bundle", blocked ?? failure.message);
      })
      .finally(() => {
        if (activeRunIdRef.current === runId) {
          setBundleBusy(false);
        }
      });
  }, [deliverablesExportBlockedReason, manifestId, runId]);

  const exportUrlParams = new URLSearchParams(searchParams.toString());
  const assessmentCorrectionPin = resolveRunDetailAssessmentCorrectionPin({
    routeRunId: runId,
    assessmentId: props.assessmentCorrectionAssessmentId,
    descriptorSha256: props.assessmentCorrectionDescriptorSha256,
    manifestHashForUi: manifestSummaryForUi?.manifestHash,
    manifestHashFallback: manifestSummary?.manifestHash,
  });

  return (
    <section id="artifacts-exports" className="scroll-mt-24">
        <CollapsibleSection
          title={BUYER_MANIFEST_DELIVERABLES_HEADING}
          headingLevel={3}
          open={deliverablesOpen}
          onToggle={setDeliverablesOpen}
        >
          <p className={cn("m-0 mb-4 text-al-text-secondary", OPERATOR_SHORT_HELPER_MEASURE_CLASS, OPERATOR_TYPOGRAPHY.body)}>
            {packageSealedForDeliverables ? RUN_DETAIL_DELIVERABLES_INTRO : RUN_DETAIL_DELIVERABLES_PENDING_FINALIZE_INTRO}
          </p>
          {!packageSealedForDeliverables ? (
            <div className="mb-4 space-y-2">
              <p
                className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                data-testid="run-detail-commit-evidence-before-seal"
              >
                {REVIEW_COMMIT_EVIDENCE_BEFORE_SEAL_LINE}
              </p>
              <p
                className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                data-testid="run-detail-deliverables-primary-export-finalize-when-unsealed"
              >
                {RUN_DETAIL_DELIVERABLES_PRIMARY_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE}
              </p>
              <p
                className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                data-testid="run-detail-deliverables-secondary-exports-finalize-when-unsealed"
              >
                {RUN_DETAIL_DELIVERABLES_SECONDARY_EXPORTS_FINALIZE_NOT_LOAD_FAILURE_LINE}
              </p>
              <RunDetailDeliverablesBlockedPrerequisiteLine packageSealed={packageSealedForDeliverables} />
            </div>
          ) : null}
          <div className="mb-4 flex flex-wrap gap-3">
            {showDecisionReceipt ? (
              <DecisionReceiptExportButton
                context={{
                  source: "committed-run",
                  runId,
                  verdict: feasibilityVerdict,
                }}
                manifestVersion={sealedManifestVersion}
              />
            ) : null}
            {/* Exports stay secondary — the review's recommended next step owns the only primary affordance. */}
            {usedStaticDemoRun ? (
              <div className={cn("flex flex-col gap-1.5", OPERATOR_SHORT_HELPER_MEASURE_CLASS)}>
                <Button variant="outline" disabled aria-describedby="run-detail-docx-export-disabled-hint">
                  Download architecture review report (DOCX)
                </Button>
                <ExportFormatWhenToUseHint format="docx" />
                <p
                  id="run-detail-docx-export-disabled-hint"
                  className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                >
                  {SAMPLE_REVIEW_EXPORT_UNAVAILABLE_HINT}
                </p>
                <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="run-detail-sample-export-badge">
                  {FIRST_REVIEW_SAMPLE_EXPORT_BADGE_LINE}
                </p>
              </div>
            ) : deliverablesExportBlockedReason !== null ? (
              <div className={cn("flex flex-col gap-1.5", OPERATOR_SHORT_HELPER_MEASURE_CLASS)}>
                <Button variant="outline" disabled data-testid="run-detail-docx-export-blocked">
                  Download architecture review report (DOCX)
                </Button>
                <ExportFormatWhenToUseHint format="docx" />
                <p
                  role="alert"
                  className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
                  data-testid="run-detail-docx-export-blocked-reason"
                >
                  {deliverablesExportBlockedReason}
                </p>
                <RunDetailDeliverablesBlockedPrerequisiteLine
                  packageSealed={packageSealedForDeliverables}
                  testIdSuffix="docx"
                />
                <p
                  className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                  data-testid="run-detail-deliverables-export-finalize-discipline"
                >
                  {REVIEW_COMMIT_EVIDENCE_BEFORE_SEAL_LINE}
                </p>
                <p
                  className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                  data-testid="run-detail-deliverables-primary-export-finalize-not-load-failure"
                >
                  {RUN_DETAIL_DELIVERABLES_PRIMARY_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE}
                </p>
                <p
                  className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                  data-testid="run-detail-architecture-review-docx-export-finalize-not-load-failure"
                >
                  {RUN_DETAIL_ARCHITECTURE_REVIEW_DOCX_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE}
                </p>
              </div>
            ) : (
              <div className={cn("flex flex-col gap-1", OPERATOR_SHORT_HELPER_MEASURE_CLASS)}>
                <Button
                  type="button"
                  variant="outline"
                  disabled={docxExportBusy}
                  onClick={onDownloadRunPackageDocx}
                >
                  {docxExportBusy ? "Downloading…" : "Download architecture review report (DOCX)"}
                </Button>
                <ExportFormatWhenToUseHint format="docx" />
              </div>
            )}
            {requestId && deliverablesExportBlockedReason !== null ? (
              <div className={cn("flex flex-col gap-1.5", OPERATOR_SHORT_HELPER_MEASURE_CLASS)}>
                <Button type="button" variant="secondary" disabled data-testid="run-detail-architecture-request-json-export-blocked">
                  Download Request JSON
                </Button>
                <RunDetailDeliverablesBlockedPrerequisiteLine
                  packageSealed={packageSealedForDeliverables}
                  testIdSuffix="request-json"
                />
                <p
                  className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                  data-testid="run-detail-architecture-request-json-finalize-not-load-failure"
                >
                  {RUN_DETAIL_ARCHITECTURE_REQUEST_JSON_FINALIZE_NOT_LOAD_FAILURE_LINE}
                </p>
              </div>
            ) : requestId ? (
              <Button
                type="button"
                variant="secondary"
                disabled={requestJsonBusy}
                onClick={() => {
                  setRequestJsonBusy(true);

                  void downloadArchitectureRequestJson(requestId)
                    .catch((error: unknown) => {
                      if (activeRunIdRef.current !== runId) {
                        return;
                      }

                      const failure = toApiLoadFailure(error);
                      const blocked = architectureRequestJsonMutationBlockedReason(failure);

                      showError("Architecture request JSON", blocked ?? failure.message);
                    })
                    .finally(() => {
                      if (activeRunIdRef.current === runId) {
                        setRequestJsonBusy(false);
                      }
                    });
                }}
              >
                {requestJsonBusy ? "Downloading…" : "Download Request JSON"}
              </Button>
            ) : (
              <p
                className={cn("m-0 text-al-text-secondary", OPERATOR_SHORT_HELPER_MEASURE_CLASS, OPERATOR_TYPOGRAPHY.helper)}
                data-testid="run-detail-architecture-request-json-not-stored"
              >
                Architecture request JSON was not stored for this review.
              </p>
            )}
          </div>
          {buyerPolishedArtifactTable ? (
            <div className="m-0 mb-3 space-y-2">
              <p className={cn("m-0 text-al-text-secondary", OPERATOR_SHORT_HELPER_MEASURE_CLASS, OPERATOR_TYPOGRAPHY.body)}>
                {RUN_DETAIL_DELIVERABLES_BUYER_TABLE_LEAD}
              </p>
            </div>
          ) : null}
          {artifactsFailure ? (
            <>
              <p className={cn("m-0 mb-2 font-semibold text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
                {buyerPolishedArtifactTable ? "Deliverables list could not be loaded." : "Artifact list could not be loaded."}
              </p>
              <OperatorApiProblem
                problem={artifactsFailure.problem}
                fallbackMessage={artifactsFailure.message}
                correlationId={artifactsFailure.correlationId}
                variant="warning"
              />
              <p className={cn("mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>
                {buyerPolishedArtifactTable ? (
                  <>
                    Try reloading, or return to the review. You can still use <strong>Download evidence bundle</strong> when
                    the bundle is available.
                  </>
                ) : (
                  <>
                    The artifacts request failed (network, 404, or server error — distinct from an empty list or malformed
                    JSON).
                  </>
                )}
              </p>
              <OperatorSectionRetryButton
                label={buyerPolishedArtifactTable ? "Retry loading deliverables" : "Retry loading artifacts"}
              />
            </>
          ) : null}

          {!artifactsFailure && artifactsMalformed ? (
            <>
              <OperatorMalformedCallout>
                <strong>
                  {buyerPolishedArtifactTable
                    ? "Deliverables response was not usable."
                    : "Artifact list response was not usable."}
                </strong>
                <p className="mt-2">{artifactsMalformed}</p>
              </OperatorMalformedCallout>
              <FatalPageReportProblemSupportRow
                surfaceId="review-commit-export-page-failure"
                errorTitle={
                  buyerPolishedArtifactTable
                    ? "Deliverables response was not usable."
                    : "Artifact list response was not usable."
                }
                errorCode="malformed-response"
                reviewId={runId}
              />
              <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>
                {buyerPolishedArtifactTable
                  ? "Try reloading, or return to the review. ZIP download may still work."
                  : "Try reloading, or return to the review detail page. Bundle download may still work."}
              </p>
            </>
          ) : null}

          {!artifactsFailure && !artifactsMalformed && artifacts.length === 0 ? (
            showDecisionReceipt && feasibilityVerdict !== null ? (
              <EnterpriseCompactEmptyState
                {...resolveRunDetailDecisionReceiptEmptyCompact(
                  feasibilityVerdict.kind === "SoftInfeasible" ? "SoftInfeasible" : "HardInfeasible",
                )}
                footer={
                  <DecisionReceiptExportButton
                    context={{
                      source: "committed-run",
                      runId,
                      verdict: feasibilityVerdict,
                    }}
                    manifestVersion={sealedManifestVersion}
                  />
                }
              />
            ) : packageSealedForDeliverables ? (
              <EnterpriseCompactEmptyState
                {...RUN_DELIVERABLES_SEALED_EMPTY_COMPACT}
                footer={<OperatorSectionRetryButton label="Reload" />}
              />
            ) : (
              <EnterpriseCompactEmptyState
                {...RUN_DELIVERABLES_PENDING_FINALIZE_COMPACT}
                actions={[
                  {
                    label: "Finalize this review",
                    href: BUYER_REVIEW_DETAIL_IN_PROGRESS_FINALIZE_ANCHOR,
                    variant: "primary",
                  },
                ]}
                footer={<OperatorSectionRetryButton label="Reload" />}
              />
            )
          ) : null}

          {!artifactsFailure && !artifactsMalformed && artifacts.length > 0 ? (
            <div className="w-full min-w-0">
              {buyerPolishedArtifactTable ? (
                <BuyerDeliverablesArtifactTabs manifestId={manifestId} runId={runId} artifacts={artifacts} />
              ) : (
                <ArtifactListTable
                  manifestId={manifestId}
                  artifacts={artifacts}
                  runId={runId}
                  sponsorMode={buyerPolishedArtifactTable}
                  audienceSections={buyerPolishedArtifactTable}
                />
              )}
            </div>
          ) : null}

          <div className="mt-4 flex flex-col gap-3">
            <SponsorExportSendHonestyStrip testIdPrefix="run-detail-exports" />
            <ExportPartialCaptureRecoveryHonesty
              show={deliverablesExportBlockedReason !== null}
              testId="run-detail-deliverables-partial-capture-recovery"
              cloudConnectionsTestId="run-detail-deliverables-partial-capture-cloud-connections"
              extractUploadTestId="run-detail-deliverables-partial-capture-extract-upload"
            />
            {deliverablesExportBlockedReason !== null ? (
              <>
                <RunDetailDeliverablesBlockedPrerequisiteLine
                  packageSealed={packageSealedForDeliverables}
                  testIdSuffix="secondary-exports"
                />
                <p
                  className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                  data-testid="run-detail-deliverables-blocked-export-finalize-and-partial-capture"
                >
                  {RUN_DETAIL_DELIVERABLES_BLOCKED_EXPORT_FINALIZE_AND_PARTIAL_CAPTURE_LINE}
                </p>
                <p
                  className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                  data-testid="run-detail-deliverables-secondary-exports-finalize-not-load-failure"
                >
                  {RUN_DETAIL_DELIVERABLES_SECONDARY_EXPORTS_FINALIZE_NOT_LOAD_FAILURE_LINE}
                </p>
                <RunDetailDeliverablesBlockedExportFinalizeAndPartialHonesty />
              </>
            ) : null}
            {packageSealedForDeliverables ? (
              <RunDetailAssessmentCorrectionStatusArtifactsAffordance
                runId={runId}
                assessmentId={assessmentCorrectionPin.assessmentId}
                descriptorSha256={assessmentCorrectionPin.descriptorSha256}
                tabbedWorkspace={buyerPolishedArtifactTable}
              />
            ) : null}
            {buyerPolishedArtifactTable ? (
              <div className="flex flex-wrap items-center gap-3">
                <div className="flex max-w-[14rem] flex-col gap-1">
                  {deliverablesExportBlockedReason !== null ? (
                    <>
                      <Button variant="outline" size="sm" disabled data-testid="run-detail-evidence-bundle-export-blocked">
                        Download evidence bundle
                      </Button>
                      <p
                        role="alert"
                        className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
                        data-testid="run-detail-evidence-bundle-export-blocked-reason"
                      >
                        {deliverablesExportBlockedReason}
                      </p>
                      <RunDetailDeliverablesBlockedPrerequisiteLine
                        packageSealed={packageSealedForDeliverables}
                        testIdSuffix="evidence-bundle"
                      />
                      <p
                        className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                        data-testid="run-detail-evidence-bundle-export-blocked-finalize-partial"
                      >
                        {RUN_DETAIL_DELIVERABLES_BLOCKED_EXPORT_FINALIZE_AND_PARTIAL_CAPTURE_LINE}
                      </p>
                      <p
                        className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                        data-testid="run-detail-evidence-bundle-export-finalize-not-load-failure"
                      >
                        {RUN_DETAIL_EVIDENCE_BUNDLE_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE}
                      </p>
                    </>
                  ) : (
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      disabled={bundleBusy}
                      data-testid="run-detail-evidence-bundle-export"
                      onClick={onDownloadEvidenceBundle}
                    >
                      {bundleBusy ? "Downloading…" : "Download evidence bundle"}
                    </Button>
                  )}
                  <ExportFormatWhenToUseHint format="zip" />
                </div>
                <GoldenManifestExportMenu
                  runId={runId}
                  manifestId={manifestId}
                  goldenManifestJson={goldenManifestJsonForExport}
                  manifestSummary={manifestSummaryForUi ?? manifestSummary}
                  trustEvidenceCard={trustEvidenceCard ?? null}
                  buyerMarkdownAsPrimaryButton
                  enginesSucceeded={props.enginesSucceeded ?? null}
                  findingEngineRecoveryNote={props.findingEngineRecoveryNote}
                  progressSummary={props.progressSummary ?? null}
                  graphSnapshot={props.graphSnapshot ?? null}
                  findingsSnapshot={props.findingsSnapshot ?? null}
                  contextSnapshot={props.contextSnapshot ?? null}
                  usedStaticDemoRun={usedStaticDemoRun}
                  exportBlockedReason={deliverablesExportBlockedReason}
                />
              </div>
            ) : (
              <div className="flex flex-wrap items-center gap-3">
                <GoldenManifestExportMenu
                  runId={runId}
                  manifestId={manifestId}
                  goldenManifestJson={goldenManifestJsonForExport}
                  manifestSummary={manifestSummaryForUi ?? manifestSummary}
                  trustEvidenceCard={trustEvidenceCard ?? null}
                  enginesSucceeded={props.enginesSucceeded ?? null}
                  findingEngineRecoveryNote={props.findingEngineRecoveryNote}
                  progressSummary={props.progressSummary ?? null}
                  graphSnapshot={props.graphSnapshot ?? null}
                  findingsSnapshot={props.findingsSnapshot ?? null}
                  contextSnapshot={props.contextSnapshot ?? null}
                  usedStaticDemoRun={usedStaticDemoRun}
                  exportBlockedReason={deliverablesExportBlockedReason}
                />
                <div className="flex max-w-[14rem] flex-col gap-1">
                  {deliverablesExportBlockedReason !== null ? (
                    <>
                      <Button variant="outline" size="sm" disabled data-testid="run-detail-bundle-export-blocked">
                        Download bundle (ZIP)
                      </Button>
                      <p
                        role="alert"
                        className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
                        data-testid="run-detail-bundle-export-blocked-reason"
                      >
                        {deliverablesExportBlockedReason}
                      </p>
                      <RunDetailDeliverablesBlockedPrerequisiteLine
                        packageSealed={packageSealedForDeliverables}
                        testIdSuffix="bundle-zip"
                      />
                      <p
                        className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                        data-testid="run-detail-bundle-export-blocked-finalize-partial"
                      >
                        {RUN_DETAIL_DELIVERABLES_BLOCKED_EXPORT_FINALIZE_AND_PARTIAL_CAPTURE_LINE}
                      </p>
                      <p
                        className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                        data-testid="run-detail-manifest-bundle-export-finalize-not-load-failure"
                      >
                        {RUN_DETAIL_MANIFEST_BUNDLE_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE}
                      </p>
                    </>
                  ) : (
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      disabled={bundleBusy}
                      onClick={onDownloadManifestBundleZip}
                    >
                      {bundleBusy ? "Downloading…" : "Download bundle (ZIP)"}
                    </Button>
                  )}
                  <ExportFormatWhenToUseHint format="zip" />
                </div>
                <ConsultingDocxExportButton
                  runId={runId}
                  manifestVersion={sealedManifestVersion}
                  deliverablesExportBlockedReason={deliverablesExportBlockedReason}
                />
                <ReviewBoardWhitelabelConsultingExportButton
                  runId={runId}
                  manifestVersion={sealedManifestVersion}
                  deliverablesExportBlockedReason={deliverablesExportBlockedReason}
                />
                <ExportTerraformAdvisoryButton
                  runId={runId}
                  manifestVersion={sealedManifestVersion}
                  deliverablesExportBlockedReason={deliverablesExportBlockedReason}
                />
              </div>
            )}
            {buyerPolishedArtifactTable ? null : (
              <div className="flex flex-wrap items-center gap-3">
                <div className="flex max-w-[14rem] flex-col gap-1">
                  {deliverablesExportBlockedReason !== null ? (
                    <>
                      <Button variant="outline" size="sm" disabled data-testid="run-detail-review-export-blocked">
                        Download review export (ZIP)
                      </Button>
                      <p
                        role="alert"
                        className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
                        data-testid="run-detail-review-export-blocked-reason"
                      >
                        {deliverablesExportBlockedReason}
                      </p>
                      <RunDetailDeliverablesBlockedPrerequisiteLine
                        packageSealed={packageSealedForDeliverables}
                        testIdSuffix="review-export-zip"
                      />
                      <p
                        className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                        data-testid="run-detail-review-export-blocked-finalize-partial"
                      >
                        {RUN_DETAIL_DELIVERABLES_BLOCKED_EXPORT_FINALIZE_AND_PARTIAL_CAPTURE_LINE}
                      </p>
                      <p
                        className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                        data-testid="run-detail-review-export-zip-finalize-not-load-failure"
                      >
                        {RUN_DETAIL_REVIEW_EXPORT_ZIP_FINALIZE_NOT_LOAD_FAILURE_LINE}
                      </p>
                    </>
                  ) : (
                    <>
                      <Button
                        type="button"
                        variant="outline"
                        size="sm"
                        disabled={reviewExportBusy || checkingZip || zipCareerBlock !== null}
                        aria-describedby={zipReadinessMessage ? zipStatusId : undefined}
                        onClick={onDownloadReviewExportZip}
                      >
                        {reviewExportBusy ? "Downloading…" : "Download review export (ZIP)"}
                      </Button>
                      {zipReadinessMessage ? (
                        <p
                          id={zipStatusId}
                          role="status"
                          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                          data-testid="run-detail-zip-career-readiness"
                        >
                          {zipReadinessMessage}
                        </p>
                      ) : null}
                      {zipEngineEvidence ? (
                        <details className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                          <summary className="cursor-pointer">Engine evidence for this ZIP</summary>
                          <p className="mt-1">
                            {typeof props.enginesSucceeded === "number"
                              ? `Recorded engine coverage used for export: ${props.enginesSucceeded}.`
                              : "No engine coverage count is recorded for this review."}
                          </p>
                          <dl className="break-words">
                            <dt>Stored findings from</dt>
                            <dd>{zipEngineEvidence.withFindings.join(", ") || "None recorded"}</dd>
                            <dt>Recorded engine failures</dt>
                            <dd>{zipEngineEvidence.withFailures.join(", ") || "None recorded"}</dd>
                          </dl>
                          <p className="mt-1">Engines that ran without a stored finding or failure are not listed here.</p>
                        </details>
                      ) : null}
                    </>
                  )}
                  <ExportFormatWhenToUseHint format="zip" />
                </div>
                <RunScopedAuditExportButton
                  runId={runId}
                  manifestVersion={sealedManifestVersion}
                  progressSummary={props.progressSummary ?? null}
                  enginesSucceeded={props.enginesSucceeded ?? null}
                />
                <Link
                  className={cn(buttonVariants({ variant: "outline", size: "sm" }), OPERATOR_LINK.nav)}
                  href={buildCompareTwoReviewsHref({ baseRunId: runId })}
                >
                  Compare with another review
                </Link>
                <Link
                  className={cn(buttonVariants({ variant: "outline", size: "sm" }), OPERATOR_LINK.nav)}
                  href={`/insights/ask-review-questions?runId=${encodeURIComponent(runId)}`}
                >
                  Ask about this review
                </Link>
              </div>
            )}
          </div>
        </CollapsibleSection>
      <RunDetailExportRecordCompareCallout
        leftExportRecordId={exportUrlParams.get("leftExportRecordId") ?? ""}
        rightExportRecordId={exportUrlParams.get("rightExportRecordId") ?? ""}
      />
      <RunDetailExportRecordStatusCallout exportRecordId={exportUrlParams.get("exportRecordId") ?? ""} />
      <RunDetailExportRecordComparisonHistoryCallout
        exportRecordId={exportUrlParams.get("exportRecordId") ?? ""}
      />
      <RunDetailExportHistoryCallout runId={runId} />
      <RunDetailExportBlobPushPanel runId={runId} disabled={deliverablesExportBlockedReason !== null} />
      <RunDetailAssuranceGuardCallouts runId={runId} />
    </section>
  );
}
