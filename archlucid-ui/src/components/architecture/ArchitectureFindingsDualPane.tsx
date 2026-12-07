"use client";

import Link from "next/link";
import { useEffect, useMemo, useRef, useState, type ReactNode } from "react";
import { usePathname, useSearchParams } from "next/navigation";

import { commitHrefIfChanged } from "@/lib/navigation/replace-if-href-changed";

import { RUN_FINDING_EXPLAINABILITY_TITLE_OMITTED } from "@/components/runs/RunFindingExplainabilityTable";
import { Button } from "@/components/ui/button";
import { SeverityTag } from "@/components/ui/severity-tag";
import { StatusTag } from "@/components/ui/status-tag";
import {
  ARCHITECTURE_FINDINGS_DUAL_PANE_ALL_MUTED_FINDINGS,
  ARCHITECTURE_FINDINGS_DUAL_PANE_EMPTY_FINDINGS,
  ARCHITECTURE_FINDINGS_DUAL_PANE_INTRO,
  ARCHITECTURE_FINDINGS_DUAL_PANE_LINKED_VIEW_TITLE,
  ARCHITECTURE_FINDINGS_DUAL_PANE_LAYOUT_MODE_ID,
  buildArchitectureFindingsDualPaneFindingsHref,
  formatFindingDiagramMatchRowLabel,
  formatLinkedComponentStatus,
  resolveFindingDiagramSelectionSync,
  type ArchitectureFindingsDualPaneDiagramNode,
  type ArchitectureFindingsDualPaneFindingRef} from "@/lib/architecture/architecture-findings-dual-pane";
import { buildFindingDiagramSpotlight } from "@/lib/architecture/build-finding-diagram-spotlight";
import {
  ARCHITECTURE_DIAGRAM_FINDING_PARAM,
  architectureDiagramFindingHrefFromSearch,
  parseArchitectureDiagramFindingIdFromSearch,
  readArchitectureDiagramFindingIdFromWindowLocation} from "@/lib/architecture/architecture-findings-dual-pane-url";
import { REVIEW_DETAIL_FINDING_PARAM } from "@/lib/review-detail-workspace-tabs";
import { useWorkingBackLocator } from "@/hooks/use-working-back-locator";
import { useReviewWorkbenchSelection } from "@/components/reviews/ReviewWorkbenchSelectionContext";
import {
  severityBadgeLabel,
  severityKindFromNumericValue,
  type QuickDecisionFinding} from "@/lib/quick-decision-summary-derive";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY, OPERATOR_SELECTION } from "@/lib/design-tokens";
import { EvidenceContradictionReviewMount } from "@/components/findings/EvidenceContradictionReviewMount";
import type { ScopedEvidenceContradictionReviewItem } from "@/lib/findings/select-scoped-evidence-contradiction-reviews";
import { cn } from "@/lib/utils";

export type ArchitectureFindingsDualPaneProps = {
  readonly runId: string;
  readonly architectureId?: string | null;
  readonly findings: readonly QuickDecisionFinding[];
  /** Existing diagram island (ArchitectureDiagramPanel) rendered on the left. */
  readonly diagram: ReactNode;
  readonly diagramNodes?: readonly ArchitectureFindingsDualPaneDiagramNode[];
  readonly onHighlightedNodeIdChange?: (nodeId: string | null) => void;
  /** FND-115 scoped reviews from checklist coverage (advisory; not a diagram topology edge). */
  readonly scopedEvidenceContradictionReviews?: readonly ScopedEvidenceContradictionReviewItem[];
  /** When set (e.g. authorized graph snapshot), threads into engineering impacts deep links. */
  readonly evidenceGraphSnapshotId?: string | null;
  readonly className?: string;
};

function toFindingRef(finding: QuickDecisionFinding): ArchitectureFindingsDualPaneFindingRef {
  return {
    findingId: finding.findingId,
    title: finding.title,
    wireJson: finding.aiReasoning?.wireJson ?? null};
}

/**
 * TB-2201 — side-by-side architecture diagram and findings with selection sync.
 * Provenance ("why is this here?") remains TB-2180 on the diagram panel.
 */
