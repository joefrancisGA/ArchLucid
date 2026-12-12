"use client";

import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useId, useRef, useState } from "react";

import { ConfirmationDialog } from "@/components/ConfirmationDialog";
import { useOperatorNavAuthority } from "@/components/operator/OperatorNavAuthorityProvider";
import { Button } from "@/components/ui/button";
import { StatusTag } from "@/components/ui/status-tag";
import { useInfraEvidenceSnapshotsQuery } from "@/hooks/use-infra-evidence-snapshots-query";
import { useOperatorScopeQueryKey } from "@/hooks/use-operator-scope-query-key";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { adoptSecureNowPostureBaseline, isExactPostureObservation } from "@/lib/infra-evidence/securenow-posture-adoption-api";
import { AUTHORITY_RANK } from "@/lib/nav-authority";
import { getOperatorScopeQueryKeySnapshot } from "@/lib/operator/operator-scope-query-key";
import { proxyJsonGet } from "@/lib/proxy-json-client";

type PostureView = {
  comparison: "known" | "unknown" | "incomparable";
  reason: string;
  acceptedBaseline: { acceptedUtc: string; observedUtc: string; intendedExposureCount: number } | null;
  latestIntendedExposureCount: number | null;
  baselineDelta: number | null;
  newlyExposedCount: number | null;
  newlyResolvedCount: number | null;
  newlyExposedCriticalCount: number | null;
  rollingWindowDelta: number | null;
  changePerDay: number | null;
  observedAboveBaselineDays: number | null;
  sustainedAboveBaseline: boolean | null;
  recentSampleLimited: boolean;
  completeObservations: readonly {
    captureId: string;
    observedUtc: string;
    projectionSha256: string;
    intendedExposureCount: number;
  }[];
  operatorDecisionFollowUp?: {
    riskVisibility?: {
      comparisonShown: boolean;
      plainLanguageSummary: string;
      limitation?: string | null;
      continuingAssetChanges: readonly { summary: string; changeKind: string }[];
    } | null;
    evidenceGapPanels: readonly {
      presentation: string;
      missingEvidence: string;
      readOnlyNextStep: string;
      claimsAbsence: boolean;
    }[];
    weeklyShortlist?: {
      claimsOptimality: boolean;
      advisoryBundle: { summary: string; actionIds: readonly string[]; coveredPathCount: number };
      severityBaseline: { summary: string; actionIds: readonly string[]; coveredPathCount: number };
    } | null;
    preChangeConsequence?: {
      status: string;
      authorizesApproval: boolean;
      pathOutcomes: readonly { pathId: string; effect: string; rationale: string }[];
      verification: { state: string; reportingLine?: string | null };
      limitations: readonly string[];
    } | null;
    combinedRiskCase?: {
      status: string;
      combinedRiskSummary: string;
      suggestedFirstAction: string;
      closureTest: string;
      unresolvedMembers: readonly string[];
    } | null;
    repeatableEvidenceCheck?: {
      checkFingerprint: string;
      template: { templateId: string; templateVersion: string };
      matches: readonly { assetId: string; result: string }[];
      limitations: readonly string[];
    } | null;
  } | null;
};
type CompleteObservation = PostureView["completeObservations"][number];

const SUBSCRIPTION_ID = /^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/i;
const EMPTY_SUBSCRIPTION = "00000000-0000-0000-0000-000000000000";
const DATE = new Intl.DateTimeFormat(undefined, { dateStyle: "medium", timeStyle: "short", timeZone: "UTC" });

function utcLabel(value: string): string {
  const stamp = Date.parse(value);
  return Number.isNaN(stamp) ? "Time unavailable" : `${DATE.format(stamp)} UTC`;
}

function signedCount(value: number): string {
  return value > 0 ? `+${value}` : String(value);
}

function normalizePostureReason(reason: string): string {
  // Accept legacy snake_case aliases as kebab-case contract tokens.
  return reason.replaceAll("_", "-");
}

