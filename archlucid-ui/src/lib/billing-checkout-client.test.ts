import { beforeEach, describe, expect, it, vi } from "vitest";

import {
  BILLING_CHECKOUT_NOT_CONFIGURED_MESSAGE,
  BILLING_CHECKOUT_REQUEST_ACCEPTED_MESSAGE,
} from "@/lib/admin-integration-mutation-outcome-copy";
import { stubWindowLocation } from "@/testing/window-location-stub";

vi.mock("@/lib/proxy-fetch-registration-scope", () => ({
  mergeRegistrationScopeForProxy: (init: RequestInit) => init,
}));

import { startBillingCheckout } from "@/lib/billing-checkout-client";

describe("startBillingCheckout", () => {
  beforeEach(() => {
    const locationAssign = vi.fn();
    stubWindowLocation({
      ...window.location,
      assign: locationAssign,
      origin: "https://app.example.com",
    });
  });

  it("redirects when checkoutUrl is returned", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        new Response(JSON.stringify({ checkoutUrl: "https://checkout.stripe.com/c/pay/cs_test_abc" }), { status: 200 }),
      ),
    );

    const result = await startBillingCheckout({
      targetTier: "Team",
      returnUrl: "https://app.example.com/billing-callback?checkout=success",
      cancelUrl: "https://app.example.com/billing-callback?checkout=canceled",
    });

    expect(result).toEqual({ outcome: "redirected" });
    expect(window.location.assign).toHaveBeenCalledWith("https://checkout.stripe.com/c/pay/cs_test_abc");
    const [, request] = vi.mocked(fetch).mock.calls[0];
    expect(JSON.parse(String(request?.body))).toMatchObject({
      returnUrl: "https://app.example.com/billing-callback?checkout=success",
      cancelUrl: "https://app.example.com/billing-callback?checkout=canceled",
    });
  });

  it("defaults success and cancellation to the canonical billing workspace", async () => {
    const fetch = vi.fn().mockResolvedValue(new Response(JSON.stringify({ status: "ok" }), { status: 200 }));
    vi.stubGlobal("fetch", fetch);

    await startBillingCheckout({ targetTier: "Team" });

    const [, request] = fetch.mock.calls[0];
    expect(JSON.parse(request.body)).toMatchObject({
      returnUrl: "https://app.example.com/administration/billing?checkout=success",
      cancelUrl: "https://app.example.com/administration/billing?checkout=canceled",
    });
  });

  it("returns not_configured when API reports billing is not wired", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(new Response(JSON.stringify({ status: "not_configured" }), { status: 200 })),
    );

    const result = await startBillingCheckout({ targetTier: "Pro" });

    expect(result).toEqual({
      outcome: "not_configured",
      message: BILLING_CHECKOUT_NOT_CONFIGURED_MESSAGE,
    });
  });

  it("returns accepted when checkout succeeds without redirect URL", async () => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(new Response(JSON.stringify({ status: "ok" }), { status: 200 })));

    const result = await startBillingCheckout({ targetTier: "Pro" });

    expect(result).toEqual({
      outcome: "accepted",
      message: BILLING_CHECKOUT_REQUEST_ACCEPTED_MESSAGE,
    });
  });

  it("returns failed with message when API rejects checkout", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(new Response(JSON.stringify({ title: "Billing unavailable" }), { status: 403 })),
    );

    const result = await startBillingCheckout({ targetTier: "Pro" });

    expect(result).toEqual({ outcome: "failed", message: "Billing unavailable" });
  });
});
