import { describe, expect, it } from "vitest";

import {
  REMEDIATION_FACTORY_PRIORITY_QUEUE_EMPTY,
  resolveRemediationFactoryPriorityQueueEmptyState,
} from "@/app/(operator)/governance/remediation-factory/remediation-factory-empty-states";
import { REVIEWS_NEW_PATH } from "@/lib/architecture/architecture-routes";
import { CLOUD_CONNECTIONS_PATH } from "@/lib/integrations-nav-paths";
import { isPathAllowedForProductLine } from "@/lib/product-line/product-line-path-access";
import { remediationFactoryPriorityQueueEmptyForProductLine } from "@/lib/remediation-factory/remediation-factory-priority-queue-empty-href";

function hrefs(state: { readonly actions?: ReadonlyArray<{ readonly label: string; readonly href: string }> }): string[] {
  return (state.actions ?? []).map((action) => action.href);
}

describe("remediationFactoryPriorityQueueEmptyForProductLine", () => {
  it("keeps the architecture review link on the architecture line", () => {
    const state = remediationFactoryPriorityQueueEmptyForProductLine("architecture", REMEDIATION_FACTORY_PRIORITY_QUEUE_EMPTY);

    expect(hrefs(state)).toContain(REVIEWS_NEW_PATH);
    expect(isPathAllowedForProductLine(REVIEWS_NEW_PATH, "architecture")).toBe(true);
  });

  it("sends a security priority queue with only a review link to collection", () => {
    const state = remediationFactoryPriorityQueueEmptyForProductLine("security", REMEDIATION_FACTORY_PRIORITY_QUEUE_EMPTY);

    expect(hrefs(state)).toEqual([CLOUD_CONNECTIONS_PATH]);
    expect(state.actions?.[0]?.label).toBe("Open collection");
    expect(isPathAllowedForProductLine(CLOUD_CONNECTIONS_PATH, "security")).toBe(true);
    expect(isPathAllowedForProductLine(REVIEWS_NEW_PATH, "security")).toBe(false);
  });

  it("drops the review link when security collection is already offered", () => {
    const state = remediationFactoryPriorityQueueEmptyForProductLine(
      "security",
      resolveRemediationFactoryPriorityQueueEmptyState(false),
    );

    expect(hrefs(state)).toEqual([CLOUD_CONNECTIONS_PATH]);
  });

  it("replaces the review link when security collection is complete", () => {
    const state = remediationFactoryPriorityQueueEmptyForProductLine(
      "security",
      resolveRemediationFactoryPriorityQueueEmptyState(true),
    );

    expect(hrefs(state)[0]).toBe(CLOUD_CONNECTIONS_PATH);
    expect(state.actions?.[0]?.label).toBe("Open collection");
    expect(hrefs(state)).not.toContain(REVIEWS_NEW_PATH);
expect(hrefs(state)[1]).toBe("/administration/securenow-investigation-effort");
  });
});