function withheldComparisonCopy(view: PostureView): string {
  if (view.comparison === "incomparable") {
    return "The latest observation used a different assessment method. No change is shown.";
  }
  switch (normalizePostureReason(view.reason)) {
    case "latest-coverage-incomplete": return "Coverage from the latest observation is incomplete.";
    case "recent-observation-missing": return "No observation is recent enough to compare.";
    case "accepted-baseline-unavailable": return "An accepted observation is needed before a change can be measured.";
    case "window-coverage-unavailable": return "Baseline change is shown; the rolling window does not have enough sampled observations for a rate.";
    default: return "The available evidence does not support a change count.";
  }
}

export function SecureNowPosturePreview() {
  const [open, setOpen] = useState(false);
  const label = useId();
  const content = useId();

  return (
    <section className="space-y-3 rounded-md border border-neutral-200 bg-white p-4 dark:border-neutral-800 dark:bg-neutral-950"
      aria-labelledby={label} data-testid="securenow-posture-preview">
      <h2 id={label} className={OPERATOR_TYPOGRAPHY.cardTitle}>Exposure since baseline</h2>
      <p className={OPERATOR_TYPOGRAPHY.helper}>
        Compare assets with intended exposure against the last accepted baseline. These counts do not measure risk.
      </p>
      <Button type="button" variant="outline" size="sm" aria-expanded={open} aria-controls={content}
        onClick={() => setOpen(!open)}>
        {open ? "Hide exposure history" : "Show exposure history"}
      </Button>
      <div id={content} hidden={!open}>
        {open ? <ScopedPosturePreview /> : null}
      </div>
    </section>
  );
}

function ScopedPosturePreview() {
  const scope = useOperatorScopeQueryKey();
  // Reset the selected subscription immediately when any member of the active scope changes.
  return <PostureSubscription key={JSON.stringify(scope)} />;
}

