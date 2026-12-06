import { act, fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { HelpTopicPrintButton } from "@/components/help/HelpTopicPrintButton";
import type { ProductDocumentationEntry } from "@/lib/product-documentation-registry";

function entry(pdfStatus: ProductDocumentationEntry["pdfStatus"]): ProductDocumentationEntry {
  return {
    slug: "procurement",
    title: "Procurement",
    summary: "Buyer procurement pack.",
    audience: "operator",
    sourcePaths: ["docs/go-to-market/PROCUREMENT.md"],
    pdfStatus,
    contentKind: "security-trust",
  };
}

describe("HelpTopicPrintButton (TB-721)", () => {
  it("calls window.print for public docs", () => {
    const printMock = vi.spyOn(window, "print").mockImplementation(() => {});

    render(<HelpTopicPrintButton entry={entry("public")} />);

    fireEvent.click(screen.getByTestId("help-topic-print-pdf"));

    expect(printMock).toHaveBeenCalledTimes(1);
    printMock.mockRestore();
  });

  it("calls window.print for customer-tier docs", () => {
    const printMock = vi.spyOn(window, "print").mockImplementation(() => {});

    render(<HelpTopicPrintButton entry={entry("customer")} />);

    fireEvent.click(screen.getByTestId("help-topic-print-pdf"));

    expect(printMock).toHaveBeenCalledTimes(1);
    printMock.mockRestore();
  });

  it("renders nothing when pdfStatus is null", () => {
    const { container } = render(<HelpTopicPrintButton entry={entry(null)} />);

    expect(container).toBeEmptyDOMElement();
  });

  it("calls window.print when allowWithoutServerPdf is set and pdfStatus is null", () => {
    const printMock = vi.spyOn(window, "print").mockImplementation(() => {});

    render(<HelpTopicPrintButton entry={entry(null)} allowWithoutServerPdf />);

    fireEvent.click(screen.getByTestId("help-topic-print-pdf"));

    expect(printMock).toHaveBeenCalledTimes(1);
    printMock.mockRestore();
  });

  it("prepares and prints only once when clicked repeatedly before preparation completes", async () => {
    const printMock = vi.spyOn(window, "print").mockImplementation(() => {});
    let finish!: () => void;
    const pending = new Promise<void>((resolve) => {
      finish = resolve;
    });
    const prepare = vi.fn(() => pending);
    render(<HelpTopicPrintButton entry={entry("public")} onBeforePrint={prepare} />);
    const button = screen.getByTestId("help-topic-print-pdf");

    fireEvent.click(button);
    fireEvent.click(button);

    expect(prepare).toHaveBeenCalledTimes(1);
    expect(printMock).not.toHaveBeenCalled();
    expect(button).toBeDisabled();

    await act(async () => {
      finish();
      await pending;
    });
    expect(printMock).toHaveBeenCalledTimes(1);
    expect(button).toBeEnabled();
    printMock.mockRestore();
  });

  it("allows a retry after preparation fails without printing the partial page", async () => {
    const printMock = vi.spyOn(window, "print").mockImplementation(() => {});
    const prepare = vi.fn<() => Promise<void>>()
      .mockRejectedValueOnce(new Error("Preparation failed"))
      .mockResolvedValueOnce(undefined);
    render(<HelpTopicPrintButton entry={entry("public")} onBeforePrint={prepare} />);
    const button = screen.getByTestId("help-topic-print-pdf");

    fireEvent.click(button);
    expect(await screen.findByRole("alert")).toHaveTextContent("Could not prepare this page to print.");
    expect(printMock).not.toHaveBeenCalled();
    expect(button).toBeEnabled();

    await act(async () => {
      fireEvent.click(button);
    });
    expect(prepare).toHaveBeenCalledTimes(2);
    expect(printMock).toHaveBeenCalledTimes(1);
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
    printMock.mockRestore();
  });
});
