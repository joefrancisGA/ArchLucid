import { cn } from "@/lib/utils";
import Link from "next/link";
import type { ReactElement } from "react";

import { PolicyAtCommitScopeSummary } from "@/components/policy/PolicyAtCommitScopeSummary";
import { PolicyPackInfluenceHonestyChip } from "@/components/reviews/PolicyPackInfluenceHonestyChip";
import { StatusTag } from "@/components/ui/status-tag";
import { DeferredChunkLoading } from "@/components/ui/deferred-chunk-loading";
import {
  COMPARE_GOVERNANCE_CURRENT_EFFECTIVE_DISCLAIMER,
  type CompareEffectiveGovernanceAtCommitSnapshot,
  type CompareGovernanceDiffView,
  type CompareManifestGovernanceSnapshot,
} from "@/lib/compare-effective-governance-diff";
import { DESIGN_TOKENS, OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { POLICY_PACK_CLOUD_MISMATCH_MESSAGE } from "@/lib/review-quality/review-intake-quality-gates";
import {
  buildPolicyPacksImpactPreviewHref,
  resolveCompareGovernancePackImpactHandoff,
} from "@/lib/policy-packs-review-handoff";
import { COMPARE_GOVERNANCE_DIFF_EMPTY_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-governance-diff-empty-not-load-failure-copy";
import { CompareGovernanceDiffEmptyPartialHonesty } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareGovernanceDiffEmptyPartialHonesty";
import { ArchLucidSealedReviewBuyerPathAuto } from "@/components/product-line/ArchLucidSealedReviewBuyerPathAuto";

export type CompareGovernanceDiffPanelProps = {
  readonly view: CompareGovernanceDiffView | null;
  readonly loading: boolean;
  readonly softFailureMessage: string | null;
  readonly hideCurrentEffectiveDisclaimer?: boolean;
  readonly baselineCloudMismatchDetail?: string | null;
  readonly targetCloudMismatchDetail?: string | null;
  readonly targetRunId?: string | null;
  readonly policyPacksHubPath?: string;
};

function formatRuleSetLabel(ruleSetId: string | null, ruleSetVersion: string | null): string {
  if (ruleSetId === null) {
    return "Rule set id was not stored.";
  }

  if (ruleSetVersion !== null && ruleSetVersion.length > 0) {
    return `${ruleSetId} v${ruleSetVersion}`;
  }

  return `${ruleSetId} · Rule set version was not stored.`;
}

function formatCompareGovernanceChangeSide(
  value: string | null | undefined,
  side: "baseline" | "updated",
): string {
  if (value === null || value === undefined) {
    return side === "baseline" ? "Baseline value was not stored." : "Updated value was not stored.";
  }

  if (value.trim().length === 0) {
    return side === "baseline" ? "Baseline value was stored empty." : "Updated value was stored empty.";
  }

  return value;
}

function renderAtCommitSnapshot(
  label: string,
  manifest: CompareManifestGovernanceSnapshot,
  testIdPrefix: string,
  policyPacksHubPath?: string,
): ReactElement {
  const snapshot: CompareEffectiveGovernanceAtCommitSnapshot | null = manifest.atCommit;

  if (snapshot === null) {
    return (
      <div
        className="rounded-md border border-neutral-200 px-3 py-2 dark:border-neutral-800"
        data-testid={`${testIdPrefix}-no-at-commit`}
      >
        <p className={cn("m-0 font-semibold text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>{label}</p>
        <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
          Policy at commit was not stored.
        </p>
      </div>
    );
  }

  if (!snapshot.hasEffectivePolicy) {
    return (
      <div
        className="rounded-md border border-neutral-200 px-3 py-2 dark:border-neutral-800"
        data-testid={`${testIdPrefix}-empty-at-commit`}
      >
        <p className={cn("m-0 font-semibold text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>{label}</p>
        <PolicyAtCommitScopeSummary
          snapshot={snapshot}
          testIdPrefix={`${testIdPrefix}-scope`}
          policyPacksHubPath={policyPacksHubPath}
        />
      </div>
    );
  }

  return (
    <div
      className="rounded-md border border-neutral-200 px-3 py-2 dark:border-neutral-800"
      data-testid={`${testIdPrefix}-at-commit`}
    >
      <p className={cn("m-0 font-semibold text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>{label}</p>
      <div className="mt-2">
        <PolicyAtCommitScopeSummary
          snapshot={snapshot}
          testIdPrefix={`${testIdPrefix}-scope`}
          policyPacksHubPath={policyPacksHubPath}
        />
      </div>
    </div>
  );
}

/**
 * Surfaces effective governance delta between compared committed reviews.
 * Uses persisted policy-at-commit snapshots when present; current effective scope is labeled separately.
 */
export function CompareGovernanceDiffPanel(props: CompareGovernanceDiffPanelProps): ReactElement | null {
  const { view, loading, softFailureMessage } = props;

  if (loading) {
    return (
      <DeferredChunkLoading
        label="Loading policy pack basis for this comparison…"
        variant="panel"
        testId="compare-governance-diff-loading"
        className="mt-6"
      />
    );
  }

  if (view === null) {
    if (softFailureMessage !== null) {
      return null;
    }
    return (
      <section
        id="compare-governance-diff"
        aria-labelledby="compare-governance-diff-empty-heading"
        className="mt-6 rounded-md border border-neutral-200 bg-white p-4 dark:border-neutral-800 dark:bg-neutral-950"
        data-testid="compare-governance-diff-empty-not-load-failure"
      >
        <h2
          id="compare-governance-diff-empty-heading"
          className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}
        >
          Policy pack diff
        </h2>
        <p className={cn("m-0 mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
          {COMPARE_GOVERNANCE_DIFF_EMPTY_NOT_LOAD_FAILURE_LINE}
        </p>
        <div className="mt-2">
          <CompareGovernanceDiffEmptyPartialHonesty />
        </div>
      </section>
    );
  }

  const hasStoredRuleSetBasis =
    view.baselineManifest.ruleSetId !== null &&
    view.baselineManifest.ruleSetVersion !== null &&
    view.targetManifest.ruleSetId !== null &&
    view.targetManifest.ruleSetVersion !== null;

  return (
    <section
      id="compare-governance-diff"
      aria-labelledby="compare-governance-diff-heading"
      className="mt-6 rounded-md border border-neutral-200 bg-white p-4 dark:border-neutral-800 dark:bg-neutral-950"
      data-testid="compare-governance-diff-panel"
    >
      <h2
        id="compare-governance-diff-heading"
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}
      >
        Policy pack diff
      </h2>
      <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
        Policy pack basis and compliance rule keys for approval and compliance buyers — alongside the manifest structural diff above.
      </p>
      <PolicyPackInfluenceHonestyChip className="mt-3" />

      {props.targetRunId !== null &&
      props.targetRunId !== undefined &&
      props.targetRunId.trim().length > 0 &&
      view.manifestRuleSetChanges.length > 0 ? (
        <p className={cn("m-0 mt-3", OPERATOR_TYPOGRAPHY.helper)} data-testid="compare-governance-impact-preview-link">
          <Link
            className={OPERATOR_LINK.inline}
            href={buildPolicyPacksImpactPreviewHref(
              resolveCompareGovernancePackImpactHandoff(
                props.targetRunId,
                view.baselineManifest.atCommit?.packAssignments[0]?.policyPackId ??
                  view.baselineManifest.ruleSetId,
                view.targetManifest.atCommit?.packAssignments[0]?.policyPackId ?? view.targetManifest.ruleSetId,
              ),
              props.policyPacksHubPath,
            )}
          >
            Open pack impact preview for this comparison
          </Link>
        </p>
      ) : null}

      {view.usesCurrentEffectiveOnly && props.hideCurrentEffectiveDisclaimer !== true ? (
        <p
          className={cn("m-0 mt-3", DESIGN_TOKENS.callout.warn, "p-3 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="compare-governance-current-effective-disclaimer"
        >
          {COMPARE_GOVERNANCE_CURRENT_EFFECTIVE_DISCLAIMER}
        </p>
      ) : null}

      {softFailureMessage !== null ? (
        <p className={cn("m-0 mt-3 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="compare-governance-soft-failure">
          Some policy inputs could not be loaded ({softFailureMessage}). Showing partial results.
        </p>
      ) : null}

      <dl className="m-0 mt-4 grid gap-3 sm:grid-cols-2">
        <div className="rounded-md border border-neutral-200 px-3 py-2 dark:border-neutral-800">
          <dt className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>Baseline review rule set</dt>
          <dd className={cn("m-0 mt-1 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
            {formatRuleSetLabel(view.baselineManifest.ruleSetId, view.baselineManifest.ruleSetVersion)}
          </dd>
          {props.baselineCloudMismatchDetail !== null && props.baselineCloudMismatchDetail !== undefined ? (
            <p
              className={cn("m-0 mt-2 text-amber-900 dark:text-amber-100", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="compare-governance-baseline-cloud-mismatch"
            >
              {POLICY_PACK_CLOUD_MISMATCH_MESSAGE} {props.baselineCloudMismatchDetail}
            </p>
          ) : null}
        </div>
        <div className="rounded-md border border-neutral-200 px-3 py-2 dark:border-neutral-800">
          <dt className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>Updated review rule set</dt>
          <dd className={cn("m-0 mt-1 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
            {formatRuleSetLabel(view.targetManifest.ruleSetId, view.targetManifest.ruleSetVersion)}
          </dd>
          {props.targetCloudMismatchDetail !== null && props.targetCloudMismatchDetail !== undefined ? (
            <p
              className={cn("m-0 mt-2 text-amber-900 dark:text-amber-100", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="compare-governance-target-cloud-mismatch"
            >
              {POLICY_PACK_CLOUD_MISMATCH_MESSAGE} {props.targetCloudMismatchDetail}
            </p>
          ) : null}
        </div>
      </dl>

      {view.manifestRuleSetChanges.length > 0 ? (
        <ul className="m-0 mt-3 list-none space-y-2 p-0" data-testid="compare-governance-rule-set-changes">
          {view.manifestRuleSetChanges.map((change) => (
            <li
              key={change.field}
              className="rounded-md border border-neutral-200 bg-neutral-50/80 px-3 py-2 dark:border-neutral-800 dark:bg-neutral-900/40"
            >
              <StatusTag kind="needs-attention" label={`Changed ${change.field}`} />
              <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                {formatCompareGovernanceChangeSide(change.baselineValue, "baseline")} →{" "}
                {formatCompareGovernanceChangeSide(change.targetValue, "updated")}
              </p>
            </li>
          ))}
        </ul>
      ) : (
        <p
          className={cn("m-0 mt-3 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}
          data-testid={hasStoredRuleSetBasis
            ? "compare-governance-no-rule-set-change"
            : "compare-governance-incomplete-rule-set-basis"}
        >
          {hasStoredRuleSetBasis
            ? "Committed reviews share the same policy pack rule set basis."
            : "The stored policy pack rule set basis is incomplete."}
        </p>
      )}

      <div className="mt-4 grid gap-3 sm:grid-cols-2" data-testid="compare-governance-at-commit-section">
        {renderAtCommitSnapshot(
          "Baseline policy at commit",
          view.baselineManifest,
          "compare-governance-baseline",
          props.policyPacksHubPath,
        )}
        {renderAtCommitSnapshot(
          "Updated policy at commit",
          view.targetManifest,
          "compare-governance-target",
          props.policyPacksHubPath,
        )}
      </div>

      {view.currentEffective !== null ? (
        <div className="mt-4 space-y-2" data-testid="compare-governance-current-effective">
          <p className={cn("m-0 font-semibold text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
            Current scope effective assignments ({view.currentEffective.packAssignments.length})
          </p>
          <ul className="m-0 list-none space-y-1 p-0">
            {view.currentEffective.packAssignments.map((row) => (
              <li key={row.policyPackId} className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                <code className={cn("font-mono", OPERATOR_TYPOGRAPHY.micro)}>{row.policyPackId}</code> · {row.name} · v{row.version}
              </li>
            ))}
          </ul>
          <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
            Compliance rule keys in current effective merge:{" "}
            <strong>{view.currentEffective.complianceRuleKeyCount}</strong>
            {view.materialComplianceRuleKeyChanges.length > 0
              ? ` · ${view.materialComplianceRuleKeyChanges.length} key delta(s) in comparison view`
              : null}
          </p>
        </div>
      ) : null}

      <ArchLucidSealedReviewBuyerPathAuto testId="compare-governance-diff-sealed-review-buyer-path" />
    </section>
  );
}
