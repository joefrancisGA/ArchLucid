"use client";

import { cn } from "@/lib/utils";
import { Lock, LockOpen } from "lucide-react";
import { usePathname, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { buildReviewWorkspaceRouteHref } from "@/lib/architecture/review-workspace-route";
import { commitHrefIfChanged } from "@/lib/navigation/replace-if-href-changed";

import { OperatorApiProblem } from "@/components/operator/OperatorApiProblem";
import { OperatorEmptyState, OperatorLoadingNotice, OperatorWarningCallout } from "@/components/operator/OperatorShellMessage";
import { Button } from "@/components/ui/button";
import {
  EnterpriseTable,
  EnterpriseTableBody,
  EnterpriseTableCell,
  EnterpriseTableHead,
  EnterpriseTableHeaderCell,
  EnterpriseTableHeadRow,
  EnterpriseTableRow,
} from "@/components/ui/enterprise-table";
import { StatusTag } from "@/components/ui/status-tag";
import { getTechnologyLedger, patchTechnologyLedgerEntry } from "@/lib/api/technology-ledger";
import { toApiLoadFailure, type ApiLoadFailureState } from "@/lib/api-load-failure";
import { technologyLedgerMutationBlockedReason } from "@/lib/runs/technology-ledger-mutation-blocked-reason";
import { OPERATOR_CARD, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { technologyLedgerBlockedReason } from "@/lib/runs/technology-ledger-blocked-reason";

import { shouldDisableLiveRunScopedOperatorQuery } from "@/lib/operator-static-demo/run-scoped-live-operator-query";
import { tryStaticDemoTechnologyLedger } from "@/lib/operator/operator-static-demo-technology-ledger";
import {
  technologyLedgerProviderDisplayLabel,
  technologyLedgerRoleLabel,
  technologyLedgerSourceLabel,
  technologyLedgerStatusDisplayTag,
} from "@/lib/technology-ledger-labels";
import { TechnologyBaselineRationaleDialog } from "@/components/reviews/technology-baseline/TechnologyBaselineRationaleDialog";
import { detectTechnologyLedgerDrift } from "@/lib/vocabulary/detect-technology-ledger-drift";
import {
  TECHNOLOGY_BASELINE_ENTRY_PARAM,
  parseTechnologyBaselineEntryIdFromSearch,
  technologyBaselineRationaleHrefFromSearch,
} from "@/lib/reviews/technology-baseline-rationale-url";
import {
  TECHNOLOGY_BASELINE_EVIDENCE_REF_ENTRY_ID_PARAM,
  parseTechnologyBaselineEvidenceRefEntryIdFromSearch,
  technologyBaselineEvidenceRefDisclosureHrefFromSearch,
} from "@/lib/reviews/technology-baseline-evidence-ref-disclosure-url";
import type { TechnologyLedgerEntry } from "@/types/technology-ledger";

export type TechnologyBaselinePanelProps = {
  readonly runId: string;
  readonly manifestFinalized: boolean;
  readonly buyerPolished: boolean;
  readonly usedStaticDemoRun: boolean;
  readonly warningCountDisplay: number;
};

export function TechnologyBaselinePanel(props: TechnologyBaselinePanelProps): React.JSX.Element {
  return <TechnologyBaselinePanelForRun key={props.runId} {...props} />;
}

function TechnologyBaselinePanelForRun({
  runId,
  manifestFinalized,
  buyerPolished,
  usedStaticDemoRun,
  warningCountDisplay,
}: TechnologyBaselinePanelProps): React.JSX.Element {
  const pathname = usePathname() ?? buildReviewWorkspaceRouteHref({ runId });
  const searchParams = useSearchParams();
  const urlTechEntryFromSearch = parseTechnologyBaselineEntryIdFromSearch(
    searchParams.get(TECHNOLOGY_BASELINE_ENTRY_PARAM),
  );
  const urlEvidenceRefFromSearch = parseTechnologyBaselineEvidenceRefEntryIdFromSearch(
    searchParams.get(TECHNOLOGY_BASELINE_EVIDENCE_REF_ENTRY_ID_PARAM),
  );
  const [urlTechEntryId, setUrlTechEntryId] = useState(urlTechEntryFromSearch);
  const [openEvidenceRefEntryId, setOpenEvidenceRefEntryIdState] = useState(urlEvidenceRefFromSearch);
  const openEvidenceRefEntryIdRef = useRef(openEvidenceRefEntryId);
  openEvidenceRefEntryIdRef.current = openEvidenceRefEntryId;

  const syncOpenEvidenceRefEntryIdToUrl = useCallback(
    (entryId: string | null) => {
      commitHrefIfChanged(
        technologyBaselineEvidenceRefDisclosureHrefFromSearch(searchParams.toString(), entryId, pathname),
        { notify: false },
      );
    },
    [pathname, searchParams],
  );

  const setOpenEvidenceRefEntryId = useCallback(
    (entryId: string | null) => {
      const normalized = entryId ?? "";

      if (openEvidenceRefEntryIdRef.current === normalized) {
        return;
      }

      openEvidenceRefEntryIdRef.current = normalized;
      setOpenEvidenceRefEntryIdState(normalized);
      syncOpenEvidenceRefEntryIdToUrl(entryId);
    },
    [syncOpenEvidenceRefEntryIdToUrl],
  );
  const [entries, setEntries] = useState<TechnologyLedgerEntry[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadFailure, setLoadFailure] = useState<ApiLoadFailureState | null>(null);
  const loadError = technologyLedgerBlockedReason(loadFailure) ?? loadFailure?.message ?? null;
  const [actionEntryId, setActionEntryId] = useState<string | null>(null);
  const [actionError, setActionError] = useState<{
    message: string;
    correlationId: string | null;
  } | null>(null);
  const [rationaleDialogEntry, setRationaleDialogEntryState] = useState<TechnologyLedgerEntry | null>(null);
  const loadRequestRef = useRef(0);
  const activeRef = useRef(true);

  const syncTechEntryToUrl = useCallback(
    (entryId: string | null) => {
      commitHrefIfChanged(
        technologyBaselineRationaleHrefFromSearch(searchParams.toString(), entryId, pathname),
        { notify: false },
      );
    },
    [pathname, searchParams],
  );

  const setRationaleDialogEntry = useCallback(
    (entry: TechnologyLedgerEntry | null) => {
      setRationaleDialogEntryState(entry);
      syncTechEntryToUrl(entry?.entryId ?? null);
    },
    [syncTechEntryToUrl],
  );

  useEffect(() => {
    const syncTechnologyBaselinePanelsFromUrl = (): void => {
      const nextTechEntryId = parseTechnologyBaselineEntryIdFromSearch(
        new URLSearchParams(window.location.search).get("techEntryId"),
      );
      const nextEvidenceRefEntryId = parseTechnologyBaselineEvidenceRefEntryIdFromSearch(
        new URLSearchParams(window.location.search).get("technologyBaselineEvidenceRefEntryId"),
      );

      setUrlTechEntryId((current) => (current === nextTechEntryId ? current : nextTechEntryId));

      if (openEvidenceRefEntryIdRef.current !== nextEvidenceRefEntryId) {
        openEvidenceRefEntryIdRef.current = nextEvidenceRefEntryId;
        setOpenEvidenceRefEntryIdState(nextEvidenceRefEntryId);
      }
    };

    syncTechnologyBaselinePanelsFromUrl();
    window.addEventListener("popstate", syncTechnologyBaselinePanelsFromUrl);

    return () => {
      window.removeEventListener("popstate", syncTechnologyBaselinePanelsFromUrl);
    };
  }, []);

  useEffect(() => {
    setUrlTechEntryId((current) => (current === urlTechEntryFromSearch ? current : urlTechEntryFromSearch));
  }, [urlTechEntryFromSearch]);

  useEffect(() => {
    if (openEvidenceRefEntryIdRef.current === urlEvidenceRefFromSearch) {
      return;
    }

    openEvidenceRefEntryIdRef.current = urlEvidenceRefFromSearch;
    setOpenEvidenceRefEntryIdState(urlEvidenceRefFromSearch);
  }, [urlEvidenceRefFromSearch]);

  useEffect(() => {
    if (entries.length === 0) {
      return;
    }

    if (urlTechEntryId.length === 0) {
      setRationaleDialogEntryState((current) => (current === null ? current : null));

      return;
    }

    const matched = entries.find((entry) => entry.entryId === urlTechEntryId) ?? null;

    if (matched !== null) {
      setRationaleDialogEntryState(matched);
    } else {
      setRationaleDialogEntryState((current) => (current === null ? current : null));
    }
  }, [entries, urlTechEntryId]);

  const sectionTitle = buyerPolished ? "Technology choices" : "Technology baseline";

  const loadLedger = useCallback(async () => {
    const request = ++loadRequestRef.current;
    setLoading(true);
    setLoadFailure(null);

    if (shouldDisableLiveRunScopedOperatorQuery(runId)) {
      const seeded = tryStaticDemoTechnologyLedger(runId);
      setEntries(seeded?.entries ?? []);
      setLoading(false);

      return;
    }

    if (usedStaticDemoRun) {
      const seeded = tryStaticDemoTechnologyLedger(runId);

      if (seeded !== null) {
        setEntries(seeded.entries);
        setLoading(false);
        return;
      }
    }

    try {
      const response = await getTechnologyLedger(runId);
      if (request !== loadRequestRef.current) return;
      let nextEntries = response.entries;

      if (nextEntries.length === 0 && usedStaticDemoRun) {
        const seeded = tryStaticDemoTechnologyLedger(runId);

        if (seeded !== null) {
          nextEntries = seeded.entries;
        }
      }

      setEntries(nextEntries);
    } catch (error: unknown) {
      if (request === loadRequestRef.current) {
        setLoadFailure(toApiLoadFailure(error));
        setEntries([]);
      }
    } finally {
      if (request === loadRequestRef.current) setLoading(false);
    }
  }, [runId, usedStaticDemoRun]);

  useEffect(() => {
    activeRef.current = true;
    return () => {
      activeRef.current = false;
      loadRequestRef.current += 1;
    };
  }, []);

  useEffect(() => {
    void loadLedger();
  }, [loadLedger]);

  const driftWarnings = useMemo(() => detectTechnologyLedgerDrift(entries), [entries]);
  const hasAssumedRows = entries.some((entry) => entry.status === "Assumed");
  const showPreFinalizeBanner = !manifestFinalized && hasAssumedRows;
  const showConsistencyNote = warningCountDisplay > 0;

  async function runPatch(
    entryId: string,
    body: Parameters<typeof patchTechnologyLedgerEntry>[2],
  ): Promise<void> {
    setActionEntryId(entryId);
    setActionError(null);

    try {
      const response = await patchTechnologyLedgerEntry(runId, entryId, body);
      if (!activeRef.current) return;
      setEntries((current) =>
        current.map((row) => (row.entryId === entryId ? response.entry : row)),
      );
      await loadLedger();
    } catch (error: unknown) {
      if (!activeRef.current) return;
      const failure = toApiLoadFailure(error);
      const blocked = technologyLedgerMutationBlockedReason(failure);
      setActionError({
        message: blocked ?? failure.message,
        correlationId: failure.correlationId,
      });
    } finally {
      if (activeRef.current) setActionEntryId(null);
    }
  }

  function renderActions(entry: TechnologyLedgerEntry): React.ReactNode {
    const busy = actionEntryId === entry.entryId;

    if (entry.status === "Assumed") {
      return (
        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={busy}
          onClick={() => void runPatch(entry.entryId, { status: "Chosen" })}
        >
          Approve
        </Button>
      );
    }

    if (entry.status === "Chosen" && !entry.isLocked) {
      return (
        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={busy}
          onClick={() => void runPatch(entry.entryId, { isLocked: true })}
        >
          Lock
        </Button>
      );
    }

    if (entry.status === "Chosen" && entry.isLocked) {
      return (
        <div className="flex flex-wrap gap-2">
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={busy}
            onClick={() => void runPatch(entry.entryId, { isLocked: false })}
          >
            Unlock
          </Button>
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={busy}
            onClick={() => setRationaleDialogEntry(entry)}
          >
            Edit note
          </Button>
        </div>
      );
    }

    return <span className="text-al-text-secondary">No approval action for this status.</span>;
  }

  return (
    <div
      className={cn(OPERATOR_CARD, "space-y-4")}
      data-testid="technology-baseline-panel"
    >
      <div>
        <h2 className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}>{sectionTitle}</h2>
        <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
          Authoritative technology choices for this review — approve agent proposals and lock rows before finalize.
        </p>
        {showConsistencyNote ? (
          <p className={cn("m-0 mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
            Technology consistency checks may flag unresolved assumptions — review Assumed rows below.
          </p>
        ) : null}
      </div>

      {showPreFinalizeBanner ? (
        <OperatorWarningCallout>
          Agent-proposed technology choices still need operator approval before this review should be treated as
          authoritative. Approve Assumed rows below or adjust intake evidence.
        </OperatorWarningCallout>
      ) : null}

      {!loading && driftWarnings.length > 0 ? (
        <div className="space-y-2" data-testid="technology-baseline-drift-warnings">
          {driftWarnings.map((warning) => (
            <OperatorWarningCallout key={`${warning.code}-${warning.role}`}>
              {warning.message}
            </OperatorWarningCallout>
          ))}
        </div>
      ) : null}

      {loading ? (
        <div data-testid="technology-baseline-loading">
          <OperatorLoadingNotice>Loading technology baseline…</OperatorLoadingNotice>
        </div>
      ) : null}

      {!loading && loadError !== null ? (
        <div data-testid="technology-baseline-error">
          <OperatorApiProblem
            problem={null}
            fallbackMessage={loadError}
            variant="warning"
          />
        </div>
      ) : null}

      {!loading && loadError === null && entries.length === 0 ? (
        <div data-testid="technology-baseline-empty">
          <OperatorEmptyState
            title="No technology baseline yet"
            description="No technology choices have been recorded for this review yet. Choices appear after intake evidence or an agent proposal is stored."
          />
        </div>
      ) : null}

      {!loading && loadError === null && entries.length > 0 ? (
        <EnterpriseTable ariaLabel="Technology baseline" data-testid="technology-baseline-table">
          <EnterpriseTableHead>
            <EnterpriseTableHeadRow>
              <EnterpriseTableHeaderCell>
                <span>Role</span>
                <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                  The architecture role this technology fills.
                </span>
              </EnterpriseTableHeaderCell>
              <EnterpriseTableHeaderCell>
                <span>Technology</span>
                <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                  The technology recorded for this role.
                </span>
              </EnterpriseTableHeaderCell>
              <EnterpriseTableHeaderCell>
                <span>Provider</span>
                <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                  Who provides this technology.
                </span>
              </EnterpriseTableHeaderCell>
              <EnterpriseTableHeaderCell>
                <span>Status</span>
                <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                  The recorded state of this baseline entry.
                </span>
              </EnterpriseTableHeaderCell>
              <EnterpriseTableHeaderCell>
                <span>Source</span>
                <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                  Where this baseline entry came from.
                </span>
              </EnterpriseTableHeaderCell>
              <EnterpriseTableHeaderCell>
                <span>Locked</span>
                <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                  Whether this entry is locked against further change.
                </span>
              </EnterpriseTableHeaderCell>
              <EnterpriseTableHeaderCell>
                <span>Actions</span>
                <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                  Approve, lock, or unlock this baseline record. These actions do not change Azure.
                </span>
              </EnterpriseTableHeaderCell>
            </EnterpriseTableHeadRow>
          </EnterpriseTableHead>
          <EnterpriseTableBody>
            {entries.map((entry) => {
              const statusTag = technologyLedgerStatusDisplayTag(entry);

              return (
                <EnterpriseTableRow key={entry.entryId}>
                  <EnterpriseTableCell>{technologyLedgerRoleLabel(entry.role)}</EnterpriseTableCell>
                  <EnterpriseTableCell>
                    <div className="space-y-1">
                      <span>
                        {entry.technologyName.trim().length > 0
                          ? entry.technologyName
                          : "Technology name was not stored."}
                      </span>
                      {entry.evidenceRef !== null && entry.evidenceRef.length > 0 ? (
                        <details
                          className="text-xs text-al-text-secondary"
                          open={openEvidenceRefEntryId === entry.entryId}
                        >
                          <summary
                            onClick={(event) => {
                              event.preventDefault();
                              setOpenEvidenceRefEntryId(
                                openEvidenceRefEntryId === entry.entryId ? null : entry.entryId,
                              );
                            }}
                            className="cursor-pointer">Evidence ref</summary>
                          <code className="mt-1 block truncate font-mono">{entry.evidenceRef}</code>
                        </details>
                      ) : (
                        <span className="text-xs text-al-text-secondary">Evidence ref was not stored.</span>
                      )}
                    </div>
                  </EnterpriseTableCell>
                  <EnterpriseTableCell>{technologyLedgerProviderDisplayLabel(entry)}</EnterpriseTableCell>
                  <EnterpriseTableCell>
                    <StatusTag kind={statusTag.kind} label={statusTag.label} />
                  </EnterpriseTableCell>
                  <EnterpriseTableCell>{technologyLedgerSourceLabel(entry.source)}</EnterpriseTableCell>
                  <EnterpriseTableCell>
                    <span className="inline-flex items-center gap-1">
                      {entry.isLocked ? (
                        <Lock className="size-3.5" aria-hidden />
                      ) : (
                        <LockOpen className="size-3.5 text-al-text-secondary" aria-hidden />
                      )}
                      {entry.isLocked ? "Yes" : "No"}
                    </span>
                  </EnterpriseTableCell>
                  <EnterpriseTableCell>{renderActions(entry)}</EnterpriseTableCell>
                </EnterpriseTableRow>
              );
            })}
          </EnterpriseTableBody>
        </EnterpriseTable>
      ) : null}

      {actionError !== null ? (
        <OperatorApiProblem
          problem={null}
          fallbackMessage={actionError.message}
          correlationId={actionError.correlationId}
          variant="error"
        />
      ) : null}

      <TechnologyBaselineRationaleDialog
        open={rationaleDialogEntry !== null}
        onOpenChange={(open) => {
          if (!open) {
            setRationaleDialogEntry(null);
          }
        }}
        initialRationale={rationaleDialogEntry?.rationale ?? ""}
        busy={rationaleDialogEntry !== null && actionEntryId === rationaleDialogEntry.entryId}
        onConfirm={(rationale) => {
          if (rationaleDialogEntry === null) {
            return;
          }

          void runPatch(rationaleDialogEntry.entryId, { rationale }).finally(() => {
            setRationaleDialogEntry(null);
          });
        }}
      />
    </div>
  );
}