function PostureSubscription() {
  const select = useId();
  const scope = useOperatorScopeQueryKey();
  const { callerAuthorityRank, isAuthorityLoading } = useOperatorNavAuthority();
  const canAdopt = !isAuthorityLoading && callerAuthorityRank >= AUTHORITY_RANK.ExecuteAuthority;
  const queryClient = useQueryClient();
  const [subscription, setSubscription] = useState("");
  const [review, setReview] = useState<CompleteObservation | null>(null);
  const [adoptionError, setAdoptionError] = useState<string | null>(null);
  const [confirmation, setConfirmation] = useState(false);
  const [adopting, setAdopting] = useState(false);
  const adoptionInFlight = useRef(false);
  const snapshots = useInfraEvidenceSnapshotsQuery(1, 25);
  const choices = new Map<string, string>();
  for (const snapshot of snapshots.data?.items ?? []) {
    const id = snapshot.subscriptionId?.trim().toLowerCase();
    if (id && id !== EMPTY_SUBSCRIPTION && SUBSCRIPTION_ID.test(id) && !choices.has(id)) {
      choices.set(id, snapshot.subscriptionName?.trim() || `Subscription ending in ${id.slice(-8)}`);
    }
  }

  const selectable = !snapshots.isError && choices.has(subscription);
  const queryKey = ["securenow-posture-preview", scope, subscription] as const;
  const posture = useQuery({
    queryKey,
    enabled: selectable,
    refetchOnWindowFocus: false,
    retry: false,
    queryFn: ({ signal }) => proxyJsonGet<PostureView>(
      `/api/proxy/v1/infra-evidence/azure-inventory/posture-preview?subscriptionId=${encodeURIComponent(subscription)}`,
      { signal, cache: "no-store" },
    ),
  });

  const reviewStillAvailable = review !== null && isExactPostureObservation(review) &&
    posture.data?.completeObservations.some((item) =>
      item.captureId === review.captureId && item.projectionSha256 === review.projectionSha256) === true;
  const canConfirm = canAdopt && selectable && !posture.isError && !posture.isFetching && reviewStillAvailable;

  async function confirmAdoption(): Promise<void> {
    if (!review || !canConfirm || adoptionInFlight.current) return;
    const scopeStamp = `${scope.tenantId}:${scope.workspaceId}:${scope.projectId}`;
    if (getOperatorScopeQueryKeySnapshot() !== scopeStamp) return;

    adoptionInFlight.current = true;
    setAdopting(true);
    setAdoptionError(null);
    setConfirmation(false);
    try {
      await adoptSecureNowPostureBaseline(review);
      if (getOperatorScopeQueryKeySnapshot() === scopeStamp) {
        setReview(null);
        setConfirmation(true);
        void queryClient.invalidateQueries({ queryKey, exact: true });
      }
    } catch {
      if (getOperatorScopeQueryKeySnapshot() === scopeStamp) {
        setAdoptionError("Could not confirm acceptance. Retry the same observation to check without creating a duplicate.");
      }
    } finally {
      adoptionInFlight.current = false;
      setAdopting(false);
    }
  }

  if (snapshots.isPending) return <p role="status">Loading subscriptions…</p>;
  if (snapshots.isError) return <p role="status">Could not load subscriptions. Close and reopen to retry.</p>;
  if (choices.size === 0) return <p role="status">No subscriptions found in the 25 most recent captures.</p>;

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center gap-2">
        <label htmlFor={select} className={OPERATOR_TYPOGRAPHY.body}>Subscription</label>
        <select id={select} value={selectable ? subscription : ""} disabled={adopting} onChange={(event) => {
          setSubscription(event.target.value);
          setReview(null);
          setAdoptionError(null);
          setConfirmation(false);
        }}
          className="rounded border border-neutral-300 bg-transparent px-2 py-1 text-sm focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-teal-700 dark:border-neutral-700">
          <option value="">Choose a subscription</option>
          {Array.from(choices, ([id, name]) => <option key={id} value={id}>{name}</option>)}
        </select>
      </div>
      <div aria-live="polite" className="space-y-2">
        {selectable && (posture.isPending || posture.isFetching) ? <p>Loading exposure history…</p> : null}
        {selectable && (posture.isError || (posture.isSuccess && !posture.data))
          ? <p>Could not load exposure history. Close and reopen to retry.</p> : null}
        {selectable && !posture.isError && !posture.isFetching && posture.data
          ? <PostureComparison view={posture.data} onReview={canAdopt && !adopting ? (observation) => {
            setConfirmation(false);
            setAdoptionError(null);
            setReview(observation);
          } : undefined} /> : null}
        {confirmation ? <p>Baseline acceptance confirmed. Earlier baselines were kept.</p> : null}
      </div>
      <ConfirmationDialog
        open={review !== null && canAdopt}
        onOpenChange={(open) => {
          if (!open && !adoptionInFlight.current) {
            setReview(null);
            setAdoptionError(null);
          }
        }}
        title="Accept this observation as baseline?"
        description={review
          ? `Observation from ${utcLabel(review.observedUtc)}, with ${review.intendedExposureCount} assets with intended exposure. Earlier accepted baselines remain in history.`
          : "Earlier accepted baselines remain in history."}
        variant="default"
        confirmLabel="Confirm acceptance"
        busy={adopting}
        confirmDisabled={!canConfirm}
        onConfirm={() => { void confirmAdoption(); }}
        extraContent={adoptionError ? <p role="alert">{adoptionError}</p> : null}
      />
    </div>
  );
}

