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
    navigation.search = new URLSearchParams("helpTroubleshootingIssue=organization-sso-required&mode=guide");
    navigation.router.replace.mockClear();
    render(<TroubleshootingCommonIssuesList />);
    const prior = screen.getByTestId("troubleshooting-issue-organization-sso-required");
    const next = screen.getByTestId("troubleshooting-issue-email-code-sign-in-failed");
    expect(prior).toHaveAttribute("open");
    expect(next).not.toHaveAttribute("open");

    fireEvent.click(next.querySelector("summary")!);
    fireEvent(next, new Event("toggle"));
    fireEvent(prior, new Event("toggle"));

    expect(next).toHaveAttribute("open");
    expect(prior).not.toHaveAttribute("open");
    expect(navigation.router.replace).toHaveBeenCalledExactlyOnceWith(
      "/help/troubleshooting?helpTroubleshootingIssue=email-code-sign-in-failed&mode=guide",
      { scroll: false },
    );
  });
});
