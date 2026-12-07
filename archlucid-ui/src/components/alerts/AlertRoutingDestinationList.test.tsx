import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { AlertRoutingDestinationList } from "./AlertRoutingDestinationList";
import type { AlertRoutingSubscription } from "@/types/alert-routing";

const subscription: AlertRoutingSubscription = {
  routingSubscriptionId: "sub-1",
  name: "Primary webhook",
  channelType: "Webhook",
  destination: "https://example.test/hook",
  minimumSeverity: "High",
  isEnabled: true,
  metadataJson: "{}",
  lastDeliveredUtc: null,
};

function renderList(
  overrides: Partial<Parameters<typeof AlertRoutingDestinationList>[0]> = {},
): ReturnType<typeof render> {
  return render(
    <AlertRoutingDestinationList
      items={[subscription]}
      attemptsBySub={{}}
      attemptsLoadingSubId={null}
      attemptsErrorBySub={{}}
      attemptsLoadedSubIds={{}}
      canMutateRouting
      testingId={null}
      onAddDestination={() => undefined}
      onToggle={vi.fn()}
      onLoadAttempts={vi.fn()}
      onTest={vi.fn()}
      {...overrides}
    />,
  );
}

describe("AlertRoutingDestinationList", () => {
  it("shows loading status while delivery history is fetching", () => {
    renderList({ attemptsLoadingSubId: "sub-1" });

    expect(screen.getByTestId("alert-routing-delivery-attempts-loading-sub-1")).toHaveAttribute("aria-busy", "true");
  });

  it("shows empty delivery history after a successful fetch with zero rows", () => {
    renderList({
      attemptsBySub: { "sub-1": [] },
      attemptsLoadedSubIds: { "sub-1": true },
    });

    expect(screen.getByTestId("alert-routing-delivery-attempts-empty-sub-1")).toHaveTextContent(
      /No delivery attempts recorded yet/,
    );
  });

  it("surfaces delivery history fetch failures", () => {
    renderList({
      attemptsErrorBySub: {
        "sub-1": {
          message: "Delivery history could not be loaded.",
          correlationId: "corr-1",
          problem: null,
        },
      },
    });

    expect(screen.getByTestId("alert-routing-delivery-attempts-error-sub-1")).toBeInTheDocument();
    expect(screen.getByText(/Delivery history could not be loaded/)).toBeInTheDocument();
  });
});