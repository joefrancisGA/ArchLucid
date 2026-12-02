import { render, screen } from "@testing-library/react";
import { axe, toHaveNoViolations } from "jest-axe";
import { describe, expect, it, vi } from "vitest";

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: vi.fn(), replace: vi.fn(), back: vi.fn() }),
  usePathname: () => "/alerts",
  useSearchParams: () => ({
    get: () => null,
    toString: () => "",
  }),
  redirect: vi.fn(),
}));

// Resolve the outer Server Component explicitly and supply deterministic streamed inbox content.
vi.mock("@/app/(operator)/governance/alerts/_sections/AlertsInboxStreamingBody", () => ({
  AlertsInboxStreamingBody: () => <div data-testid="stub-inbox">Inbox</div>,
}));

import AlertsPage from "@/app/(operator)/governance/alerts/page";

expect.extend(toHaveNoViolations);

describe("operator alerts pages — axe (Vitest)", () => {
  it(
    "AlertsPage has no serious axe violations",
    async () => {
      const page = await AlertsPage({ searchParams: Promise.resolve({}) });
      const { container } = render(page);

      expect(screen.getByRole("heading", { name: "Alerts" })).toBeInTheDocument();
      expect(screen.getByTestId("stub-inbox")).toBeInTheDocument();
      expect(await axe(container)).toHaveNoViolations();
    },
    20_000,
  );
});
