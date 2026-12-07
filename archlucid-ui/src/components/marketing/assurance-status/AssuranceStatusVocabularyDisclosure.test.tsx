import { fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { AssuranceStatusVocabularyDisclosure } from "./AssuranceStatusVocabularyDisclosure";

const navigation = vi.hoisted(() => ({
  search: new URLSearchParams(),
  router: { replace: vi.fn() },
}));
vi.mock("next/navigation", () => ({
  useRouter: () => navigation.router,
  useSearchParams: () => navigation.search,
  usePathname: () => "/assurance-status",
}));

describe("Assurance vocabulary bookmarks", () => {
  afterEach(() => {
    window.history.replaceState(null, "", "/assurance-status");
  });

  it("restores an open panel without rewriting the bookmark and preserves the fragment on close", () => {
    navigation.search = new URLSearchParams("assuranceStatusVocabularyOpen=1&mode=public");
    navigation.router.replace.mockClear();
    window.history.replaceState(null, "", "/assurance-status?assuranceStatusVocabularyOpen=1&mode=public#coverage");
    render(<AssuranceStatusVocabularyDisclosure />);
    const panel = screen.getByTestId("assurance-status-vocabulary-disclosure");

    expect(panel).toHaveAttribute("open");
    fireEvent(panel, new Event("toggle"));
    expect(navigation.router.replace).not.toHaveBeenCalled();

    fireEvent.click(screen.getByText("Related trust surfaces", { selector: "summary" }));
    expect(panel).not.toHaveAttribute("open");
    expect(navigation.router.replace).toHaveBeenCalledExactlyOnceWith(
      "/assurance-status?mode=public#coverage", { scroll: false },
    );
  });
});
