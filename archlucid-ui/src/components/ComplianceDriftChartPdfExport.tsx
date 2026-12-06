"use client";

import * as React from "react";

import { Button } from "@/components/ui/button";
import { SponsorExportSendHonestyStrip } from "@/components/exports/SponsorExportSendHonestyStrip";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";
import type { ComplianceDriftTrendPoint } from "@/types/governance-dashboard";

import { ComplianceDriftChart } from "./ComplianceDriftChart";

async function saveLandscapePdf(canvas: HTMLCanvasElement, fileStem: string): Promise<void> {
  if (canvas.width === 0 || canvas.height === 0) {
    throw new Error("The chart capture is empty.");
  }

  const { jsPDF } = await import("jspdf");
  const marginMm = 10;
  const pdf = new jsPDF({ orientation: "landscape", unit: "mm", format: "a4" });
  const pdfPageWidthMm = pdf.internal.pageSize.getWidth();
  const pdfPageHeightMm = pdf.internal.pageSize.getHeight();
  const drawableWidthMm = pdfPageWidthMm - marginMm * 2;
  const drawableHeightMm = pdfPageHeightMm - marginMm * 2;
  const scale = Math.min(drawableWidthMm / canvas.width, drawableHeightMm / canvas.height);
  const widthMm = canvas.width * scale;
  const heightMm = canvas.height * scale;
  const imgDataUri = canvas.toDataURL("image/png", 1);

  pdf.addImage(
    imgDataUri,
    "PNG",
    marginMm,
    marginMm,
    widthMm,
    heightMm,
  );
  pdf.save(`${fileStem}.pdf`);
}

type Props = {
  readonly points: readonly ComplianceDriftTrendPoint[];
};

/**
 * Captures only the bounded drift-chart region (`html2canvas` + jsPDF landscape) — navigation chrome is excluded.
 */
export function ComplianceDriftChartPdfExport(props: Props) {
  const captureRef = React.useRef<HTMLDivElement>(null);
  const [busy, setBusy] = React.useState(false);
  const [exportFailed, setExportFailed] = React.useState(false);

  const onExport = React.useCallback(async () => {
    const region = captureRef.current;

    if (region === null || props.points.length === 0) {
      return;
    }

    setBusy(true);
    setExportFailed(false);

    try {
      const { default: html2canvas } = await import("html2canvas");
      const canvas = await html2canvas(region, {
        scale: Math.min(window.devicePixelRatio > 1 ? 2 : 1.75, 2.5),
        backgroundColor: "#ffffff",
        useCORS: true,
        logging: false,
      });
      await saveLandscapePdf(canvas, "compliance-drift-chart");
    } catch (err) {
      // Keep the UI message generic, but don't discard the underlying error.
      console.error("Failed to export compliance drift chart PDF", err);
      setExportFailed(true);
    } finally {
      setBusy(false);
    }
  }, [props.points.length]);

  return (
    <div data-testid="compliance-drift-pdf-export" className="space-y-2">
      <div className="flex flex-wrap justify-end gap-2">
        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={busy || props.points.length === 0}
          onClick={() => {
            void onExport();
          }}
        >
          {busy ? "Preparing PDF…" : "Export drift chart as PDF"}
        </Button>
      </div>
      {exportFailed ? (
        <p role="alert" className={cn("m-0 text-al-danger", OPERATOR_TYPOGRAPHY.helper)}>
          Could not export the drift chart. Try again.
        </p>
      ) : null}
      <SponsorExportSendHonestyStrip className="mt-0" testIdPrefix="compliance-drift-pdf-export" />

      <div
        ref={captureRef}
        className="rounded-md border border-neutral-200 bg-white p-3 dark:border-neutral-700 dark:bg-neutral-950"
      >
        <ComplianceDriftChart points={props.points} />
      </div>
    </div>
  );
}
