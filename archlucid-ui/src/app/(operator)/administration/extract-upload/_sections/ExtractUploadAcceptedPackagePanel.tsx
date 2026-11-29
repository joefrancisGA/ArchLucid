"use client";

import { cn } from "@/lib/utils";
import Link from "next/link";
import { useCallback, useRef, useState } from "react";
import { Copy } from "lucide-react";

import { Button } from "@/components/ui/button";
import { StatusTag } from "@/components/ui/status-tag";
import { OperatorMutationInlineError } from "@/components/operator/OperatorMutationInlineError";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import type { ExtractUploadAcceptedPackageRecord } from "@/lib/extract-upload-accepted-package-record";
import {
  extractUploadPackageIdIsCopyable,
  formatExtractUploadAcceptedActorLabel,
  formatExtractUploadAcceptedFileLabel,
  formatExtractUploadAcceptedLinkedReview,
  formatExtractUploadAcceptedPackageId,
} from "@/lib/extract-upload-accepted-package-record";
import {
  EXTRACT_UPLOAD_ACCEPTED_PACKAGE_PANEL_TITLE,
  EXTRACT_UPLOAD_EVIDENCE_TRAIL_HREF,
  EXTRACT_UPLOAD_EVIDENCE_TRAIL_LINK_LABEL,
  EXTRACT_UPLOAD_PACKAGE_ID_COPY_ERROR_DETAIL,
  EXTRACT_UPLOAD_PACKAGE_ID_COPY_ERROR_TITLE,
} from "@/lib/extract-upload-settings-page-copy";
import { extractUploadAcceptedPackageNextAction } from "@/lib/extract-upload-settings-evidence-copy";
import {
  GOVERNANCE_INFRASTRUCTURE_DRIFT_PATH,
  SECURENOW_INFRASTRUCTURE_DRIFT_PATH,
} from "@/lib/governance/governance-infrastructure-route-paths";
import { formatGovernanceInfrastructureInlineActionError } from "@/lib/governance/governance-infrastructure-copy";
import { formatInstantInPreferredTimeZone } from "@/lib/locale-datetime";
import type { ProductLineId } from "@/lib/product-line/product-line-id";
import { isSecureNowProductLine } from "@/lib/product-line/securenow-cloud-platform-policy";
import { useIanaTimeZonePreference } from "@/lib/use-iana-time-zone-preference";
import { showSuccess } from "@/lib/toast";
import { EXTRACT_UPLOAD_ACCEPTED_NOT_EVALUATION_COMPLETE_LINE } from "@/lib/extract-upload/extract-upload-accepted-evaluation-honesty-copy";
import { EXTRACT_UPLOAD_EVALUATION_PENDING_NOT_LOAD_FAILURE_LINE } from "@/lib/extract-upload/extract-upload-evaluation-pending-not-load-failure-copy";
import { ExtractUploadPartialCaptureStrip } from "@/components/product-line/ExtractUploadPartialCaptureStrip";
import { SecureNowTimeToValueNextStepAuto } from "@/components/product-line/SecureNowTimeToValueNextStepAuto";

export type ExtractUploadAcceptedPackagePanelProps = {
  readonly record: ExtractUploadAcceptedPackageRecord;
  readonly productLineId?: ProductLineId;
};

