"use client";

import { useMemo } from "react";
import { usePathname } from "next/navigation";

import { usePolicyPacksListQuery } from "@/hooks/use-policy-packs-list-query";
import { policyPacksHubPathFromPathname } from "@/lib/product-line/securenow-compliance-routes";
import { resolveNextPolicyPackInList } from "@/lib/resolve-next-policy-pack-in-list";

import { PolicyPackDetailNextPackFooter } from "./PolicyPackDetailNextPackFooter";

export type PolicyPackDetailNextPackFooterClientProps = {
  readonly policyPackId: string;
  readonly reviewId?: string;
};

/** Loads workspace pack list context and renders the next-pack footer when available. */
export function PolicyPackDetailNextPackFooterClient(
  props: PolicyPackDetailNextPackFooterClientProps,
): React.JSX.Element | null {
  const packsQuery = usePolicyPacksListQuery();
  const packs = packsQuery.data ?? [];
  const hubPath = policyPacksHubPathFromPathname(usePathname());
  const nextPack = useMemo(
    () => resolveNextPolicyPackInList(packs, props.policyPackId, props.reviewId, hubPath),
    [hubPath, packs, props.policyPackId, props.reviewId],
  );

  if (nextPack === null) {
    return null;
  }

  return <PolicyPackDetailNextPackFooter target={nextPack} />;
}
