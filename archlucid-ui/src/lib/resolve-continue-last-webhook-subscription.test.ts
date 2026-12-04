import { describe, expect, it, vi } from "vitest";

import {
  resolveContinueLastWebhookSubscription,
  WEBHOOK_SUBSCRIPTION_LAST_VIEWED_STORAGE_KEY,
  writeWebhookSubscriptionLastViewedId,
} from "@/lib/resolve-continue-last-webhook-subscription";
import type { AlertRoutingSubscription } from "@/types/alert-routing";

function subscription(overrides: Partial<AlertRoutingSubscription> = {}): AlertRoutingSubscription {
  return {
    routingSubscriptionId: "sub-1",
    tenantId: "t1",
    workspaceId: "w1",
    projectId: "p1",
    name: "Ops webhook",
    channelType: "OnCallWebhook",
    destination: "https://listener.example/hook",
    minimumSeverity: "High",
    isEnabled: true,
    createdUtc: "2026-08-01T00:00:00.000Z",
    lastDeliveredUtc: null,
    metadataJson: "{}",
    ...overrides,
  };
}

describe("resolveContinueLastWebhookSubscription", () => {
  it("returns null when input is not an array", () => {
    expect(resolveContinueLastWebhookSubscription(null)).toBeNull();
    expect(resolveContinueLastWebhookSubscription({})).toBeNull();
    expect(resolveContinueLastWebhookSubscription("nope")).toBeNull();
    expect(resolveContinueLastWebhookSubscription([])).toBeNull();
  });

  it("falls back to the newest enabled subscription when no stored id exists", () => {
    window.localStorage.removeItem("archlucid_webhook_subscription_continue_last_v1");

    const match = resolveContinueLastWebhookSubscription([
      subscription({
        routingSubscriptionId: "disabled-new",
        name: "Disabled new",
        isEnabled: false,
        createdUtc: "2026-08-20T00:00:00.000Z",
      }),
      subscription({
        routingSubscriptionId: "enabled-old",
        name: "Enabled old",
        isEnabled: true,
        createdUtc: "2026-01-01T00:00:00.000Z",
      }),
      subscription({
        routingSubscriptionId: "enabled-new",
        name: "Enabled new",
        isEnabled: true,
        createdUtc: "2026-08-01T00:00:00.000Z",
      }),
    ]);

    expect(match?.subscriptionId).toBe("enabled-new");
    expect(match?.name).toBe("Enabled new");
  });

  it("orders offset-less SQL UTC times correctly across the browser's daylight-saving gap", () => {
    window.localStorage.removeItem(WEBHOOK_SUBSCRIPTION_LAST_VIEWED_STORAGE_KEY);
    vi.stubEnv("TZ", "America/New_York");

    try {
      const match = resolveContinueLastWebhookSubscription([
        subscription({ routingSubscriptionId: "earlier", createdUtc: "2026-03-08T02:45:00" }),
        subscription({ routingSubscriptionId: "latest", createdUtc: "2026-03-08T03:15:00" }),
      ]);

      expect(match?.subscriptionId).toBe("latest");
    } finally {
      vi.unstubAllEnvs();
    }
  });

  it("returns null when stored id does not match any loaded subscription", () => {
    writeWebhookSubscriptionLastViewedId("workspace-a-subscription");

    const match = resolveContinueLastWebhookSubscription([
      subscription({
        routingSubscriptionId: "workspace-b-subscription",
        name: "Workspace B hook",
      }),
    ]);

    expect(match).toBeNull();
    window.localStorage.removeItem(WEBHOOK_SUBSCRIPTION_LAST_VIEWED_STORAGE_KEY);
  });

  it("resumes a listed saved webhook instead of the newest enabled webhook", () => {
    const key = WEBHOOK_SUBSCRIPTION_LAST_VIEWED_STORAGE_KEY;
    const prior = window.localStorage.getItem(key);
    window.localStorage.setItem(key, "remembered");

    try {
      const remembered = subscription({ routingSubscriptionId: "remembered", createdUtc: "2026-08-01T00:00:00Z" });
      const newer = subscription({ routingSubscriptionId: "newer", createdUtc: "2026-08-20T00:00:00Z" });

      expect(resolveContinueLastWebhookSubscription([newer, remembered])?.subscriptionId).toBe("remembered");
      expect(resolveContinueLastWebhookSubscription([newer])).toBeNull();
    } finally {
      if (prior === null) {
        window.localStorage.removeItem(key);
      } else {
        window.localStorage.setItem(key, prior);
      }
    }
  });
});
