import { fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { QuickScanScopeDisclosure } from "./quick-scan/QuickScanScopeDisclosure";
import { TrustCenterVocabularyDisclosure } from "./trust-center/TrustCenterVocabularyDisclosure";

const navigation = vi.hoisted(() => ({
  pathname: "",
  search: new URLSearchParams(),
  router: { replace: vi.fn() },
}));
vi.mock("next/navigation", () => ({
  useRouter: () => navigation.router,
  useSearchParams: () => navigation.search,
  usePathname: () => navigation.pathname,
}));

describe("Public disclosure bookmarks", () => {
  afterEach(() => {
    window.history.replaceState(null, "", "/");
  });

  it.each([
    ["/trust", "trustCenterVocabularyOpen", "trust-center-vocabulary-disclosure", TrustCenterVocabularyDisclosure],
    ["/quick-scan", "quickScanScopeDisclosureOpen", "quick-scan-scope-disclosure", QuickScanScopeDisclosure],
  ] as const)("does not rewrite a restored bookmark at %s, and preserves its fragment on close", (pathname, name, testId, Disclosure) => {
    navigation.pathname = pathname;
    navigation.search = new URLSearchParams(`${name}=1&mode=public`);
    navigation.router.replace.mockClear();
    window.history.replaceState(null, "", `${pathname}?${navigation.search}#coverage`);
    render(<Disclosure />);
    const panel = screen.getByTestId(testId);

    expect(panel).toHaveAttribute("open");
    fireEvent(panel, new Event("toggle"));
    expect(navigation.router.replace).not.toHaveBeenCalled();

    fireEvent.click(panel.querySelector("summary")!);
    expect(panel).not.toHaveAttribute("open");
    expect(navigation.router.replace).toHaveBeenCalledExactlyOnceWith(
      `${pathname}?mode=public#coverage`, { scroll: false },
    );
  });
});
