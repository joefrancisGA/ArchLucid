"use client";

import Link from "next/link";
import { useSearchParams } from "next/navigation";
import { useEffect, useRef, useState } from "react";

import { SecurityEvidencePathInspectPanel } from "@/components/security/SecurityEvidencePathInspectPanel";
import { OperatorPageContainer } from "@/components/operator/OperatorPageContainer";
import { OperatorPageHeader } from "@/components/operator/OperatorPageHeader";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { SECURENOW_PILOT_DECISION_GUARDRAIL } from "@/lib/product-line/securenow-pilot-decision-copy";
import { SECURENOW_SAMPLE_FIXTURE_LINE } from "@/lib/marketing/securenow-sample-copy";
import {
  secureNowPilotDispositionStorageKey,
  SECURENOW_PILOT_DISPOSITION_STORAGE_DISCIPLINE,
  SECURENOW_PILOT_DISPOSITION_TENANT_AUDIT_SAVED_LINE,
} from "@/lib/product-line/securenow-pilot-disposition-storage";
import { formatSecureNowPilotDispositionTenantAuditRecordedLine } from "@/lib/product-line/securenow-pilot-disposition-tenant-audit-copy";
import {
  loadSecureNowPilotDispositionForPath,
  persistSecureNowPilotDispositionForPath,
} from "@/lib/product-line/securenow-pilot-disposition-sync";
import { SecureNowPilotDispositionOutcomeRehearsalPanels } from "@/components/product-line/SecureNowPilotDispositionOutcomeRehearsalPanels";
import { SecureNowProcurementTrustStrip } from "@/components/product-line/SecureNowProcurementTrustStrip";
import { SENDABLE_EXPORT_COVER_ROI_NON_SUMMING_LINE } from "@/lib/export-markdown-sendable-cover";
import {
  SECURENOW_SPONSOR_PATH_NO_PATH_LEAD,
  SECURENOW_SPONSOR_PATH_NO_PATH_REHEARSAL_HEADING,
} from "@/lib/product-line/securenow-sponsor-path-no-path-copy";
import {
  SECURENOW_INVESTIGATION_EFFORT_PATH,
  SECURENOW_SPONSOR_PATH_INVESTIGATION_EFFORT_HINT,
} from "@/lib/product-line/securenow-investigation-effort-copy";
import { SPONSOR_PATH_DISPOSITION_SAVE_UNCHANGED_LINE } from "@/lib/product-line/sponsor-path-disposition-save-error-honesty-copy";
import { FatalPageReportProblemSupportRow } from "@/components/support/FatalPageReportProblemAction";
import { useLatestSnapshotCaptureIsPartial } from "@/hooks/use-latest-snapshot-capture-partial";
import { useLatestPartialCaptureSnapshotId } from "@/hooks/use-latest-partial-capture-snapshot-id";
import { useSecureNowPartialCaptureReturnPath } from "@/hooks/use-securenow-partial-capture-return-path";
import { SecureNowFixtureWorkspaceNotEntitlementLine } from "@/components/product-line/SecureNowFixtureWorkspaceNotEntitlementLine";
import { SecureNowMarketabilityBuyerPathAuto } from "@/components/product-line/SecureNowMarketabilityBuyerPathAuto";
import { SecureNowAgentReadinessSubstrateAuto } from "@/components/product-line/SecureNowAgentReadinessSubstrateAuto";
import { SecureNowCuttingEdgeSubstrateAuto } from "@/components/product-line/SecureNowCuttingEdgeSubstrateAuto";
import { SecureNowTimeToValueNextStepAuto } from "@/components/product-line/SecureNowTimeToValueNextStepAuto";
import { SecureNowPartialCaptureRecoveryParagraph } from "@/components/product-line/SecureNowPartialCaptureRecoveryLinks";
import { cn } from "@/lib/utils";

export function SecureNowSponsorPathPageView(): React.JSX.Element {
  const searchParams = useSearchParams();
  const pathId = searchParams.get("pathId")?.trim() ?? "";
  return <SecureNowSponsorPathContent key={pathId} pathId={pathId} />;
}

