"use client";

import Link from "next/link";

import { cn } from "@/lib/utils";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  ASK_CITATION_FOLLOW_UPS_WORKSPACE_PATH_HELPER,
  resolveAskCitationFollowUpsEmptyNote,
  type AskCitationActionFollowUp,
} from "@/lib/ask-citation-action-follow-ups";
import { ASK_REVIEW_CITATION_CHIP_OVERFLOW_UNLISTED_SOURCES_LINE } from "@/lib/insights/ask-review-citation-chip-overflow-unlisted-sources-copy";

export type AskCitationActionFollowUpsProps = {
  readonly chips: readonly AskCitationActionFollowUp[];
  /** When true and chips are empty, show an honest empty note instead of hiding the region. */
  readonly showHonestEmpty?: boolean;
  readonly citationRefsOmitted?: boolean;
  readonly citationRefsStoredEmpty?: boolean;
  readonly reviewId?: string;
};

/**
 * Post-answer deep-link chips for cited findings / evidence / disposition (TB-2219).
 */
export function AskCitationActionFollowUps(props: AskCitationActionFollowUpsProps) {
  const { chips, showHonestEmpty = false } = props;

  if (chips.length === 0) {
    if (!showHonestEmpty) {
      return null;
    }

    const emptyNote = resolveAskCitationFollowUpsEmptyNote({
      citationRefsOmitted: props.citationRefsOmitted === true,
      citationRefsStoredEmpty: props.citationRefsStoredEmpty === true,
    });

    return (
      <div
        className="mt-3"
        data-testid="ask-citation-action-follow-ups"
        role="region"
        aria-label="Cited finding follow-ups"
      >
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>{emptyNote}</p>
      </div>
    );
  }

  return (
    <div
      className="mt-3 space-y-2"
      data-testid="ask-citation-action-follow-ups"
      role="region"
      aria-label="Cited finding follow-ups"
    >
      <p className={cn("m-0 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.helper)}>
        Open cited finding in review
      </p>
      <p
        className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
        data-testid="ask-citation-action-workspace-path-helper"
      >
        {ASK_CITATION_FOLLOW_UPS_WORKSPACE_PATH_HELPER}
      </p>
      <p
        className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
        data-testid="ask-review-citation-chip-overflow-unlisted-sources"
      >
        {ASK_REVIEW_CITATION_CHIP_OVERFLOW_UNLISTED_SOURCES_LINE}
      </p>
      <div className="flex flex-wrap gap-2">
        {chips.map((chip) =>
          chip.href !== null && chip.href.length > 0 ? (
            <Link
              key={`${chip.kind}-${chip.citationId}-${chip.href}`}
              href={chip.href}
              data-testid={`ask-citation-action-${chip.kind}`}
              className={cn(
                "inline-flex h-auto max-w-full items-center rounded-md border border-neutral-300 bg-white px-2.5 py-1.5 font-medium text-al-text-primary no-underline hover:bg-neutral-50 dark:border-neutral-600 dark:bg-neutral-900 dark:text-neutral-100 dark:hover:bg-neutral-800",
                OPERATOR_TYPOGRAPHY.helper,
              )}
            >
              {chip.label}
            </Link>
          ) : (
            <span
              key={`${chip.kind}-${chip.citationId}-text`}
              data-testid={`ask-citation-action-${chip.kind}`}
              className={cn(
                "inline-flex h-auto max-w-full items-center rounded-md border border-neutral-300 bg-white px-2.5 py-1.5 font-medium text-al-text-secondary dark:border-neutral-600 dark:bg-neutral-900 dark:text-neutral-300",
                OPERATOR_TYPOGRAPHY.helper,
              )}
            >
              {chip.label}
            </span>
          ),
        )}
      </div>
    </div>
  );
}
