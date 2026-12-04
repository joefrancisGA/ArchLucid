import { describe, expect, it } from "vitest";

import {
  channelDestinationHelper,
  formatDeliveryResult,
  isDigestSubscriptionFormValid,
  resolveSubscriptionStatusBadge,
  validateDigestSubscriptionDestination,
} from "@/lib/digest-subscription-form";
import type { DigestDeliveryAttempt, DigestSubscription } from "@/types/digest-subscriptions";

function sub(overrides: Partial<DigestSubscription> = {}): DigestSubscription {
  return {
    subscriptionId: "s1",
    tenantId: "t",
    workspaceId: "w",
    projectId: "p",
    name: "Ops digest",
    channelType: "Email",
    destination: "ops@example.com",
    isEnabled: true,
    createdUtc: "2026-07-01T00:00:00Z",
    metadataJson: "{}",
    ...overrides,
  };
}

describe("digest-subscription-form", () => {
  it("validates email and webhook destinations", () => {
    expect(validateDigestSubscriptionDestination("Email", "bad")).toMatch(/valid email/i);
    expect(validateDigestSubscriptionDestination("Email", "ops@example.com")).toBeNull();
    expect(validateDigestSubscriptionDestination("TeamsWebhook", "http://example.com")).toMatch(/HTTPS/i);
    expect(validateDigestSubscriptionDestination("SlackWebhook", "https://hooks.example.com/x")).toBeNull();
  });

  it("requires name and valid destination for form validity", () => {
    expect(
      isDigestSubscriptionFormValid({
        name: "",
        channelType: "Email",
        destination: "ops@example.com",
      }),
    ).toBe(false);
    expect(
      isDigestSubscriptionFormValid({
        name: "Ops",
        channelType: "Email",
        destination: "ops@example.com",
      }),
    ).toBe(true);
  });

  it("returns channel helper copy", () => {
    expect(channelDestinationHelper("Email")).toMatch(/mailbox/i);
    expect(channelDestinationHelper("TeamsWebhook")).toMatch(/HTTPS/i);
  });

  it.each([
    ["Succeeded", "Active", "ready"],
    ["Succeeded ", "Active", "ready"],
    ["Started", "Pending verification", "in-progress"],
    ["Failed", "Failed", "blocked"],
    ["sent-with-error", "Failed", "blocked"],
    ["Unknown", "Pending verification", "in-progress"],
  ] as const)("maps latest %s delivery outcome to subscription status", (status, label, kind) => {
    const attempt: DigestDeliveryAttempt = {
      attemptId: "a2",
      digestId: "d1",
      subscriptionId: "s1",
      attemptedUtc: "2026-07-08T12:05:00Z",
      status,
      channelType: "Email",
      destination: "ops@example.com",
      errorMessage: null,
    };
    const olderFailure: DigestDeliveryAttempt = {
      ...attempt,
      attemptId: "a1",
      attemptedUtc: "2026-07-08T12:00:00Z",
      status: "Failed",
    };

    expect(resolveSubscriptionStatusBadge(sub(), [olderFailure, attempt])).toEqual({ label, kind });
    expect(resolveSubscriptionStatusBadge(sub({ isEnabled: false }), [attempt]).label).toBe("Paused");
  });

  it("maps subscription status badges", () => {
    expect(resolveSubscriptionStatusBadge(sub({ isEnabled: false }), []).label).toBe("Paused");
    expect(resolveSubscriptionStatusBadge(sub(), []).label).toBe("Pending verification");

    const failed: DigestDeliveryAttempt[] = [
      {
        attemptId: "a1",
        digestId: "d1",
        subscriptionId: "s1",
        attemptedUtc: "2026-07-08T12:00:00Z",
        status: "Failed",
        errorMessage: "timeout",
        channelType: "Email",
        destination: "ops@example.com",
      },
    ];
    expect(resolveSubscriptionStatusBadge(sub(), failed).label).toBe("Failed");
    expect(formatDeliveryResult(failed)).toContain("Failed");
  });

  it("shows the newest delivery even when an older failure is first", () => {
    const newerSuccess: DigestDeliveryAttempt = {
      attemptId: "newer",
      subscriptionId: "s1",
      digestId: "d1",
      attemptedUtc: "2026-07-08T12:05:00Z",
      status: "Delivered",
      channelType: "Email",
      destination: "ops@example.com",
    };
    const olderFailure: DigestDeliveryAttempt = {
      ...newerSuccess,
      attemptId: "older",
      attemptedUtc: "2026-07-08T12:00:00Z",
      status: "Failed",
      errorMessage: "Previous attempt timed out",
    };
    const attempts = [olderFailure, newerSuccess];

    expect(resolveSubscriptionStatusBadge(sub(), attempts)).toEqual({ kind: "ready", label: "Active" });
    expect(formatDeliveryResult(attempts)).toBe("Delivered");
    expect(attempts.map((attempt) => attempt.attemptId)).toEqual(["older", "newer"]);
  });
});