export function ExtractUploadAcceptedPackagePanel(
  props: ExtractUploadAcceptedPackagePanelProps,
): React.JSX.Element {
  const { record } = props;
  const nextAction = extractUploadAcceptedPackageNextAction(props.productLineId, record.associateRunId);
  const showEvidenceGraphLink = !isSecureNowProductLine(props.productLineId ?? "architecture");
  const { ianaTimeZoneId } = useIanaTimeZonePreference();
  const [copied, setCopied] = useState(false);
  const [copyPackageIdError, setCopyPackageIdError] = useState<string | null>(null);
  const latestCopyAttempt = useRef(0);

  const packageIdDisplay = formatExtractUploadAcceptedPackageId(record.packageId);
  const packageIdCopyable = extractUploadPackageIdIsCopyable(record.packageId);
  const snapshotId = record.snapshotId?.trim() ?? "";
  const snapshotHref = snapshotId.length === 0
    ? null
    : `${isSecureNowProductLine(props.productLineId ?? "architecture")
      ? SECURENOW_INFRASTRUCTURE_DRIFT_PATH
      : GOVERNANCE_INFRASTRUCTURE_DRIFT_PATH}?snapshotId=${encodeURIComponent(snapshotId)}`;

  const onCopyPackageId = useCallback(async () => {
    if (!packageIdCopyable) {
      return;
    }

    const attempt = ++latestCopyAttempt.current;
    setCopyPackageIdError(null);
    setCopied(false);

    try {
      await navigator.clipboard.writeText(record.packageId.trim());
      if (latestCopyAttempt.current !== attempt) {
        return;
      }
      setCopied(true);
      showSuccess("Upload id copied.");
      window.setTimeout(() => {
        if (latestCopyAttempt.current === attempt) {
          setCopied(false);
        }
      }, 2000);
    } catch {
      if (latestCopyAttempt.current !== attempt) {
        return;
      }
      setCopyPackageIdError(
        formatGovernanceInfrastructureInlineActionError(
          EXTRACT_UPLOAD_PACKAGE_ID_COPY_ERROR_TITLE,
          EXTRACT_UPLOAD_PACKAGE_ID_COPY_ERROR_DETAIL,
        ),
      );
    }
  }, [packageIdCopyable, record.packageId]);

  const acceptedAtLabel =
    record.acceptedAtUtc === null || record.acceptedAtUtc === undefined
      ? "Accepted time was not stored."
      : record.acceptedAtUtc.trim().length === 0
        ? "Accepted time was stored empty."
        : formatInstantInPreferredTimeZone(record.acceptedAtUtc, ianaTimeZoneId);

  return (
    <section
      className="rounded-lg border border-neutral-200 bg-neutral-50/80 p-4 dark:border-neutral-700 dark:bg-neutral-900/40"
      data-testid="extract-upload-accepted-package-panel"
    >
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0 space-y-2">
          <div className="flex flex-wrap items-center gap-2">
            <h2 className={cn("m-0 font-semibold text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>
              {EXTRACT_UPLOAD_ACCEPTED_PACKAGE_PANEL_TITLE}
            </h2>
            <StatusTag kind="ready" label="Accepted" data-testid="extract-upload-accepted-package-status" />
          </div>
          <p
            className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="extract-upload-accepted-evaluation-honesty"
          >
            {EXTRACT_UPLOAD_ACCEPTED_NOT_EVALUATION_COMPLETE_LINE}
          </p>
          {(record.associateRunId?.trim().length ?? 0) === 0 ? (
            <p
              className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="extract-upload-evaluation-pending-not-load-failure"
            >
              {EXTRACT_UPLOAD_EVALUATION_PENDING_NOT_LOAD_FAILURE_LINE}
            </p>
          ) : null}
          {isSecureNowProductLine(props.productLineId ?? "architecture") ? (
            <>
              <ExtractUploadPartialCaptureStrip />
              <SecureNowTimeToValueNextStepAuto
                testId="extract-upload-accepted-time-to-value-next-step"
                cloudConnectionsTestId="extract-upload-accepted-time-to-value-cloud-connections"
                extractUploadTestId="extract-upload-accepted-time-to-value-extract-upload"
              />
            </>
          ) : null}
          <dl className="m-0 grid gap-2 sm:grid-cols-2">
            <div>
              <dt className={cn("font-semibold uppercase tracking-wide text-neutral-500", OPERATOR_TYPOGRAPHY.helper)}>
                Upload id
              </dt>
              <dd className={cn("m-0 mt-0.5 flex flex-wrap items-center gap-2", OPERATOR_TYPOGRAPHY.body)}>
                <span
                  className="break-all font-mono"
                  data-testid="extract-upload-accepted-package-id-full"
                >
                  {packageIdDisplay}
                </span>
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  disabled={!packageIdCopyable}
                  data-testid="extract-upload-accepted-package-id-copy"
                  aria-describedby={copyPackageIdError != null ? "extract-upload-accepted-package-id-copy-error" : undefined}
                  onClick={() => {
                    void onCopyPackageId();
                  }}
                >
                  <Copy className="mr-1 h-3.5 w-3.5" aria-hidden />
                  {copied ? "Copied" : "Copy id"}
                </Button>
              </dd>
              {copyPackageIdError != null ? (
                <OperatorMutationInlineError
                  message={copyPackageIdError}
                  testId="extract-upload-accepted-package-id-copy-error"
                  className="mt-2"
                />
              ) : null}
            </div>
            {snapshotHref !== null ? (
              <div>
                <dt className={cn("font-semibold uppercase tracking-wide text-neutral-500", OPERATOR_TYPOGRAPHY.helper)}>
                  Snapshot id
                </dt>
                <dd className={cn("m-0 mt-0.5 flex flex-wrap items-center gap-2", OPERATOR_TYPOGRAPHY.body)}>
                  <span className="break-all font-mono" data-testid="extract-upload-accepted-snapshot-id">
                    {snapshotId}
                  </span>
                  <Button type="button" variant="outline" size="sm" asChild>
                    <Link href={snapshotHref} data-testid="extract-upload-accepted-snapshot-link">
                      Open in Changes and drift
                    </Link>
                  </Button>
                </dd>
              </div>
            ) : null}
            <div>
              <dt className={cn("font-semibold uppercase tracking-wide text-neutral-500", OPERATOR_TYPOGRAPHY.helper)}>
                Accepted
              </dt>
              <dd className={cn("m-0 mt-0.5", OPERATOR_TYPOGRAPHY.body)} data-testid="extract-upload-accepted-at">
                {acceptedAtLabel}
              </dd>
            </div>
            <div>
              <dt className={cn("font-semibold uppercase tracking-wide text-neutral-500", OPERATOR_TYPOGRAPHY.helper)}>
                Actor
              </dt>
              <dd className={cn("m-0 mt-0.5", OPERATOR_TYPOGRAPHY.body)} data-testid="extract-upload-accepted-actor">
                {formatExtractUploadAcceptedActorLabel(record.actorLabel)}
              </dd>
            </div>
            <div>
              <dt className={cn("font-semibold uppercase tracking-wide text-neutral-500", OPERATOR_TYPOGRAPHY.helper)}>
                Resources
              </dt>
              <dd className={cn("m-0 mt-0.5", OPERATOR_TYPOGRAPHY.body)} data-testid="extract-upload-accepted-resource-count">
                {record.resourceCount === null ? "Resource count was not stored" : record.resourceCount}
              </dd>
            </div>
            <div>
              <dt className={cn("font-semibold uppercase tracking-wide text-neutral-500", OPERATOR_TYPOGRAPHY.helper)}>
                File
              </dt>
              <dd className={cn("m-0 mt-0.5", OPERATOR_TYPOGRAPHY.body)} data-testid="extract-upload-accepted-file-label">
                {formatExtractUploadAcceptedFileLabel(record.fileLabel)}
              </dd>
            </div>
            <div>
              <dt className={cn("font-semibold uppercase tracking-wide text-neutral-500", OPERATOR_TYPOGRAPHY.helper)}>
                Linked review
              </dt>
              <dd className={cn("m-0 mt-0.5", OPERATOR_TYPOGRAPHY.body)} data-testid="extract-upload-accepted-associate-run-id">
                {formatExtractUploadAcceptedLinkedReview(record.associateRunId)}
              </dd>
            </div>
          </dl>
        </div>
      </div>
      <div className="mt-4 flex flex-wrap items-center gap-2 border-t border-neutral-200 pt-3 dark:border-neutral-700">
        <Button type="button" variant="outline" size="sm" asChild data-testid="extract-upload-accepted-next-action">
          <Link href={nextAction.href}>{nextAction.label}</Link>
        </Button>
        {showEvidenceGraphLink ? (
          <Button
            type="button"
            variant="outline"
            size="sm"
            asChild
            data-testid="extract-upload-accepted-evidence-trail-link"
          >
            <Link href={EXTRACT_UPLOAD_EVIDENCE_TRAIL_HREF}>{EXTRACT_UPLOAD_EVIDENCE_TRAIL_LINK_LABEL}</Link>
          </Button>
        ) : null}
      </div>
    </section>
  );
}
