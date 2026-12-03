import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { PricingQuoteAgingPageView } from "./PricingQuoteAgingPageView";
import type { PricingQuoteAgingPageViewModel } from "./use-pricing-quote-aging-page";

import { showError } from "@/lib/toast";
import { acknowledgePricingQuoteRequest } from "@/lib/trial-funnel-ops";

vi.mock("@/lib/toast", () => ({ showError: vi.fn() }));
vi.mock("@/lib/trial-funnel-ops", () => ({
  acknowledgePricingQuoteRequest: vi.fn(),
  closePricingQuoteRequest: vi.fn(),
}));

afterEach(() => {
  vi.unstubAllGlobals();
  vi.clearAllMocks();
});

vi.mock("next/navigation", () => ({
  usePathname: () => "/internal/pricing-quote-aging",
  useRouter: () => ({
    back: vi.fn(),
    forward: vi.fn(),
    prefetch: vi.fn(),
    push: vi.fn(),
    refresh: vi.fn(),
    replace: vi.fn(),
  }),
  useSearchParams: () => new URLSearchParams(),
}));

function adminModel(overrides: Partial<PricingQuoteAgingPageViewModel> = {}): PricingQuoteAgingPageViewModel {
  return {
    surface: "admin",
    loading: false,
    data: {
      rows: [],
      warnCount: 0,
      breachCount: 0,
    },
    error: null,
    lastRefreshedAt: new Date("2026-07-07T12:00:00Z"),
    refresh: async () => undefined,
    ...overrides,
  };
}

function renderQuoteRow(refresh = vi.fn(async () => undefined)) {
  render(<PricingQuoteAgingPageView model={adminModel({
    refresh,
    data: {
      rows: [{
        id: "quote-1",
        createdUtc: "2026-07-01T10:00:00Z",
        ageHours: 1,
        breachStatus: "ok",
        workEmail: "buyer@example.test",
        companyName: "Example",
        tierInterest: "Enterprise",
        status: "Open",
        firstResponseUtc: null,
        assignedOwner: null,
      }],
      warnCount: 0,
      breachCount: 0,
    },
  })} />);
  return refresh;
}

describe("PricingQuoteAgingPageView", () => {
  it("shows internal sales operations chrome and empty-state headline", () => {
    render(<PricingQuoteAgingPageView model={adminModel()} />);

    expect(screen.getByTestId("pricing-quote-follow-up-title")).toHaveTextContent("Pricing quote follow-up");
    expect(screen.queryByTestId("pricing-quote-aging-claim-discipline")).not.toBeInTheDocument();
    expect(screen.getByText("Internal sales operations")).toBeInTheDocument();
    expect(screen.getByTestId("pricing-quote-follow-up-headline")).toHaveTextContent(
      "No open pricing quote requests",
    );
    expect(screen.getByTestId("pricing-quote-follow-up-empty")).toBeInTheDocument();
    expect(screen.getByRole("columnheader", { name: "Buyer / company" })).toBeInTheDocument();
    expect(screen.queryByTestId("pricing-quote-follow-up-support-details")).not.toBeInTheDocument();
  });

  it("shows breach headline and SLA badges for loaded rows", () => {
    render(
      <PricingQuoteAgingPageView
        model={adminModel({
          data: {
            rows: [
              {
                id: "row-1",
                createdUtc: "2026-07-01T10:00:00Z",
                ageHours: 26,
                breachStatus: "breach at 24h",
                workEmail: "buyer@acme.example",
                companyName: "Acme",
                tierInterest: "Enterprise",
                status: "Open",
                firstResponseUtc: null,
                assignedOwner: null,
              },
            ],
            warnCount: 0,
            breachCount: 1,
          },
        })}
      />,
    );

    expect(screen.getByTestId("pricing-quote-follow-up-headline")).toHaveTextContent("1 request past follow-up SLA");
    expect(screen.getByTestId("pricing-quote-aging-row")).toHaveTextContent("Past SLA");
    expect(screen.getByRole("button", { name: "Mark contacted" })).toBeInTheDocument();
  });
  it("does not claim the email was copied when the clipboard interface is unavailable", async () => {
    vi.stubGlobal("navigator", Object.assign(Object.create(navigator), { clipboard: undefined }));
    renderQuoteRow();

    fireEvent.click(screen.getByRole("button", { name: "Copy email" }));

    await waitFor(() => expect(showError).toHaveBeenCalledWith(
      "Could not copy email",
      "Select and copy the address from the queue.",
    ));
    expect(screen.queryByRole("button", { name: "Copied" })).not.toBeInTheDocument();
  });

  it("reports a failed mark-contacted action and leaves the row available to retry", async () => {
    vi.mocked(acknowledgePricingQuoteRequest).mockRejectedValueOnce(new TypeError("Network unavailable"));
    const refresh = renderQuoteRow();
    const button = screen.getByRole("button", { name: "Mark contacted" });

    fireEvent.click(button);

    await waitFor(() => expect(showError).toHaveBeenCalledWith("Could not update the quote request. Try again."));
    expect(button).toBeEnabled();
    expect(refresh).not.toHaveBeenCalled();
  });

});
