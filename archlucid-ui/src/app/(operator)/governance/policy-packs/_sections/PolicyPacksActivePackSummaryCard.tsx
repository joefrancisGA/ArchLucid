import Link from "next/link";

import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { StatusTag } from "@/components/ui/status-tag";
import { formatActivePolicyPackSummaryBody } from "@/lib/policy/policy-pack-enforced-rules";
import { policyPackBuyerGovernanceDetailHref } from "@/lib/policy/policy-pack-buyer-label";
import { parsePolicyPackContentDocument } from "@/lib/policy/policy-pack-impact-preview";
import { POLICY_PACKS_ACTIVE_PACK_CARD_TITLE } from "@/lib/policy/policy-packs-page";
import { policyPackTypeBuyerDisplayLabel } from "@/lib/policy/policy-pack-type-label";
import {
  OPERATOR_KPI_CARD_DESCRIPTION,
  OPERATOR_KPI_CARD_TITLE,
  OPERATOR_LINK,
  OPERATOR_TYPOGRAPHY,
} from "@/lib/design-tokens";
import type { EffectivePolicyPackSet, PolicyPack } from "@/types/policy-packs";
import { cn } from "@/lib/utils";

export type PolicyPacksActivePackSummaryCardProps = {
  readonly effective: EffectivePolicyPackSet | null;
  readonly selectedPack: PolicyPack | undefined;
  readonly enforcedRuleCount: number;
  readonly canMutatePacks: boolean;
  readonly onOpenCatalog: () => void;
};

export function PolicyPacksActivePackSummaryCard(props: PolicyPacksActivePackSummaryCardProps) {
  const {
    effective,
    selectedPack,
    enforcedRuleCount,
    canMutatePacks,
    onOpenCatalog,
  } = props;
  const effectiveNotLoaded = effective === null;
  const activePack = effective?.packs[0];
  const registeredActivePack =
    activePack?.policyPackId && activePack.policyPackId === selectedPack?.policyPackId ? selectedPack : undefined;
  const packName = effectiveNotLoaded
    ? "Not loaded"
    : activePack === undefined
      ? "No active pack"
      : activePack.name?.trim() || registeredActivePack?.name?.trim() || "Pack name not returned";
  const packVersion = activePack?.version?.trim();
  const packType = activePack?.packType?.trim() || registeredActivePack?.packType || "";
  const ruleSetId = parsePolicyPackContentDocument(activePack?.contentJson ?? undefined)?.metadata?.ruleSetId;
  const detailHref = typeof ruleSetId === "string" ? policyPackBuyerGovernanceDetailHref(ruleSetId) : null;

  return (
    <Card data-testid="policy-packs-active-pack-summary">
      <CardHeader className="pb-2">
        <CardTitle className={OPERATOR_KPI_CARD_TITLE}>{POLICY_PACKS_ACTIVE_PACK_CARD_TITLE}</CardTitle>
      </CardHeader>
      <CardContent className="space-y-3 pt-0">
        <div className="flex flex-wrap items-center gap-2">
          <p className={cn("m-0 font-semibold text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>{packName}</p>
          {!effectiveNotLoaded ? (
            <StatusTag
              kind={activePack ? "ready" : "neutral"}
              label={activePack ? "Enabled in workspace" : "Not in scope"}
            />
          ) : null}
          {activePack ? (
            <StatusTag
              kind="neutral"
              label={packVersion ? `Version ${packVersion}` : "Version not returned"}
            />
          ) : null}
        </div>
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_KPI_CARD_DESCRIPTION)}>
          {effectiveNotLoaded
            ? "Effective policy pack set not loaded for this workspace scope."
            : activePack === undefined
              ? "No active pack is resolved for this workspace scope."
              : formatActivePolicyPackSummaryBody(packName, enforcedRuleCount)}
        </p>
        {effective !== null && effective.packs.length > 0 ? (
          <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
            Resolved active pack for this workspace scope — not every registered catalog pack.
          </p>
        ) : null}
        <dl className={cn("m-0 grid gap-2 sm:grid-cols-2", OPERATOR_TYPOGRAPHY.helper)}>
          <div>
            <dt className="text-al-text-secondary">Scope</dt>
            <dd className="m-0 text-al-text-primary">Workspace</dd>
          </div>
          <div>
            <dt className="text-al-text-secondary">Pack type</dt>
            <dd className="m-0 text-al-text-primary">{policyPackTypeBuyerDisplayLabel(packType)}</dd>
          </div>
          <div>
            <dt className="text-al-text-secondary">Enforced rules</dt>
            <dd className="m-0 text-al-text-primary">{enforcedRuleCount}</dd>
          </div>
        </dl>
        <div className="flex flex-wrap gap-2 pt-1">
          {canMutatePacks ? (
            <button
              type="button"
              className={cn(
                "inline-flex min-h-7 items-center rounded-md border border-neutral-300 bg-white px-2.5 py-1 text-al-text-primary shadow-sm hover:bg-al-surface-raised dark:border-neutral-600 dark:bg-neutral-900",
                OPERATOR_TYPOGRAPHY.nativeControlLabel,
              )}
              onClick={onOpenCatalog}
            >
              Open workspace packs
            </button>
          ) : detailHref !== null ? (
            <Link className={OPERATOR_LINK.inline} href={detailHref}>
              View pack details
            </Link>
          ) : activePack ? (
            <span className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>View enforced rules below</span>
          ) : null}
        </div>
      </CardContent>
    </Card>
  );
}
