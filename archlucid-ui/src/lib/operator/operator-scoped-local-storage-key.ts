import { readOperatorScopeFromStorage } from "@/lib/operator/operator-scope-storage";

/** Operator tenant/workspace/project suffix for browser `localStorage` keys that must not leak across scope switches. */
export function operatorScopedLocalStorageKey(prefix: string): string {
  const scope = readOperatorScopeFromStorage();

  if (scope === null) {
    return `${prefix}unscoped`;
  }

  return `${prefix}${scope.tenantId}:${scope.workspaceId}:${scope.projectId}`;
}