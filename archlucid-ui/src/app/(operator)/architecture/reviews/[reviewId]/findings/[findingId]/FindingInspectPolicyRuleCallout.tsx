"use client";

import { cn } from "@/lib/utils";
import Link from "next/link";
import { useMemo, useState } from "react";
import type { ReactElement } from "react";

import { FindingPolicyTraceabilityBadges } from "@/components/findings/FindingPolicyTraceabilityBadges";
import { StatusTag } from "@/components/ui/status-tag";
import { useEffectivePolicyPacksQuery } from "@/hooks/use-effective-policy-packs-query";
import type {
  FindingPolicyCitationLink,
  FindingPolicyPackCitationLink,
} from "@/lib/findings/finding-policy-evidence-citations";
import {
  buildPolicyRulePreviewFallback,
  isStoredPolicyRuleId,
  lookupPolicyRulePreviewInEffectivePacks,
  POLICY_REMEDIATION_GUIDANCE_NOT_STORED,
  POLICY_RULE_ID_NOT_STORED,
  type PolicyRulePreview,
} from "@/lib/policy/policy-rule-preview-lookup";
import { policyPacksRuleHref } from "@/lib/policy/policy-packs-deep-link";
import { OPERATOR_LINK, OPERATOR_NAV_GROUP_LABEL, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

export type FindingInspectPolicyRuleCalloutProps = {
  readonly pack: FindingPolicyPackCitationLink | null;
  readonly policy: FindingPolicyCitationLink;
  readonly className?: string;
};

function initialPreview(
  pack: FindingPolicyPackCitationLink | null,
  policy: FindingPolicyCitationLink,
): PolicyRulePreview {
  return buildPolicyRulePreviewFallback({
    ruleId: policy.ruleId,
    ruleLabel: policy.ruleLabel,
    packId: pack?.packId ?? null,
    packName: pack?.packName ?? null,
  });
}

/** Inline customer policy rule text shown before architecture evidence on finding inspect. */
export function FindingInspectPolicyRuleCallout(props: FindingInspectPolicyRuleCalloutProps): ReactElement {
  const { pack, policy, className } = props;
  const { data: effective, isPending, isError, error } = useEffectivePolicyPacksQuery();
  const loading = isPending;
  const loadError = isError ? (error instanceof Error ? error.message : "Could not load policy rule text.") : null;

  const preview = useMemo(() => {
    const packId = pack?.packId?.trim();

    if (effective === undefined || !packId) {
      return initialPreview(pack, policy);
    }

    const citedPacks = effective.packs.filter((candidate) => candidate.policyPackId?.trim() === packId);

    return (
      lookupPolicyRulePreviewInEffectivePacks(policy.ruleId, citedPacks) ??
      initialPreview(pack, policy)
    );
  }, [effective, pack, policy]);

  const violationLabel =
    pack !== null && pack.packName.trim().length > 0
      ? `Policy pack: ${pack.packName}`
      : "Policy pack name was not stored.";

  return (
    <div
      className={cn(
        "rounded-md border border-neutral-200 bg-neutral-50/80 p-4 dark:border-neutral-700 dark:bg-neutral-900/40",
        className,
      )}
      data-testid="finding-inspect-policy-rule-callout"
    >
      <div className="flex flex-wrap items-center gap-2">
        <StatusTag kind="needs-attention" label={violationLabel} data-testid="finding-inspect-policy-violation-tag" />
        <p className={cn("m-0 font-semibold text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>Customer policy rule</p>
      </div>

      <div className="mt-3 space-y-3">
        <FindingPolicyTraceabilityBadges pack={pack} policy={policy} />

        <div>
          <p className={cn("m-0 text-al-text-secondary", OPERATOR_NAV_GROUP_LABEL)}>
            Rule ID
          </p>
          <p
            className={cn("m-0 mt-1 font-mono font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}
            data-testid="finding-inspect-policy-rule-id"
          >
            {isStoredPolicyRuleId(preview.ruleId) ? preview.ruleId : POLICY_RULE_ID_NOT_STORED}
          </p>
        </div>

        <div>
          <p className={cn("m-0 text-al-text-secondary", OPERATOR_NAV_GROUP_LABEL)}>
            Rule text
          </p>
          <p
            className={cn("m-0 mt-1 font-medium leading-relaxed text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}
            data-testid="finding-inspect-policy-rule-text"
          >
            {preview.description}
          </p>
          {preview.hasCuratedRuleText ? null : (
            <p className={cn("m-0 mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} role="note">
              Curated rule text was not stored on the effective policy pack for this finding.
            </p>
          )}
          <p className={cn("m-0 mt-2 leading-relaxed text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
            <span className="font-medium text-al-text-primary">Remediation: </span>
            {preview.remediationGuidance.trim().length > 0
              ? preview.remediationGuidance
              : POLICY_REMEDIATION_GUIDANCE_NOT_STORED}
          </p>
        </div>

        {loading ? (
          <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} role="status">
            Loading policy pack rule text…
          </p>
        ) : null}

        {loadError !== null ? (
          <p className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)} role="alert">
            {loadError}
          </p>
        ) : null}

        {isStoredPolicyRuleId(preview.ruleId) ? (
          <Link
            href={policyPacksRuleHref(preview.ruleId)}
            className={cn("inline-block", OPERATOR_LINK.optional)}
          >
            Open full rule in Policy Packs
          </Link>
        ) : null}
      </div>
    </div>
  );
}
