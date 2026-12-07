import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { CtoDemoHowItWorksTrigger } from "@/components/cto-demo/CtoDemoHowItWorksTrigger";

const getSearchParam = vi.fn<(name: string) => string | null>();

vi.mock("next/navigation", async (importOriginal) => {
  const actual = await importOriginal<typeof import("next/navigation")>();

  return {
    ...actual,
    usePathname: () => "/",
    useRouter: () => ({ replace: vi.fn() }),
    useSearchParams: () =>
      ({
        get: (name: string) => getSearchParam(name),
        toString: () => "",
      }) as unknown as ReturnType<typeof actual.useSearchParams>,
  };
});

describe("CtoDemoHowItWorksTrigger", () => {
  it("reconciles dialog open state when dataHandlingOpen search param changes", () => {
    getSearchParam.mockImplementation((name) => (name === "dataHandlingOpen" ? null : null));

    const view = render(<CtoDemoHowItWorksTrigger />);

    expect(screen.queryByTestId("cto-demo-how-it-works-dialog")).not.toBeInTheDocument();

    getSearchParam.mockImplementation((name) => (name === "dataHandlingOpen" ? "1" : null));
    view.rerender(<CtoDemoHowItWorksTrigger />);

    expect(screen.getByTestId("cto-demo-how-it-works-dialog")).toBeInTheDocument();
  });
});