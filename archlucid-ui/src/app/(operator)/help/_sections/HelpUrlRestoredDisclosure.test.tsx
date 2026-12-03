import { render, screen, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { HelpInspectStoredEvidenceTechnicalReference } from "./HelpInspectStoredEvidenceTechnicalReference";
import { HelpReviewGuideRelatedGuidesSection } from "./HelpReviewGuideRelatedGuidesSection";
import { HelpSlackIntegrationCredentialHandlingDisclosure } from "./HelpSlackIntegrationCredentialHandlingDisclosure";

const navigation = vi.hoisted(() => ({
  pathname: "/help",
  search: new URLSearchParams(),
  replace: vi.fn((href: string, _options?: { scroll?: boolean }) =>
    window.history.replaceState(null, "", href),
  ),
}));

vi.mock("next/navigation", () => ({
  usePathname: () => navigation.pathname,
  useSearchParams: () => navigation.search,
  useRouter: () => ({ replace: navigation.replace }),
}));

const cases = [
  {
    slug: "inspect-stored-evidence",
    parameter: "helpInspectStoredEvidenceTechnicalReferenceOpen",
    testId: "help-inspect-stored-evidence-technical-reference",
    Disclosure: HelpInspectStoredEvidenceTechnicalReference,
  },
  {
    slug: "review-guide",
    parameter: "helpReviewGuideRelatedGuidesOpen",
    testId: "help-review-guide-related-more",
    Disclosure: HelpReviewGuideRelatedGuidesSection,
  },
  {
    slug: "slack-integration",
    parameter: "helpSlackCredentialHandlingOpen",
    testId: "help-slack-integration-credential-handling-details",
    Disclosure: HelpSlackIntegrationCredentialHandlingDisclosure,
  },
] as const;

const originalUrl = window.location.href;

afterEach(() => {
  window.history.replaceState(null, "", originalUrl);
  navigation.replace.mockClear();
});

describe.each(cases)("$slug disclosure", ({ slug, parameter, testId, Disclosure }) => {
  it("preserves the deep link when the URL restores its open state", async () => {
    navigation.pathname = `/help/${slug}`;
    navigation.search = new URLSearchParams("via=help");
    const view = render(<Disclosure />);
    const details = screen.getByTestId<HTMLDetailsElement>(testId);
    expect(details.open).toBe(false);

    const restoredToggle = vi.fn();
    details.addEventListener("toggle", restoredToggle, { once: true });
    navigation.search = new URLSearchParams(`via=help&${parameter}=1`);
    window.history.replaceState(null, "", `${navigation.pathname}?${navigation.search.toString()}#reference`);
    view.rerender(<Disclosure />);
    await waitFor(() => expect(restoredToggle).toHaveBeenCalledTimes(1));

    expect(details.open).toBe(true);
    expect(navigation.replace).not.toHaveBeenCalled();
    expect(window.location.hash).toBe("#reference");
  });

  it("still writes the query when the open state really changes", async () => {
    navigation.pathname = `/help/${slug}`;
    navigation.search = new URLSearchParams("via=help");
    render(<Disclosure />);
    const details = screen.getByTestId<HTMLDetailsElement>(testId);

    details.open = true;
    await waitFor(() => expect(navigation.replace).toHaveBeenCalledWith(
      `${navigation.pathname}?via=help&${parameter}=1`,
      { scroll: false },
    ));
  });
});
