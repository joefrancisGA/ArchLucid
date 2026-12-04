"use client";
import { cn } from "@/lib/utils";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

import { FileJson, FileSpreadsheet } from "lucide-react";
import { loadBulkFindingExportHolds } from "@/lib/api/bulk-finding-export-holds-api";
import { useCallback, useEffect, useRef, useState } from "react";
import { usePathname } from "next/navigation";

import { commitHrefIfChanged, readWindowLocationSearch } from "@/lib/navigation/replace-if-href-changed";

import { Button } from "@/components/ui/button";
import { SponsorExportSendHonestyStrip } from "@/components/exports/SponsorExportSendHonestyStrip";
import { SimulatorModeAiOperationNotice } from "@/components/usability/SimulatorModeAiOperationNotice";
import {
  downloadQuickDecisionFindingsCsv,
  downloadRunFindingsItsmJsonExport,
  PRE_FINALIZE_FINDINGS_EXPORT_MARKER,
} from "@/lib/runs/run-findings-itsm-export";
import {
  formatItsmExportScopeLabel,
  partitionFindingsForItsmExport,
} from "@/lib/findings/decision-grade-finding-export-filter";
import { runCollateralSealedManifestCopyBlockedReason } from "@/lib/runs/run-collateral-sealed-manifest-guard";
import type { QuickDecisionFinding } from "@/lib/quick-decision-summary-derive";
import {
  findingsItsmPreFinalizeExportDisclosureHrefFromSearch,
  FINDINGS_ITSM_PRE_FINALIZE_EXPORT_OPEN_PARAM,
  parseFindingsItsmPreFinalizeExportOpenFromSearch,
} from "@/lib/findings/findings-itsm-pre-finalize-export-disclosure-url";

export type FindingsItsmExportToolbarProps = {
  runId: string;
  findings: readonly QuickDecisionFinding[];
  /** Sealed manifest version token for export guard when package is committed. */
  manifestVersionForExportGuard?: string | null;
  /** When filters hide rows, total before the confidence gate (for scope labels). */
  totalFindingCount?: number;
  /** Compact toolbar row for the findings workspace header. */
  compact?: boolean;
  /** When false, demote export behind disclosure with pre-finalize qualifier. */
  packageCommitted?: boolean;
};

function resolveExportScopeLabel(
  shownCount: number,
  totalCount: number | undefined,
  hiddenAdvisoryCount: number,
): string | null {
  if (hiddenAdvisoryCount > 0) {
    return `Exporting ${shownCount} rendered card${shownCount === 1 ? "" : "s"} — ${hiddenAdvisoryCount} advisory note${hiddenAdvisoryCount === 1 ? "" : "s"} collapsed`;
  }

  if (totalCount === undefined || totalCount <= shownCount) {
    return null;
  }

  return `Exporting ${shownCount} shown of ${totalCount} matching findings`;
}

/**
 * Prominent CSV + JSON export seam for Jira/ServiceNow workflows until native connectors ship.
 */
