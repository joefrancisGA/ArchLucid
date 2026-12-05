"use client";

import { useQuery } from "@tanstack/react-query";
import { useId, useState } from "react";

import { Button } from "@/components/ui/button";
import { StatusTag } from "@/components/ui/status-tag";
import { useInfraEvidenceSnapshotsQuery } from "@/hooks/use-infra-evidence-snapshots-query";
import { useOperatorScopeQueryKey } from "@/hooks/use-operator-scope-query-key";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { proxyJsonGet } from "@/lib/proxy-json-client";

type PostureView = {
  comparison: "known" | "unknown" | "incomparable";
  reason: string;
  acceptedBaseline: { acceptedUtc: string; observedUtc: string; intendedExposureCount: number } | null;
  latestIntendedExposureCount: number | null;
  baselineDelta: number | null;
  newlyExposedCount: number | null;
  recentSampleLimited: boolean;
  completeObservations: readonly {
    captureId: string;
    observedUtc: string;
    projectionSha256: string;
    intendedExposureCount: number;
  }[];
};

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

function withheldComparisonCopy(view: PostureView): string {
  if (view.comparison === "incomparable") {
    return "The latest observation used a different assessment method. No change is shown.";
  }
  switch (view.reason) {
    case "latest_coverage_incomplete": return "Coverage from the latest observation is incomplete.";
    case "recent_observation_missing": return "No observation is recent enough to compare.";
    case "accepted_baseline_unavailable": return "An accepted observation is needed before a change can be measured.";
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
  const [subscription, setSubscription] = useState("");
  const snapshots = useInfraEvidenceSnapshotsQuery(1, 25);
  const choices = new Map<string, string>();
  for (const snapshot of snapshots.data?.items ?? []) {
    const id = snapshot.subscriptionId?.trim().toLowerCase();
    if (id && id !== EMPTY_SUBSCRIPTION && SUBSCRIPTION_ID.test(id) && !choices.has(id)) {
      choices.set(id, snapshot.subscriptionName?.trim() || `Subscription ending in ${id.slice(-8)}`);
    }
  }

  const selectable = !snapshots.isError && choices.has(subscription);
  const posture = useQuery({
    queryKey: ["securenow-posture-preview", scope, subscription],
    enabled: selectable,
    refetchOnWindowFocus: false,
    retry: false,
    queryFn: ({ signal }) => proxyJsonGet<PostureView>(
      `/api/proxy/v1/infra-evidence/azure-inventory/posture-preview?subscriptionId=${encodeURIComponent(subscription)}`,
      { signal, cache: "no-store" },
    ),
  });

  if (snapshots.isPending) return <p role="status">Loading subscriptions…</p>;
  if (snapshots.isError) return <p role="status">Could not load subscriptions. Close and reopen to retry.</p>;
  if (choices.size === 0) return <p role="status">No subscriptions found in the 25 most recent captures.</p>;

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center gap-2">
        <label htmlFor={select} className={OPERATOR_TYPOGRAPHY.body}>Subscription</label>
        <select id={select} value={selectable ? subscription : ""} onChange={(event) => setSubscription(event.target.value)}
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
          ? <PostureComparison view={posture.data} /> : null}
      </div>
    </div>
  );
}

export function PostureComparison({ view }: Readonly<{ view: PostureView }>) {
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
          {view.newlyExposedCount != null ? ` Newly observed since baseline ${view.newlyExposedCount}.` : null}</p>
      )}
      <h3 className={OPERATOR_TYPOGRAPHY.cardTitle}>Recent complete observations</h3>
      {view.completeObservations.length === 0 ? <p>No complete observations in the recent sample.</p> : (
        <ul className="space-y-2">
          {view.completeObservations.map((observation) => (
            <li key={`${observation.captureId}:${observation.projectionSha256}`}>
              <details>
                <summary>{utcLabel(observation.observedUtc)} — {observation.intendedExposureCount} assets with intended exposure</summary>
                <p className="break-all">Snapshot <code>{observation.captureId}</code></p>
                <p className="break-all">Projection <code>{observation.projectionSha256}</code></p>
              </details>
            </li>
          ))}
        </ul>
      )}
      {view.recentSampleLimited ? <p>Showing a recent sample, not the full history.</p> : null}
    </div>
  );
}