function SecureNowSponsorPathContent({ pathId }: { readonly pathId: string }): React.JSX.Element {
  const storageKey = pathId.length > 0 ? secureNowPilotDispositionStorageKey(pathId) : null;
  const partialCapture = useLatestSnapshotCaptureIsPartial(true);
  const partialCaptureSnapshotId = useLatestPartialCaptureSnapshotId(partialCapture);
  const partialCaptureReturnPath = useSecureNowPartialCaptureReturnPath();
  const [outcome, setOutcome] = useState("");
  const [rationale, setRationale] = useState("");
  const saveInFlight = useRef(false);
  const [saving, setSaving] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);
  const [savedDisposition, setSavedDisposition] = useState<{ outcome: string; rationale: string } | null>(null);
  const [tenantAuditSaved, setTenantAuditSaved] = useState(false);
  const [tenantAuditRecordedUtc, setTenantAuditRecordedUtc] = useState<string | null>(null);
  const [rehearsalOutcome, setRehearsalOutcome] = useState("");

  useEffect(() => {
    if (pathId.length === 0) {
      setOutcome("");
      setRationale("");
      setSavedDisposition(null);
      setTenantAuditSaved(false);
      setTenantAuditRecordedUtc(null);
      return;
    }

    let cancelled = false;

    void loadSecureNowPilotDispositionForPath(pathId).then((loaded) => {
      if (cancelled) {
        return;
      }

      if (loaded === null) {
        setOutcome("");
        setRationale("");
        setSavedDisposition(null);
        setTenantAuditSaved(false);
        setTenantAuditRecordedUtc(null);
        return;
      }

      setOutcome(loaded.record.outcome);
      setRationale(loaded.record.rationale);
      setSavedDisposition(loaded.record);
      setTenantAuditRecordedUtc(loaded.recordedUtc);

      if (loaded.recordedUtc !== null) {
        setTenantAuditSaved(true);
      } else {
        setTenantAuditSaved(false);
      }
    });

    return () => {
      cancelled = true;
    };
  }, [pathId]);

  const saveDisposition = async (): Promise<void> => {
    if (saveInFlight.current) {
      return;
    }

    if (storageKey === null || outcome.length === 0) {
      setSaveError("Select Proceed, Extend, or Stop for a path.");
      return;
    }

    if (rationale.trim().length === 0) {
      setSaveError("Rationale is required.");
      return;
    }

    const record = { outcome, rationale: rationale.trim() };

    saveInFlight.current = true;
    setSaving(true);

    try {
      const receipt = await persistSecureNowPilotDispositionForPath(pathId, record);
      if (receipt.status === "error") {
        setSaveError(receipt.errorMessage);
        setTenantAuditSaved(false);
        setTenantAuditRecordedUtc(null);
        return;
      }

      setSavedDisposition(record);
      setSaveError(null);
      setTenantAuditSaved(true);
      setTenantAuditRecordedUtc(receipt.recordedUtc);
    } finally {
      saveInFlight.current = false;
      setSaving(false);
    }
  };

  return (
    <OperatorPageContainer variant="full" data-testid="securenow-sponsor-path-page">
      <OperatorPageHeader
        title="Sponsor path"
        subtitle="Internal preparation for a human sponsor readout. SecureNow beta remains NO_GO."
        claimDiscipline={SECURENOW_PILOT_DECISION_GUARDRAIL}
        claimDisciplineTestId="securenow-sponsor-path-claim-discipline"
        titleTestId="securenow-sponsor-path-heading"
        subtitleTestId="securenow-sponsor-path-lead"
      />
      <div className="mt-6 max-w-4xl space-y-6">
        <SecureNowMarketabilityBuyerPathAuto testId="securenow-sponsor-path-marketability-buyer-path" />
        <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="securenow-sponsor-path-roi-non-summing">
          {SENDABLE_EXPORT_COVER_ROI_NON_SUMMING_LINE}
        </p>
        {partialCapture ? (
          <SecureNowPartialCaptureRecoveryParagraph
            testId="securenow-sponsor-path-partial-capture"
            partialCaptureSnapshotId={partialCaptureSnapshotId}
            returnPath={partialCaptureReturnPath}
            cloudConnectionsTestId="securenow-sponsor-path-partial-capture-cloud-connections"
            extractUploadTestId="securenow-sponsor-path-partial-capture-extract-upload"
          />
        ) : null}
        <SecureNowCuttingEdgeSubstrateAuto testId="securenow-sponsor-path-cutting-edge-substrate" />
        <SecureNowAgentReadinessSubstrateAuto testId="securenow-sponsor-path-agent-readiness-substrate" />
        <SecureNowTimeToValueNextStepAuto
          testId="securenow-sponsor-path-time-to-value-next-step"
          cloudConnectionsTestId="securenow-sponsor-path-time-to-value-cloud-connections"
          extractUploadTestId="securenow-sponsor-path-time-to-value-extract-upload"
        />
        {pathId.length === 0 ? (
          <section className="space-y-3" data-testid="securenow-sponsor-path-no-path">
            <p className={OPERATOR_TYPOGRAPHY.body}>{SECURENOW_SPONSOR_PATH_NO_PATH_LEAD}</p>
            <p className={OPERATOR_TYPOGRAPHY.body}>
              <Link className={OPERATOR_LINK.inline} href="/security/remediation-factory">
                Open Path inspect in the remediation factory
              </Link>
            </p>
            <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="securenow-sponsor-path-investigation-hint">
              {SECURENOW_SPONSOR_PATH_INVESTIGATION_EFFORT_HINT}{" "}
              <Link className={OPERATOR_LINK.inline} href={SECURENOW_INVESTIGATION_EFFORT_PATH}>
                Investigation effort
              </Link>
            </p>
            <section aria-labelledby="securenow-sponsor-path-rehearsal-heading" className="space-y-2">
              <h2 id="securenow-sponsor-path-rehearsal-heading" className={OPERATOR_TYPOGRAPHY.cardTitle}>
                {SECURENOW_SPONSOR_PATH_NO_PATH_REHEARSAL_HEADING}
              </h2>
              <label className="block space-y-1">
                <span className={OPERATOR_TYPOGRAPHY.helper}>Outcome (rehearsal only)</span>
                <select
                  className="w-full rounded border border-border bg-background px-3 py-2"
                  value={rehearsalOutcome}
                  onChange={(event) => setRehearsalOutcome(event.target.value)}
                  aria-label="Path disposition outcome rehearsal"
                >
                  <option value="">Select an outcome</option>
                  <option value="Proceed">Proceed</option>
                  <option value="Extend">Extend</option>
                  <option value="Stop">Stop</option>
                </select>
              </label>
              <SecureNowPilotDispositionOutcomeRehearsalPanels
                outcome={rehearsalOutcome}
                savedOutcome={null}
                savedRationale={null}
                pathId=""
                testIdPrefix="securenow-sponsor-path-no-path"
                stopHandoffTestId="securenow-sponsor-path-no-path-stop-handoff"
              />
            </section>
            <SecureNowProcurementTrustStrip />
          </section>
        ) : (
          <>
            <SecurityEvidencePathInspectPanel
              id="sponsor-path-inspect"
              findingId={null}
              pathIdOverride={pathId}
            />
            <section aria-labelledby="securenow-sponsor-path-outcome-heading" className="space-y-2">
              <h2 id="securenow-sponsor-path-outcome-heading" className={OPERATOR_TYPOGRAPHY.cardTitle}>
                Human disposition
              </h2>
              {pathId === "fixture-path-01" ? (
                <p className={OPERATOR_TYPOGRAPHY.helper}>{SECURENOW_SAMPLE_FIXTURE_LINE}</p>
              ) : null}
              <label className="block space-y-1">
                <span className={OPERATOR_TYPOGRAPHY.helper}>Outcome</span>
                <select
                  className="w-full rounded border border-border bg-background px-3 py-2"
                  value={outcome}
                  onChange={(event) => setOutcome(event.target.value)}
                  aria-label="Path disposition outcome"
                >
                  <option value="">Select an outcome</option>
                  <option value="Proceed">Proceed</option>
                  <option value="Extend">Extend</option>
                  <option value="Stop">Stop</option>
                </select>
              </label>
              <label className="block space-y-1">
                <span className={OPERATOR_TYPOGRAPHY.helper}>Rationale</span>
                <textarea
                  className="min-h-24 w-full rounded border border-border bg-background px-3 py-2"
                  value={rationale}
                  onChange={(event) => setRationale(event.target.value)}
                  aria-label="Path disposition rationale"
                />
              </label>
              <button
                type="button"
                className="rounded border border-border px-3 py-2 disabled:opacity-50"
                disabled={saving}
                aria-busy={saving}
                onClick={() => void saveDisposition()}
              >
                Save path disposition
              </button>
              {saveError !== null ? (
                <div className="space-y-2" role="alert" data-testid="securenow-sponsor-path-save-error">
                  <p className="text-rose-700">{saveError}</p>
                  <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="securenow-sponsor-path-save-unchanged">
                    {SPONSOR_PATH_DISPOSITION_SAVE_UNCHANGED_LINE}
                  </p>
                  <FatalPageReportProblemSupportRow
                    surfaceId="securenow-sponsor-path-disposition-save-failure"
                    errorTitle="Save path disposition"
                    errorCode="securenow-sponsor-path-disposition-save-failed"
                    correlationId={null}
                    httpStatus={null}
                  />
                </div>
              ) : null}
              {savedDisposition !== null ? (
                <p className={OPERATOR_TYPOGRAPHY.body} data-testid="securenow-sponsor-path-saved-disposition">
                  Saved {savedDisposition.outcome}: {savedDisposition.rationale}
                </p>
              ) : null}
              {tenantAuditSaved ? (
                <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="securenow-sponsor-path-tenant-audit-saved">
                  {SECURENOW_PILOT_DISPOSITION_TENANT_AUDIT_SAVED_LINE}
                  {formatSecureNowPilotDispositionTenantAuditRecordedLine(tenantAuditRecordedUtc ?? "") != null ? (
                    <>
                      {" "}
                      <span data-testid="securenow-sponsor-path-tenant-audit-recorded-utc">
                        {formatSecureNowPilotDispositionTenantAuditRecordedLine(tenantAuditRecordedUtc ?? "")}
                      </span>
                    </>
                  ) : null}
                </p>
              ) : null}
              <SecureNowPilotDispositionOutcomeRehearsalPanels
                outcome={outcome}
                savedOutcome={savedDisposition?.outcome ?? null}
                savedRationale={savedDisposition?.rationale ?? null}
                pathId={pathId}
                testIdPrefix="securenow-sponsor-path"
                stopHandoffTestId="securenow-sponsor-path-pilot-stop-itsm-handoff"
              />
              <p className={OPERATOR_TYPOGRAPHY.helper}>{SECURENOW_PILOT_DISPOSITION_STORAGE_DISCIPLINE}</p>
              <p className={OPERATOR_TYPOGRAPHY.helper}>
                SecureNow recommends; it does not change Azure. A sponsor disposition does not clear beta NO_GO.
              </p>
              <p className={OPERATOR_TYPOGRAPHY.body}>
                <Link
                  className={OPERATOR_LINK.inline}
                  href={`/administration/securenow-pilot-decision?pathId=${encodeURIComponent(pathId)}`}
                >
                  Open pilot decision record
                </Link>
              </p>
              <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="securenow-sponsor-path-investigation-hint">
                {SECURENOW_SPONSOR_PATH_INVESTIGATION_EFFORT_HINT}{" "}
                <Link className={OPERATOR_LINK.inline} href={SECURENOW_INVESTIGATION_EFFORT_PATH}>
                  Investigation effort
                </Link>
              </p>
            </section>
            <SecureNowProcurementTrustStrip />
          </>
        )}
        <SecureNowFixtureWorkspaceNotEntitlementLine />

        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="securenow-sponsor-path-sources">
          <span className="font-medium text-al-text-primary">Sources:</span> Path inspect and saved disposition when
          pathId is set — operator-entered rationale; not billing, verified remediation, or beta GO clearance.
        </p>

        <p className={OPERATOR_TYPOGRAPHY.body}>
          <Link className={OPERATOR_LINK.inline} href="/administration">
            Administration hub
          </Link>
          {" · "}
          <Link className={OPERATOR_LINK.inline} href="/">
            Home
          </Link>
        </p>
      </div>
    </OperatorPageContainer>
  );
}