export function PostureComparison({ view, onReview }: Readonly<{
  view: PostureView;
  onReview?: (observation: CompleteObservation) => void;
}>) {
  const latest = view.latestIntendedExposureCount;
  const delta = view.comparison === "known" && view.acceptedBaseline != null &&
    typeof latest === "number" && Number.isSafeInteger(latest) && latest >= 0 &&
    typeof view.baselineDelta === "number" && Number.isSafeInteger(view.baselineDelta) ? view.baselineDelta : null;
  const status = delta !== null ? "Comparable" : view.comparison === "incomparable" ? "Not comparable" : "Insufficient evidence";

  return (
    <div className="space-y-3" data-testid="securenow-posture-comparison">
      <StatusTag kind="neutral" label={status} />
      {view.acceptedBaseline ? (
        <p>Baseline accepted {utcLabel(view.acceptedBaseline.acceptedUtc)}. Its observation recorded{" "}
          {view.acceptedBaseline.intendedExposureCount} assets with intended exposure.</p>
      ) : <p>No usable accepted baseline is available for this subscription.</p>}
      {delta === null ? (
        <p>{withheldComparisonCopy(view)}</p>
      ) : (
        <p>Latest observation <strong>{latest}</strong> assets with intended exposure. Net change since baseline{" "}
          <strong>{signedCount(delta)}</strong>.
          {view.newlyExposedCount != null ? ` Newly observed since baseline ${view.newlyExposedCount}.` : null}
          {view.newlyResolvedCount != null && view.newlyResolvedCount > 0
            ? ` No longer exposed since baseline ${view.newlyResolvedCount}.`
            : null}
          {view.newlyExposedCriticalCount != null && view.newlyExposedCriticalCount > 0
            ? ` New exposure with evidenced criticality ${view.newlyExposedCriticalCount}.`
            : null}</p>
      )}
      {delta !== null && view.rollingWindowDelta != null && view.changePerDay != null ? (
        <p>Rolling window net change <strong>{signedCount(view.rollingWindowDelta)}</strong>
          {" "}({view.changePerDay.toFixed(3)} per day).
          {view.observedAboveBaselineDays != null && view.observedAboveBaselineDays > 0
            ? ` Observed above baseline for ${view.observedAboveBaselineDays} days.`
            : null}
          {view.sustainedAboveBaseline ? " Sustained deterioration above baseline across the window." : null}</p>
      ) : null}
      <h3 className={OPERATOR_TYPOGRAPHY.cardTitle}>Recent complete observations</h3>
      {view.completeObservations.length === 0 ? <p>No complete observations in the recent sample.</p> : (
        <ul className="space-y-2">
          {view.completeObservations.map((observation) => (
            <li key={`${observation.captureId}:${observation.projectionSha256}`}>
              <details>
                <summary>{utcLabel(observation.observedUtc)} — {observation.intendedExposureCount} assets with intended exposure</summary>
                <p className="break-all">Snapshot <code>{observation.captureId}</code></p>
                <p className="break-all">Projection <code>{observation.projectionSha256}</code></p>
                {onReview && isExactPostureObservation(observation)
                  ? <Button type="button" variant="outline" size="sm" onClick={() => onReview(observation)}>
                    Accept as baseline
                  </Button>
                  : null}
              </details>
            </li>
          ))}
        </ul>
      )}
      {view.recentSampleLimited ? <p>Showing a recent sample, not the full history.</p> : null}
      {view.operatorDecisionFollowUp ? <OperatorDecisionFollowUp followUp={view.operatorDecisionFollowUp} /> : null}
    </div>
  );
}

