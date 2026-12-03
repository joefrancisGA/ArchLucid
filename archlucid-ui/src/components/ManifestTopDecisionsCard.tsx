"use client";

import { cn } from "@/lib/utils";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import Link from "next/link";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useMemo, useState } from "react";

import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { canonicalizeDemoRunId } from "@/lib/demo-run-canonical";
import {
  MANIFEST_TOP_DECISIONS_AREA_KEY_PARAM,
  manifestTopDecisionsAreaDisclosureHrefFromSearch,
  parseManifestTopDecisionsAreaKeyFromSearch,
} from "@/lib/manifests/manifest-top-decisions-area-disclosure-url";
import {
  MANIFEST_TOP_DECISIONS_SHOW_ALL_OPEN_PARAM,
  manifestTopDecisionsShowAllDisclosureHrefFromSearch,
  parseManifestTopDecisionsShowAllOpenFromSearch,
} from "@/lib/manifests/manifest-top-decisions-show-all-disclosure-url";
import {
  SHOWCASE_STATIC_DEMO_DECISION_ITEMS,
  SHOWCASE_STATIC_DEMO_DECISION_SYNOPSES,
  SHOWCASE_STATIC_DEMO_MANIFEST_ID,
  SHOWCASE_STATIC_DEMO_RUN_ID,
} from "@/lib/showcase-static-demo";
import {
  graphReviewRunExplanationHref,
  resolveGraphReviewDeskArchitectureId,
} from "@/lib/graph-finding-deep-links";
import type { ManifestSummary } from "@/types/authority";

export type ManifestTopDecisionsCardProps = {
  readonly summary: ManifestSummary;
  /** Buyer-polished shell: shorter headings and reviewer-oriented link labels. */
  readonly buyerPolishedLayout?: boolean;
};

function isShowcaseManifest(summary: ManifestSummary): boolean {
  return (
    summary.manifestId === SHOWCASE_STATIC_DEMO_MANIFEST_ID ||
    canonicalizeDemoRunId(summary.runId.trim()) === SHOWCASE_STATIC_DEMO_RUN_ID
  );
}

/**
 * Surfaces actionable decision excerpts for the curated Claims Intake showcase; for other manifests, links onward
 * when decisionCount is non-zero (API does not yet return individual decision bullets on ManifestSummary — see backlog).
 */
