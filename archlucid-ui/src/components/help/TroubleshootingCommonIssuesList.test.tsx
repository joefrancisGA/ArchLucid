import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { TroubleshootingCommonIssuesList } from "./TroubleshootingCommonIssuesList";

const navigation = vi.hoisted(() => ({
  search: new URLSearchParams(),
  router: { replace: vi.fn() },
}));

vi.mock("next/navigation", () => ({
  usePathname: () => "/help/troubleshooting",
  useRouter: () => navigation.router,
  useSearchParams: () => navigation.search,
}));

describe("Troubleshooting issue bookmarks", () => {
  it("updates the URL once for the reader's next issue and not for the old card closing", () => {
    vi.useFakeTimers();

    try {
      // Ensure the component's initial URL-sync effects see the expected URL and
      // don't introduce additional router.replace calls unrelated to issue selection.
      window.history.replaceState(
        {},
        "",
        "/help/troubleshooting?helpTroubleshootingIssue=organization-sso-required&mode=guide",
      );

      navigation.search = new URLSearchParams(
        "helpTroubleshootingIssue=organization-sso-required&mode=guide",
      );
      navigation.router.replace.mockClear();

      render(<TroubleshootingCommonIssuesList />);
      const prior = screen.getByTestId("troubleshooting-issue-organization-sso-required");
      const next = screen.getByTestId("troubleshooting-issue-email-code-sign-in-failed");
      expect(prior).toHaveAttribute("open");
      expect(next).not.toHaveAttribute("open");

      // URL updates are driven by clicking the <summary>; firing "toggle" manually is brittle.
      fireEvent.click(next.querySelector("summary")!);

      expect(next).toHaveAttribute("open");
      expect(prior).not.toHaveAttribute("open");
      expect(navigation.router.replace).toHaveBeenCalledExactlyOnceWith(
        "/help/troubleshooting?helpTroubleshootingIssue=email-code-sign-in-failed&mode=guide",
        { scroll: false },
      );
    } finally {
      vi.useRealTimers();
    }
  });
});
