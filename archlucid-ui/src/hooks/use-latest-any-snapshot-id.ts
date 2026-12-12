"use client";

import { useQuery } from "@tanstack/react-query";

import { useOperatorScopeQueryKey } from "@/hooks/use-operator-scope-query-key";
import { resolveLatestAnySnapshotId } from "@/lib/product-line/resolve-latest-any-snapshot-id";

export function useLatestAnySnapshotId(enabled: boolean): string | null {
  const scope = useOperatorScopeQueryKey();
  const query = useQuery({
    queryKey: ["securenow", "latest-any-snapshot-id", scope],
    queryFn: resolveLatestAnySnapshotId,
    enabled,
    retry: false,
    staleTime: 60_000,
  });

  const id = typeof query.data === "string" ? query.data.trim() : "";

  return id.length > 0 ? id : null;
}