"use client";

import { useRef, useState } from "react";

import { Button } from "@/components/ui/button";
import { printHelpTopicPage } from "@/lib/help/help-topic-print";
import type { ProductDocumentationEntry } from "@/lib/product-documentation-registry";

type HelpTopicPrintButtonProps = {
  readonly entry: ProductDocumentationEntry;
  /** When true, still offer browser print even when the topic has no server PDF (`pdfStatus` null). */
  readonly allowWithoutServerPdf?: boolean;
  /** Optional async prep (e.g. expand collapsed catalog) before `window.print()`. */
  readonly onBeforePrint?: () => void | Promise<void>;
};

export function HelpTopicPrintButton(props: HelpTopicPrintButtonProps): React.ReactElement | null {
  const { entry, allowWithoutServerPdf = false, onBeforePrint } = props;
  const printInFlight = useRef(false);
  const [preparing, setPreparing] = useState(false);
  const [printFailed, setPrintFailed] = useState(false);

  if (entry.pdfStatus === null) {
    if (!allowWithoutServerPdf) {
      return null;
    }
  } else if (entry.pdfStatus !== "public" && entry.pdfStatus !== "customer") {
    return null;
  }

  async function handlePrint(): Promise<void> {
    if (printInFlight.current) {
      return;
    }

    printInFlight.current = true;
    setPreparing(true);
    setPrintFailed(false);

    try {
      if (onBeforePrint !== undefined) {
        await onBeforePrint();
      }

      printHelpTopicPage();
    } catch (err) {
      // Preserve user-friendly retry UI, but don't swallow the underlying error.
      console.error("HelpTopicPrintButton: failed to prepare/print help topic page", { entry, err });
      setPrintFailed(true);
    } finally {
      printInFlight.current = false;
      setPreparing(false);
    }
  }

  return (
    <>
      <Button
        type="button"
        variant="outline"
        size="sm"
        disabled={preparing}
        data-testid="help-topic-print-pdf"
        onClick={() => void handlePrint()}
      >
        {preparing ? "Preparing print…" : "Print / Save as PDF"}
      </Button>
      {printFailed ? <p role="alert">Could not prepare this page to print. Try again.</p> : null}
    </>
  );
}
