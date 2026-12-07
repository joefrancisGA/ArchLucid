import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { AlertsInboxAlertCard } from "./AlertsInboxAlertCard";
import type { AlertRecord } from "@/types/alerts";

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: vi.fn() }),
  usePathname: () => "/governance/alerts",
  useSearchParams: () => new URLSearchParams(),
}));

vi.mock("@/hooks/use-alert-inbox-career-honesty", () => ({
  useAlertInboxCareerHonesty: () => null,
}));

const alert = {
  alertId: "alert-1",
  title: "Test alert",
  severity: "High",
  status: "Open",
  createdUtc: "2026-01-01T00:00:00.000Z",
  ruleId: "rule-1",
  category: "Cost",
  triggerValue: 1,
  description: "Test",
} as AlertRecord;

describe("AlertsInboxAlertCard", () => {
  it("does not expose the card article as an extra tab stop", () => {
    render(
      <AlertsInboxAlertCard
        alert={alert}
        buyerPolishedShell={false}
        canMutateAlertInbox
        selected={false}
        archiveBusyAlertId={null}
        onToggleSelected={() => undefined}
        onPendingAction={() => undefined}
        onArchiveAlert={() => undefined}
        onOpenRoutingDelivery={() => undefined}
      />,
    );

    const card = screen.getByRole("article");
    expect(card).not.toHaveAttribute("tabindex");
  });
});