export function ArchitectureFindingsDualPane(props: ArchitectureFindingsDualPaneProps): React.JSX.Element {
  const workingBackLocator = useWorkingBackLocator({
    reviewId: props.runId,
    architectureId: props.architectureId});
  const pathname = usePathname() ?? workingBackLocator.reviewJobHref;
  const searchParams = useSearchParams();
  const searchParamFindingId = useMemo(
    () =>
      parseArchitectureDiagramFindingIdFromSearch(
        searchParams.get(REVIEW_DETAIL_FINDING_PARAM),
        searchParams.get(ARCHITECTURE_DIAGRAM_FINDING_PARAM),
      ),
    [searchParams],
  );
  const workbenchSelection = useReviewWorkbenchSelection();
  const setSelectedFindingId = workbenchSelection?.setSelectedFindingId;
  const reconcileSelectedFindingId = workbenchSelection?.reconcileSelectedFindingId;
  const [urlFindingId, setUrlFindingId] = useState(
    () => readArchitectureDiagramFindingIdFromWindowLocation(),
  );
  const diagramNodes = props.diagramNodes ?? [];
  const [localSelectedFindingId, setLocalSelectedFindingId] = useState<string | null>(null);
  const selectedFindingId =
    workbenchSelection !== null ? workbenchSelection.selectedFindingId : localSelectedFindingId;
  const findingItemRefs = useRef<Map<string, HTMLLIElement>>(new Map());

  const visibleFindings = useMemo(
    () => props.findings.filter((finding) => !finding.isMuted),
    [props.findings],
  );

  const selectedFinding =
    selectedFindingId === null
      ? null
      : (visibleFindings.find((finding) => finding.findingId === selectedFindingId) ?? null);

  const selectionSync = useMemo(() => {
    if (selectedFinding === null) {
      return null;
    }

    return resolveFindingDiagramSelectionSync(toFindingRef(selectedFinding), diagramNodes);
  }, [diagramNodes, selectedFinding]);

  const spotlightText = useMemo(() => {
    if (selectedFinding === null || selectionSync === null) {
      return null;
    }

    return buildFindingDiagramSpotlight(selectionSync, toFindingRef(selectedFinding));
  }, [selectedFinding, selectionSync]);

  const onHighlightedNodeIdChange = props.onHighlightedNodeIdChange;

  useEffect(() => {
    const syncFindingIdFromUrl = (): void => {
      setUrlFindingId(readArchitectureDiagramFindingIdFromWindowLocation());
    };

    syncFindingIdFromUrl();
    window.addEventListener("popstate", syncFindingIdFromUrl);

    return () => {
      window.removeEventListener("popstate", syncFindingIdFromUrl);
    };
  }, []);

  useEffect(() => {
    // Next.js client navigations update useSearchParams before window.location.search catches up.
    setUrlFindingId((current) => (current === searchParamFindingId ? current : searchParamFindingId));
  }, [props.runId, searchParamFindingId]);

  useEffect(() => {
    const resolvedFindingId = urlFindingId.trim();

    if (resolvedFindingId.length === 0) {
      return;
    }

    const exists = visibleFindings.some((finding) => finding.findingId === resolvedFindingId);

    if (!exists) {
      return;
    }

    if (selectedFindingId === resolvedFindingId) {
      return;
    }

    if (reconcileSelectedFindingId !== undefined) {
      reconcileSelectedFindingId(resolvedFindingId);
    } else {
      setLocalSelectedFindingId(resolvedFindingId);
    }
  }, [reconcileSelectedFindingId, selectedFindingId, urlFindingId, visibleFindings]);

  const selectFindingWithUrl = (findingId: string | null): void => {
    if (workbenchSelection !== null) {
      workbenchSelection.setSelectedFindingId(findingId);

      return;
    }

    setLocalSelectedFindingId(findingId);
    commitHrefIfChanged(
      architectureDiagramFindingHrefFromSearch(window.location.search, findingId, pathname),
      { notify: false },
    );
  };

  useEffect(() => {
    const nodeId = selectionSync?.matchedNodeId ?? null;
    onHighlightedNodeIdChange?.(nodeId);
  }, [onHighlightedNodeIdChange, selectionSync?.matchedNodeId]);

  useEffect(() => {
    if (selectedFindingId === null) {
      return;
    }

    const el = findingItemRefs.current.get(selectedFindingId);

    if (el !== undefined) {
      el.scrollIntoView({ block: "nearest", behavior: "smooth" });
    }
  }, [selectedFindingId]);

  const findingsHref = buildArchitectureFindingsDualPaneFindingsHref(props.runId);

  return (
    <section
      className={cn("space-y-3", props.className)}
      data-testid="architecture-findings-dual-pane"
      data-layout-mode={ARCHITECTURE_FINDINGS_DUAL_PANE_LAYOUT_MODE_ID}
      aria-labelledby="architecture-findings-dual-pane-heading"
    >
      <div className="space-y-1">
        <h3
          id="architecture-findings-dual-pane-heading"
          className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
        >
          {ARCHITECTURE_FINDINGS_DUAL_PANE_LINKED_VIEW_TITLE}
        </h3>
        <p className={cn("m-0 max-w-3xl text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
          {ARCHITECTURE_FINDINGS_DUAL_PANE_INTRO}
        </p>
      </div>

      {selectionSync !== null ? (
        <p
          className={cn(
            "m-0 rounded-md border border-neutral-200 bg-neutral-50/80 px-3 py-2 text-al-text-primary dark:border-neutral-700 dark:bg-neutral-900/40 dark:text-neutral-100",
            OPERATOR_TYPOGRAPHY.helper,
          )}
          role="status"
          data-testid="architecture-findings-dual-pane-link-status"
        >
          {formatLinkedComponentStatus(selectionSync)}
        </p>
      ) : null}

      {spotlightText !== null ? (
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          role="status"
          data-testid="architecture-findings-dual-pane-spotlight"
        >
          {spotlightText}
        </p>
      ) : null}

      <div className="grid gap-4 lg:grid-cols-[minmax(0,1.2fr)_minmax(0,1fr)]">
        <div className="min-w-0 space-y-3" data-testid="architecture-findings-dual-pane-diagram">
          {(props.scopedEvidenceContradictionReviews ?? []).map((item, index) => (
            <EvidenceContradictionReviewMount
              key={`${item.findingId}:${item.review.observations[0]?.evidenceReference ?? index}`}
              review={item.review}
              runId={props.runId}
              findingId={item.findingId}
              snapshotId={props.evidenceGraphSnapshotId?.trim() || undefined}
              testId={`architecture-findings-dual-pane-contradiction-${index}`}
            />
          ))}
          {props.diagram}
        </div>

        <aside
          className="min-w-0 space-y-3 rounded-lg border border-neutral-200 bg-white p-3 dark:border-neutral-800 dark:bg-neutral-950"
          data-testid="architecture-findings-dual-pane-findings"
          aria-label="Findings linked to architecture diagram"
        >
          <div className="flex flex-wrap items-center justify-between gap-2">
            <p className={cn("m-0 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>Findings</p>
            <Button type="button" variant="outline" size="sm" asChild>
              <Link href={findingsHref} className={OPERATOR_LINK.nav}>
                Open findings tab
              </Link>
            </Button>
          </div>

          {visibleFindings.length === 0 ? (
            <p
              className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="architecture-findings-dual-pane-empty"
            >
              {props.findings.length > 0
                ? ARCHITECTURE_FINDINGS_DUAL_PANE_ALL_MUTED_FINDINGS
                : ARCHITECTURE_FINDINGS_DUAL_PANE_EMPTY_FINDINGS}
            </p>
          ) : (
            <ul className="m-0 max-h-[32rem] list-none space-y-2 overflow-y-auto p-0">
              {visibleFindings.map((finding) => {
                const active = finding.findingId === selectedFindingId;
                const sync = resolveFindingDiagramSelectionSync(toFindingRef(finding), diagramNodes);

                return (
                  <li
                    key={finding.findingId}
                    ref={(el) => {
                      if (el === null) {
                        findingItemRefs.current.delete(finding.findingId);
                      } else {
                        findingItemRefs.current.set(finding.findingId, el);
                      }
                    }}
                  >
                    <button
                      type="button"
                      className={cn(
                        "w-full rounded-md border px-3 py-2 text-left transition-colors",
                        active
                          ? OPERATOR_SELECTION.tile
                          : "border-neutral-200 bg-white hover:bg-neutral-50 dark:border-neutral-800 dark:bg-neutral-950 dark:hover:bg-neutral-900",
                      )}
                      aria-pressed={active}
                      data-finding-id={finding.findingId}
                      data-finding-title={finding.title}
                      data-testid={`architecture-findings-dual-pane-finding-${finding.findingId}`}
                      onClick={() => {
                        selectFindingWithUrl(finding.findingId);
                      }}
                    >
                      <div className="flex flex-wrap items-center gap-2">
                        {finding.severityValue == null || !Number.isFinite(finding.severityValue) ? (
                          <StatusTag kind="neutral" label={severityBadgeLabel(finding.severityValue)} />
                        ) : (
                          <SeverityTag
                            severity={severityKindFromNumericValue(finding.severityValue)}
                            label={severityBadgeLabel(finding.severityValue)}
                          />
                        )}
                        {formatFindingDiagramMatchRowLabel(sync) !== null ? (
                          <span
                            className={cn("text-al-text-secondary dark:text-neutral-200", OPERATOR_TYPOGRAPHY.helper)}
                            data-testid={`architecture-findings-dual-pane-finding-node-${finding.findingId}`}
                          >
                            {formatFindingDiagramMatchRowLabel(sync)}
                          </span>
                        ) : null}
                      </div>
                      <p className={cn("m-0 mt-1 text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
                        {finding.title.trim().length > 0 ? finding.title : RUN_FINDING_EXPLAINABILITY_TITLE_OMITTED}
                      </p>
                    </button>
                  </li>
                );
              })}
            </ul>
          )}
        </aside>
      </div>
    </section>
  );
}