import { useQuery } from "@tanstack/react-query";

import { operatorQueryKeys } from "@/lib/query/operator-query-keys";
import { fetchTenantWorkOwnershipDeletePolicy } from "@/lib/tenant-work-ownership-delete-policy-client";

type UseWorkOwnershipDeletePolicyQueryOptions = {
  readonly enabled?: boolean;
};

export function useWorkOwnershipDeletePolicyQuery(options?: UseWorkOwnershipDeletePolicyQueryOptions) {
  return useQuery({
    queryKey: operatorQueryKeys.tenantWorkOwnershipDeletePolicy,
    queryFn: fetchTenantWorkOwnershipDeletePolicy,
    enabled: options?.enabled ?? true,
    staleTime: 60_000,
  });
}
