import { describe, expect, it } from "vitest";

import {
  GOVERNANCE_FINDINGS_SCOPED_VIEW_EMPTY_TITLE,
  resolveGovernanceFindingsQueueSuccessfulEmptyTitle,
} from "@/lib/governance/governance-findings-queue-scoped-view-copy";

describe("resolveGovernanceFindingsQueueSuccessfulEmptyTitle", () => {
  it("returns scoped empty title for a successful authorized empty queue", () => {
    expect(
      resolveGovernanceFindingsQueueSuccessfulEmptyTitle({
        isAssignedToMe: false,
        hasInhabitedEmptyCopy: false,
        secureNowCollectionMissing: false,
        hasWorkspaceScopeTeaching: false,
      }),
    ).toBe(GOVERNANCE_FINDINGS_SCOPED_VIEW_EMPTY_TITLE);
  });

  it("defers to dedicated empty copy for assigned, collection-missing, inhabited, or scope-teaching states", () => {
    expect(
      resolveGovernanceFindingsQueueSuccessfulEmptyTitle({
        isAssignedToMe: true,
        hasInhabitedEmptyCopy: false,
        secureNowCollectionMissing: false,
        hasWorkspaceScopeTeaching: false,
      }),
    ).toBeNull();
  });
});