export function ManifestTopDecisionsCard(props: ManifestTopDecisionsCardProps) {
  const { summary, buyerPolishedLayout } = props;
  const router = useRouter();
  const pathname = usePathname() ?? "/";
  const searchParams = useSearchParams();
  const manifestTopDecisionsAreaKeyParam = searchParams.get(MANIFEST_TOP_DECISIONS_AREA_KEY_PARAM);
  const manifestTopDecisionsShowAllOpenParam = searchParams.get(MANIFEST_TOP_DECISIONS_SHOW_ALL_OPEN_PARAM);
  const [openAreaKey, setOpenAreaKeyState] = useState(() =>
    parseManifestTopDecisionsAreaKeyFromSearch(manifestTopDecisionsAreaKeyParam),
  );
  const [showAllOpen, setShowAllOpenState] = useState(() =>
    parseManifestTopDecisionsShowAllOpenFromSearch(manifestTopDecisionsShowAllOpenParam),
  );
  const deskArchitectureId = useMemo(
    () =>
      resolveGraphReviewDeskArchitectureId(summary.runId, {
        pathname,
        search: searchParams.toString(),
      }),
    [pathname, searchParams, summary.runId],
  );
  const runExplanationHref = useMemo(
    () => graphReviewRunExplanationHref(summary.runId, deskArchitectureId),
    [deskArchitectureId, summary.runId],
  );
  const syncOpenAreaKeyToUrl = useCallback(
    (areaKey: string | null) => {
      router.replace(
        manifestTopDecisionsAreaDisclosureHrefFromSearch(searchParams.toString(), areaKey, pathname),
        { scroll: false },
      );
    },
    [pathname, router, searchParams],
  );
  const setOpenAreaKey = useCallback(
    (areaKey: string | null) => {
      setOpenAreaKeyState(areaKey ?? "");
      syncOpenAreaKeyToUrl(areaKey);
    },
    [syncOpenAreaKeyToUrl],
  );
  const syncShowAllOpenToUrl = useCallback(
    (open: boolean) => {
      router.replace(
        manifestTopDecisionsShowAllDisclosureHrefFromSearch(searchParams.toString(), open, pathname),
        { scroll: false },
      );
    },
    [pathname, router, searchParams],
  );
  const setShowAllOpen = useCallback(
    (open: boolean) => {
      setShowAllOpenState(open);
      syncShowAllOpenToUrl(open);
    },
    [syncShowAllOpenToUrl],
  );
  const buyer = buyerPolishedLayout ?? false;

  useEffect(() => {
    setOpenAreaKeyState(parseManifestTopDecisionsAreaKeyFromSearch(manifestTopDecisionsAreaKeyParam));
  }, [manifestTopDecisionsAreaKeyParam]);

  useEffect(() => {
    setShowAllOpenState(parseManifestTopDecisionsShowAllOpenFromSearch(manifestTopDecisionsShowAllOpenParam));
  }, [manifestTopDecisionsShowAllOpenParam]);

  if (!isShowcaseManifest(summary)) {
    const excerpts = summary.topDecisionSynopses;
    const hasExcerpts = excerpts !== undefined && excerpts.length > 0;
    const previewsOmitted = excerpts === undefined;
    const previewsStoredEmpty = excerpts !== undefined && excerpts.length === 0;

    return (
      <Card>
        <CardHeader>
          <CardTitle className={cn("font-semibold text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>
            {buyer ? "Decisions in this package" : "Architectural decisions"}
          </CardTitle>
          <CardDescription>
            {buyer ? (
              <>
                This review records <strong>{summary.decisionCount}</strong> decision
                {summary.decisionCount === 1 ? "" : "s"}.
                {hasExcerpts
                  ? " Preview:"
                  : previewsOmitted
                    ? " Decision previews were not stored."
                    : previewsStoredEmpty
                      ? " Decision previews were stored empty."
                      : " Open the review for full context and evidence."}
              </>
            ) : (
              <>
                This review records <strong>{summary.decisionCount}</strong> decision
                {summary.decisionCount === 1 ? "" : "s"}
                {hasExcerpts
                  ? " — preview:"
                  : previewsOmitted
                    ? " — decision previews were not stored."
                    : previewsStoredEmpty
                      ? " — decision previews were stored empty."
                      : " — review the originating run for full evidence and narration."}
              </>
            )}
          </CardDescription>
        </CardHeader>
        <CardContent className="space-y-3">
          {hasExcerpts ? (
            <ul className="m-0 list-none space-y-2 p-0" data-testid="manifest-top-decision-excerpts">
              {excerpts.map((line, index) => (
                <li
                  key={`decision-excerpt-${line}-${index}`}
                  className={cn("rounded-md border border-neutral-200 bg-neutral-50/80 px-3 py-2 text-neutral-800 dark:border-neutral-700 dark:bg-neutral-900/40 dark:text-neutral-200", OPERATOR_TYPOGRAPHY.body)}
                >
                  {line}
                </li>
              ))}
            </ul>
          ) : null}
          <Button variant="outline" size="sm" asChild>
            <Link href={runExplanationHref}>
              {buyer ? "View on review" : "Open decisions on run"}
            </Link>
          </Button>
        </CardContent>
      </Card>
    );
  }

  if (buyer) {
    const sections: { area: string; lines: string[] }[] = [];
    const indexByArea = new Map<string, number>();

    for (const item of SHOWCASE_STATIC_DEMO_DECISION_ITEMS) {
      const existingIdx = indexByArea.get(item.controlArea);

      if (existingIdx === undefined) {
        indexByArea.set(item.controlArea, sections.length);
        sections.push({ area: item.controlArea, lines: [item.text] });
      } else {
        sections[existingIdx]!.lines.push(item.text);
      }
    }

    return (
      <Card id="manifest-key-decisions">
        <CardHeader>
          <CardTitle className={cn("font-semibold text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>Key decisions</CardTitle>
          <CardDescription>
            Grouped by control area — main architecture choices captured in this review.
          </CardDescription>
        </CardHeader>
        <CardContent className="space-y-3">
          {sections.map((section, idx) => {
            const sectionOpen =
              openAreaKey === section.area ||
              (manifestTopDecisionsAreaKeyParam === null && idx === 0);

            return (
              <details
                key={section.area}
                open={sectionOpen}
                onToggle={(event) => setOpenAreaKey(event.currentTarget.open ? section.area : null)}
                className="rounded-lg border border-neutral-200 dark:border-neutral-700"
              >
                <summary className="flex cursor-pointer select-none items-center justify-between px-3 py-2.5">
                  <span className={cn("font-semibold uppercase tracking-wide text-neutral-700 dark:text-neutral-300", OPERATOR_TYPOGRAPHY.helper)}>
                    {section.area}
                  </span>
                  <span className={cn("font-medium text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
                    {section.lines.length} decision{section.lines.length === 1 ? "" : "s"}
                  </span>
                </summary>
                <ul className="m-0 list-none space-y-2 border-t border-neutral-200 p-3 dark:border-neutral-700">
                  {section.lines.map((line) => (
                    <li
                      key={line}
                      className={cn("rounded-md border border-neutral-100 bg-white px-3 py-2 text-neutral-800 dark:border-neutral-700/60 dark:bg-neutral-900/40 dark:text-neutral-200", OPERATOR_TYPOGRAPHY.body)}
                    >
                      {line}
                    </li>
                  ))}
                </ul>
              </details>
            );
          })}
        </CardContent>
      </Card>
    );
  }

  const topThree = SHOWCASE_STATIC_DEMO_DECISION_SYNOPSES.slice(0, 3);
  const remainder = SHOWCASE_STATIC_DEMO_DECISION_SYNOPSES.slice(3);

  return (
    <Card id="manifest-key-decisions">
      <CardHeader>
        <CardTitle className={cn("font-semibold text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>{buyer ? "Key decisions" : "Top decisions"}</CardTitle>
        <CardDescription>
          {buyer
            ? "Main architecture choices captured in this review."
            : "Preview of key architecture choices captured in this review."}
        </CardDescription>
      </CardHeader>
      <CardContent className="space-y-4">
        <ul className="m-0 list-none space-y-2 p-0">
          {topThree.map((line) => (
            <li
              key={line}
              className={cn("rounded-md border border-neutral-200 bg-neutral-50/80 px-3 py-2 text-neutral-800 dark:border-neutral-700 dark:bg-neutral-900/40 dark:text-neutral-200", OPERATOR_TYPOGRAPHY.body)}
            >
              {line}
            </li>
          ))}
        </ul>

        {remainder.length > 0 ? (
          <details
            className="rounded-md border border-neutral-200 dark:border-neutral-700"
            data-testid="manifest-top-decisions-show-all"
            open={showAllOpen}
            onToggle={(event) => {
              setShowAllOpen(event.currentTarget.open);
            }}
          >
            <summary className={cn("cursor-pointer px-3 py-2 font-medium text-neutral-900 dark:text-neutral-100", OPERATOR_TYPOGRAPHY.body)}>
              Show all decisions ({SHOWCASE_STATIC_DEMO_DECISION_SYNOPSES.length} total)
            </summary>
            <ul className="m-0 list-none space-y-2 border-t border-neutral-200 p-3 dark:border-neutral-700">
              {remainder.map((line) => (
                <li key={line} className={cn("text-neutral-700 dark:text-neutral-300", OPERATOR_TYPOGRAPHY.body)}>
                  {line}
                </li>
              ))}
            </ul>
          </details>
        ) : null}
      </CardContent>
    </Card>
  );
}