function OperatorDecisionFollowUp({ followUp }: Readonly<{
  followUp: NonNullable<PostureView["operatorDecisionFollowUp"]>;
}>) {
  return (
    <div className="space-y-3 border-t border-neutral-200 pt-3 dark:border-neutral-800" data-testid="operator-decision-follow-up">
      <h3 className={OPERATOR_TYPOGRAPHY.cardTitle}>Operator decision context</h3>
      <p className={OPERATOR_TYPOGRAPHY.helper}>
        Read-only. Distinguishes modeled risk changes from visibility limits, compares weekly remediation options, and surfaces decision-to-verification workflow context.
      </p>
      {followUp.riskVisibility ? (
        <div className="space-y-1">
          <h4 className={OPERATOR_TYPOGRAPHY.body}>Risk versus visibility (ingress scope)</h4>
          <p>{followUp.riskVisibility.plainLanguageSummary}</p>
          {followUp.riskVisibility.limitation ? <p>{followUp.riskVisibility.limitation}</p> : null}
          {followUp.riskVisibility.continuingAssetChanges.length > 0 ? (
            <ul className="list-disc pl-5">
              {followUp.riskVisibility.continuingAssetChanges.map((item) => (
                <li key={item.summary}>{item.summary}</li>
              ))}
            </ul>
          ) : null}
        </div>
      ) : null}
      {followUp.evidenceGapPanels.length > 0 ? (
        <div className="space-y-1">
          <h4 className={OPERATOR_TYPOGRAPHY.body}>Evidence gaps</h4>
          <ul className="space-y-2">
            {followUp.evidenceGapPanels.map((panel) => (
              <li key={`${panel.presentation}:${panel.missingEvidence}`}>
                <StatusTag kind="neutral" label={panel.presentation.replaceAll("-", " ")} />
                <p>{panel.missingEvidence}</p>
                <p className={OPERATOR_TYPOGRAPHY.helper}>{panel.readOnlyNextStep}</p>
              </li>
            ))}
          </ul>
        </div>
      ) : null}
      {followUp.weeklyShortlist ? (
        <div className="space-y-1">
          <h4 className={OPERATOR_TYPOGRAPHY.body}>Weekly remediation shortlist</h4>
          <p>{followUp.weeklyShortlist.advisoryBundle.summary}</p>
          <p className={OPERATOR_TYPOGRAPHY.helper}>
            Advisory paths covered {followUp.weeklyShortlist.advisoryBundle.coveredPathCount}; severity baseline covered{" "}
            {followUp.weeklyShortlist.severityBaseline.coveredPathCount}.
            {followUp.weeklyShortlist.claimsOptimality ? "" : " Not shown as optimal."}
          </p>
        </div>
      ) : null}
      {followUp.preChangeConsequence ? (
        <div className="space-y-1" data-testid="pre-change-consequence-card">
          <h4 className={OPERATOR_TYPOGRAPHY.body}>Pre-change security consequence</h4>
          <StatusTag kind="neutral" label={followUp.preChangeConsequence.status.replaceAll("-", " ")} />
          <ul className="list-disc pl-5">
            {followUp.preChangeConsequence.pathOutcomes.map((outcome) => (
              <li key={outcome.pathId}>{outcome.pathId}: {outcome.effect}</li>
            ))}
          </ul>
          <p className={OPERATOR_TYPOGRAPHY.helper}>
            Verification: {followUp.preChangeConsequence.verification.state}
            {followUp.preChangeConsequence.verification.reportingLine
              ? ` — ${followUp.preChangeConsequence.verification.reportingLine}`
              : ""}
            {followUp.preChangeConsequence.authorizesApproval ? "" : ". Forecast only; not an approval."}
          </p>
        </div>
      ) : null}
      {followUp.combinedRiskCase ? (
        <div className="space-y-1" data-testid="combined-risk-case">
          <h4 className={OPERATOR_TYPOGRAPHY.body}>Combined risk case</h4>
          <p>{followUp.combinedRiskCase.combinedRiskSummary}</p>
          <p className={OPERATOR_TYPOGRAPHY.helper}>{followUp.combinedRiskCase.suggestedFirstAction}</p>
        </div>
      ) : null}
      {followUp.repeatableEvidenceCheck ? (
        <div className="space-y-1" data-testid="repeatable-evidence-check">
          <h4 className={OPERATOR_TYPOGRAPHY.body}>Repeatable evidence check</h4>
          <p className={OPERATOR_TYPOGRAPHY.helper}>
            {followUp.repeatableEvidenceCheck.template.templateId} v{followUp.repeatableEvidenceCheck.template.templateVersion}
          </p>
          {followUp.repeatableEvidenceCheck.matches.length > 0 ? (
            <ul className="list-disc pl-5">
              {followUp.repeatableEvidenceCheck.matches.map((match) => (
                <li key={match.assetId}>{match.assetId}: {match.result}</li>
              ))}
            </ul>
          ) : (
            <p>{followUp.repeatableEvidenceCheck.limitations[0] ?? "No matches in scope."}</p>
          )}
        </div>
      ) : null}
    </div>
  );
}
