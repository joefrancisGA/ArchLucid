/** Scoped findings queue empty — not a workspace-wide or project all-clear. */
export const GOVERNANCE_FINDINGS_SCOPED_VIEW_EMPTY_TITLE = "No findings in this view." as const;

export const GOVERNANCE_FINDINGS_CRITICAL_IN_VIEW_LABEL = "Critical findings in this view" as const;

export function resolveGovernanceFindingsQueueSuccessfulEmptyTitle(input: {
  readonly isAssignedToMe: boolean;
  readonly hasInhabitedEmptyCopy: boolean;
  readonly secureNowCollectionMissing: boolean;
  readonly hasWorkspaceScopeTeaching: boolean;
}): string | null {
  if (
    input.isAssignedToMe
    || input.hasInhabitedEmptyCopy
    || input.secureNowCollectionMissing
    || input.hasWorkspaceScopeTeaching
  ) {
    return null;
  }

  return GOVERNANCE_FINDINGS_SCOPED_VIEW_EMPTY_TITLE;
}