import { buildReviewDetailTabHref } from "@/lib/review-detail-workspace-tabs";

import {
  isAssessmentCorrectionDescriptorSha256,
  isAssessmentCorrectionGuid,
} from "./assessment-correction-status-api";
import { normalizeAssessmentCorrectionDescriptorSha256 } from "./normalize-assessment-correction-descriptor";

export const RUN_DETAIL_ASSESSMENT_CORRECTION_STATUS_SECTION_ID =
  "run-detail-assessment-correction-status" as const;

/** When set on run detail, auto-loaded panel downloads status export once ready (FND-110 3d). */
export const RUN_DETAIL_ASSESSMENT_CORRECTION_EXPORT_PARAM = "assessmentCorrectionExport" as const;

/** FND-110 3c — architecture run detail binds OriginalAssessmentId to the route run id and sealed manifest hash. */
export function resolveRunDetailAssessmentCorrectionPin(input: {
  readonly routeRunId: string;
  readonly assessmentId?: string | null;
  readonly descriptorSha256?: string | null;
  readonly manifestHashForUi?: string | null;
  readonly manifestHashFallback?: string | null;
}): { readonly assessmentId: string; readonly descriptorSha256: string | null } {
  const assessmentId =
    typeof input.assessmentId === "string" && input.assessmentId.trim().length > 0
      ? input.assessmentId.trim()
      : input.routeRunId.trim();

  const descriptorSha256 =
    normalizeAssessmentCorrectionDescriptorSha256(input.descriptorSha256)
    || normalizeAssessmentCorrectionDescriptorSha256(input.manifestHashForUi)
    || normalizeAssessmentCorrectionDescriptorSha256(input.manifestHashFallback);

  return { assessmentId, descriptorSha256 };
}

export function sealedAssessmentCorrectionPinReady(
  assessmentId: string | null | undefined,
  descriptorSha256: string | null | undefined,
): boolean {
  const id = typeof assessmentId === "string" ? assessmentId.trim() : "";
  const descriptor =
    typeof descriptorSha256 === "string" ? descriptorSha256.trim().toLowerCase() : "";

  return isAssessmentCorrectionGuid(id) && isAssessmentCorrectionDescriptorSha256(descriptor);
}

export function runDetailAssessmentCorrectionStatusSectionHref(
  runId: string,
  options: { readonly tabbedWorkspace: boolean },
): string {
  if (options.tabbedWorkspace) {
    return buildReviewDetailTabHref(runId, "activity", {
      hash: RUN_DETAIL_ASSESSMENT_CORRECTION_STATUS_SECTION_ID,
    });
  }

  return `#${RUN_DETAIL_ASSESSMENT_CORRECTION_STATUS_SECTION_ID}`;
}

export function runDetailAssessmentCorrectionStatusExportHref(
  runId: string,
  options: { readonly tabbedWorkspace: boolean },
): string {
  const sectionHref = runDetailAssessmentCorrectionStatusSectionHref(runId, options);

  if (!options.tabbedWorkspace) {
    return sectionHref;
  }

  const url = new URL(sectionHref, "http://local.invalid");
  url.searchParams.set(RUN_DETAIL_ASSESSMENT_CORRECTION_EXPORT_PARAM, "1");

  return `${url.pathname}${url.search}${url.hash}`;
}

export function readRunDetailAssessmentCorrectionExportRequested(): boolean {
  if (typeof window === "undefined") {
    return false;
  }

  return new URLSearchParams(window.location.search).get(RUN_DETAIL_ASSESSMENT_CORRECTION_EXPORT_PARAM) === "1";
}

export function clearRunDetailAssessmentCorrectionExportParam(): void {
  if (typeof window === "undefined") {
    return;
  }

  const url = new URL(window.location.href);
  if (!url.searchParams.has(RUN_DETAIL_ASSESSMENT_CORRECTION_EXPORT_PARAM)) {
    return;
  }

  url.searchParams.delete(RUN_DETAIL_ASSESSMENT_CORRECTION_EXPORT_PARAM);
  window.history.replaceState(window.history.state, "", url.toString());
}

/** Same-tab legacy layout: panel is mounted — request download without duplicating fetch. */
export const ASSESSMENT_CORRECTION_STATUS_DOWNLOAD_REQUEST_EVENT =
  "archlucid:assessment-correction-status-download-request" as const;

export function requestAssessmentCorrectionStatusDownloadInPage(): void {
  if (typeof window === "undefined") {
    return;
  }

  window.dispatchEvent(new Event(ASSESSMENT_CORRECTION_STATUS_DOWNLOAD_REQUEST_EVENT));
}