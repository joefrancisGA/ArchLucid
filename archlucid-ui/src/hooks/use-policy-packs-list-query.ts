"use client";

import { useOperatorScopeQueryKey } from "@/hooks/use-operator-scope-query-key";
import { listPolicyPacks } from "@/lib/api";
import { createOperatorQueryHook } from "@/lib/query/create-operator-query-hook";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";
import type { PolicyPack } from "@/types/policy-packs";

type UsePolicyPacksListQueryOptions = {
  readonly enabled?: boolean;
};

/** Workspace policy-pack catalog. Scope is in the key so a tenant switch cannot reuse another tenant's list. */
export function usePolicyPacksListQuery(options?: UsePolicyPacksListQueryOptions) {
  const scope = useOperatorScopeQueryKey();

  return createOperatorQueryHook<PolicyPack[]>({
    queryKey: operatorQueryKeys.policyPacksList(scope),
    queryFn: listPolicyPacks,
    enabled: options?.enabled ?? true,
  });
}
