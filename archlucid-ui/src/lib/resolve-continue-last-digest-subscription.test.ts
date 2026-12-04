import { describe, expect, it } from "vitest";

import {
  DIGEST_SUBSCRIPTION_LAST_VIEWED_STORAGE_KEY,
  resolveContinueLastDigestSubscription,
  writeDigestSubscriptionLastViewedId,
} from "@/lib/resolve-continue-last-digest-subscription";
import type { DigestSubscription } from "@/types/digest-subscriptions";

function subscription(overrides: Partial<DigestSubscription> = {}): DigestSubscription {
  return {
    subscriptionId: "sub-1",
    tenantId: "t1",
    workspaceId: "w1",
    projectId: "p1",
    name: "Ops mailbox",
    channelType: "Email",
    destination: "ops@example.com",
    isEnabled: true,
    createdUtc: "2026-08-01T00:00:00.000Z",
    lastDeliveredUtc: null,
    metadataJson: "{}",
    ...overrides,
  };
}

describe("resolveContinueLastDigestSubscription", () => {
  it("returns null when input is not an array", () => {
    expect(resolveContinueLastDigestSubscription(null)).toBeNull();
    expect(resolveContinueLastDigestSubscription({})).toBeNull();
    expect(resolveContinueLastDigestSubscription("nope")).toBeNull();
    expect(resolveContinueLastDigestSubscription([])).toBeNull();
  });

  it("falls back to the most recently delivered subscription when no stored id exists", () => {
    const match = resolveContinueLastDigestSubscription([
      subscription({
        subscriptionId: "older",
        name: "Older",
        lastDeliveredUtc: "2026-08-01T00:00:00.000Z",
      }),
      subscription({
        subscriptionId: "newer",
        name: "Newer",
        lastDeliveredUtc: "2026-08-20T00:00:00.000Z",
      }),
    ]);

    expect(match?.subscriptionId).toBe("newer");
    expect(match?.name).toBe("Newer");
  });

  it("orders deliveries by instant and ignores unreadable delivery timestamps", () => {
    const match = resolveContinueLastDigestSubscription([
      subscription({
        subscriptionId: "invalid",
        name: "Invalid",
        lastDeliveredUtc: "not-a-timestamp",
      }),
      subscription({
        subscriptionId: "older",
        name: "Older",
        lastDeliveredUtc: "2026-08-20T01:00:00+02:00",
      }),
      subscription({
        subscriptionId: "newer",
        name: "Newer",
        lastDeliveredUtc: "2026-08-20T00:30:00Z",
      }),
    ]);

    expect(match?.subscriptionId).toBe("newer");
  });

  it("prefers the remembered digest subscription and reranks when it disappears", () => {
    const preferred = subscription({ subscriptionId: "remembered", name: "Monthly digest", lastDeliveredUtc: "2026-08-01T08:00:00Z" });
    const other = subscription({ subscriptionId: "fallback-winner", name: "Weekly digest", lastDeliveredUtc: "2026-08-25T08:00:00Z" });
    const key = DIGEST_SUBSCRIPTION_LAST_VIEWED_STORAGE_KEY;
    const prior = window.localStorage.getItem(key);

    try {
      writeDigestSubscriptionLastViewedId(" remembered ");

      expect(resolveContinueLastDigestSubscription([other, preferred])?.subscriptionId).toBe("remembered");
      const unremembered = { ...preferred, subscriptionId: "fallback-loser" };
      expect(resolveContinueLastDigestSubscription([unremembered, other])?.subscriptionId).toBe("fallback-winner");
    } finally {
      if (prior === null) {
        window.localStorage.removeItem(key);
      } else {
        window.localStorage.setItem(key, prior);
      }
    }
  });
});