export function FindingsItsmExportToolbar({
  runId,
  findings,
  manifestVersionForExportGuard,
  totalFindingCount,
  compact = false,
  packageCommitted,
}: FindingsItsmExportToolbarProps) {
  const pathname = usePathname() ?? "/";
  const [preFinalizeExportOpen, setPreFinalizeExportOpenState] = useState(() =>
    parseFindingsItsmPreFinalizeExportOpenFromSearch(null),
  );
  const preFinalizeExportOpenRef = useRef(preFinalizeExportOpen);
  preFinalizeExportOpenRef.current = preFinalizeExportOpen;
  const [exporting, setExporting] = useState<"csv" | "json" | null>(null);
  const exportRequest = useRef<AbortController | null>(null);
  const [exportError, setExportError] = useState<string | null>(null);
  const sealedManifestBlockedReason =
    packageCommitted === true
      ? runCollateralSealedManifestCopyBlockedReason({
          runId,
          manifestVersion: manifestVersionForExportGuard,
        })
      : null;
  const hiddenAdvisoryCount = Math.max(0, (totalFindingCount ?? findings.length) - findings.length);
  const { exportableFindings, omittedChecklistCount, omittedUnclassifiedCount, omittedTemporalHoldCount } =
    partitionFindingsForItsmExport(findings);
  const checklistScopeLabel = formatItsmExportScopeLabel(
    exportableFindings.length,
    omittedChecklistCount,
    omittedUnclassifiedCount,
    omittedTemporalHoldCount,
  );
  const advisoryScopeLabel = resolveExportScopeLabel(findings.length, totalFindingCount, hiddenAdvisoryCount);
  const scopeLabel = checklistScopeLabel ?? advisoryScopeLabel;
  const exportOptions = packageCommitted === false ? { packageCommitted: false as const } : undefined;
  const exportDisabled = exportableFindings.length === 0 || sealedManifestBlockedReason !== null;
  const csvLabel =
    exportableFindings.length === 0
      ? "No decision-grade findings to export"
      : hiddenAdvisoryCount > 0
        ? `Export ${exportableFindings.length} rendered CSV`
        : totalFindingCount !== undefined && totalFindingCount > findings.length
          ? `Export ${exportableFindings.length} shown CSV`
          : totalFindingCount === undefined
            ? `Export ${exportableFindings.length} shown CSV. Total finding count was not stored.`
            : `Export ${exportableFindings.length} CSV`;
  const jsonLabel =
    exportableFindings.length === 0
      ? "No decision-grade findings to export"
      : hiddenAdvisoryCount > 0
        ? `Export ${exportableFindings.length} rendered JSON`
        : totalFindingCount !== undefined && totalFindingCount > findings.length
          ? `Export ${exportableFindings.length} shown JSON`
          : totalFindingCount === undefined
            ? `Export ${exportableFindings.length} shown JSON. Total finding count was not stored.`
            : `Export ${exportableFindings.length} JSON`;

  useEffect(() => () => {
    exportRequest.current?.abort();
  }, [runId]);

  const runCheckedExport = useCallback(async (format: "csv" | "json") => {
    if (sealedManifestBlockedReason !== null) {
      setExportError(sealedManifestBlockedReason);
      return;
    }
    if (exportRequest.current !== null) return;
    const request = new AbortController();
    exportRequest.current = request;
    setExporting(format);
    setExportError(null);

    try {
      const checked = await loadBulkFindingExportHolds(runId, findings, request.signal);
      request.signal.throwIfAborted();
      if (format === "csv") {
        downloadQuickDecisionFindingsCsv(runId, checked, exportOptions);
      } else {
        const jsonExportOptions = packageCommitted === true
          ? { packageCommitted, manifestVersion: manifestVersionForExportGuard }
          : exportOptions;
        downloadRunFindingsItsmJsonExport(runId, checked, window.location.origin, jsonExportOptions);
      }
    } catch (error) {
      if (!request.signal.aborted) {
        setExportError(error instanceof Error ? error.message : "Finding export failed.");
      }
    } finally {
      if (exportRequest.current === request) {
        exportRequest.current = null;
        setExporting(null);
      }
    }
  }, [exportOptions, findings, manifestVersionForExportGuard, packageCommitted, runId, sealedManifestBlockedReason]);

  const onExportCsv = () => void runCheckedExport("csv");
  const onExportJson = () => void runCheckedExport("json");

  const syncPreFinalizeExportOpenToUrl = useCallback(
    (open: boolean) => {
      commitHrefIfChanged(
        findingsItsmPreFinalizeExportDisclosureHrefFromSearch(readWindowLocationSearch(), open, pathname),
        { notify: false },
      );
    },
    [pathname],
  );

  const setPreFinalizeExportOpen = useCallback(
    (open: boolean) => {
      if (preFinalizeExportOpenRef.current === open) {
        return;
      }

      preFinalizeExportOpenRef.current = open;
      setPreFinalizeExportOpenState(open);
      syncPreFinalizeExportOpenToUrl(open);
    },
    [syncPreFinalizeExportOpenToUrl],
  );

  useEffect(() => {
    const syncPreFinalizeExportOpenFromUrl = (): void => {
      const next = parseFindingsItsmPreFinalizeExportOpenFromSearch(
        new URLSearchParams(window.location.search).get(FINDINGS_ITSM_PRE_FINALIZE_EXPORT_OPEN_PARAM),
      );

      if (preFinalizeExportOpenRef.current === next) {
        return;
      }

      preFinalizeExportOpenRef.current = next;
      setPreFinalizeExportOpenState(next);
    };

    syncPreFinalizeExportOpenFromUrl();
    window.addEventListener("popstate", syncPreFinalizeExportOpenFromUrl);

    return () => {
      window.removeEventListener("popstate", syncPreFinalizeExportOpenFromUrl);
    };
  }, []);

  if (findings.length === 0) {
    return null;
  }

  const exportButtons = (
    <div className="space-y-2">
      <div
        className="flex flex-wrap items-center justify-end gap-2"
        role="group"
        aria-label="Export findings"
      >
        {scopeLabel !== null ? (
          <span className={cn("text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
            {scopeLabel}
          </span>
        ) : null}
        <Button
          type="button"
          variant="outline"
          size="sm"
          className="h-8 gap-1.5"
          disabled={exporting !== null || exportDisabled}
          data-testid="findings-export-csv-button"
          onClick={onExportCsv}
        >
          <FileSpreadsheet className="size-3.5" aria-hidden />
          {exporting === "csv" ? "Exporting…" : csvLabel}
        </Button>
        <Button
          type="button"
          variant="outline"
          size="sm"
          className="h-8 gap-1.5"
          disabled={exporting !== null || exportDisabled}
          data-testid="findings-export-json-button"
          onClick={onExportJson}
        >
          <FileJson className="size-3.5" aria-hidden />
          {exporting === "json" ? "Exporting…" : jsonLabel}
        </Button>
        {exportError !== null ? (
          <p className={cn("m-0 w-full text-right text-red-700 dark:text-red-300", OPERATOR_TYPOGRAPHY.helper)} role="alert">
            {exportError}
          </p>
        ) : null}
      </div>
      <SponsorExportSendHonestyStrip className="w-full max-w-xl" testIdPrefix="findings-itsm-export" />
    </div>
  );

  if (packageCommitted === false) {
    return (
      <details
        className="rounded-md border border-neutral-200 p-3 dark:border-neutral-800"
        data-testid="findings-itsm-export-toolbar"
        data-workspace-disclosure
        open={preFinalizeExportOpen}
        onToggle={(event) => setPreFinalizeExportOpen(event.currentTarget.open)}
      >
        <summary className={cn("cursor-pointer font-medium text-neutral-700 dark:text-neutral-300", OPERATOR_TYPOGRAPHY.helper)}>
          Export decision-grade findings before finalize
        </summary>
        <p className={cn("m-0 mt-2 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
          {PRE_FINALIZE_FINDINGS_EXPORT_MARKER}
        </p>
        <div className="mt-2 space-y-2">
          <SimulatorModeAiOperationNotice testId="findings-export-simulator-notice" />
          {exportButtons}
        </div>
      </details>
    );
  }

  if (compact) {
    return (
      <div data-testid="findings-itsm-export-toolbar" className="space-y-2">
        <SimulatorModeAiOperationNotice testId="findings-export-simulator-notice" />
        {exportButtons}
      </div>
    );
  }

  return (
    <div
      className="rounded-lg border border-neutral-200 bg-neutral-50/90 p-3 dark:border-neutral-700 dark:bg-neutral-900/40"
      data-testid="findings-itsm-export-toolbar"
    >
      <p className={cn("m-0 font-semibold uppercase tracking-wide text-neutral-700 dark:text-neutral-300", OPERATOR_TYPOGRAPHY.helper)}>
        Export for Jira / ServiceNow
      </p>
      <p className={cn("m-0 mt-1 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
        {scopeLabel ?? `Download only decision-grade findings (${exportableFindings.length}), or use `}
        {scopeLabel === null ? (
          <>
            <strong>Copy for Jira</strong> on each row for one-click paste into a ticket.
          </>
        ) : null}
      </p>
      <div className="mt-2 space-y-2">
        <SimulatorModeAiOperationNotice testId="findings-export-simulator-notice" />
        <div className="flex flex-wrap items-center gap-2">
          <Button
            type="button"
            variant="default"
            size="sm"
            className="h-8 gap-1.5"
            disabled={exporting !== null || exportDisabled}
            data-testid="findings-export-csv-button"
            onClick={onExportCsv}
          >
            <FileSpreadsheet className="size-3.5" aria-hidden />
            {exporting === "csv" ? "Exporting…" : csvLabel}
          </Button>
          <Button
            type="button"
            variant="outline"
            size="sm"
            className="h-8 gap-1.5"
            disabled={exporting !== null || exportDisabled}
            data-testid="findings-export-json-button"
            onClick={onExportJson}
          >
            <FileJson className="size-3.5" aria-hidden />
            {exporting === "json" ? "Exporting…" : jsonLabel}
          </Button>
        </div>
        {exportError !== null ? (
          <p className={cn("m-0 text-red-700 dark:text-red-300", OPERATOR_TYPOGRAPHY.helper)} role="alert">
            {exportError}
          </p>
        ) : null}
        <SponsorExportSendHonestyStrip className="w-full max-w-xl" testIdPrefix="findings-itsm-export" />
      </div>
    </div>
  );
}
