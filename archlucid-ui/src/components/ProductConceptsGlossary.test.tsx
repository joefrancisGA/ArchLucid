import { fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { ProductConceptsGlossary } from "./ProductConceptsGlossary";

const navigation = vi.hoisted(() => ({
  search: "",
  replace: vi.fn(),
}));

vi.mock("next/navigation", () => ({
  usePathname: () => "/help",
  useRouter: () => ({ replace: navigation.replace }),
  useSearchParams: () => new URLSearchParams(navigation.search),
}));

const param = "productConceptsGlossarySectionOpen";

describe("ProductConceptsGlossary URL round trip", () => {
  beforeEach(() => {
    navigation.search = "";
    navigation.replace.mockReset();
  });

  it("keeps the default-open section collapsed after the URL replacement and remount", () => {
    navigation.search = `q=review&${param}=1`;
    const view = render(<ProductConceptsGlossary defaultOpen />);
    const section = screen.getByTestId<HTMLDetailsElement>("product-concepts-glossary-terms");
    expect(section.open).toBe(true);

    section.open = false;
    fireEvent(section, new Event("toggle"));
    expect(navigation.replace).toHaveBeenCalledWith(expect.stringMatching(/^\/help\?/), { scroll: false });
    const href = navigation.replace.mock.lastCall![0] as string;
    const nextUrl = new URL(href, "https://example.test");
    expect(nextUrl.searchParams.get("q")).toBe("review");
    navigation.search = nextUrl.search;
    view.rerender(<ProductConceptsGlossary defaultOpen />);

    expect(section.open).toBe(false);
    expect(nextUrl.searchParams.get(param)).toBe("0");
    view.unmount();
    render(<ProductConceptsGlossary defaultOpen />);
    expect(screen.getByTestId<HTMLDetailsElement>("product-concepts-glossary-terms").open).toBe(false);
  });

  it("returns to the default-closed state when a new URL omits the explicit open value", () => {
    navigation.search = `${param}=true`;
    const { rerender } = render(<ProductConceptsGlossary />);
    const section = screen.getByTestId<HTMLDetailsElement>("product-concepts-glossary-terms");
    expect(section.open).toBe(true);

    navigation.search = "q=review";
    rerender(<ProductConceptsGlossary />);

    expect(section.open).toBe(false);
    expect(navigation.replace).not.toHaveBeenCalled();
  });
});
