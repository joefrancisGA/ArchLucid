"use client";

import Link from "next/link";
import { useEffect, useState } from "react";

import { ArchitectureDraftResumeControl } from "@/components/architecture/ArchitectureDraftResumeControl";
import { Button } from "@/components/ui/button";
import { useArchitectureDraftRegistryEntries } from "@/hooks/use-architecture-draft-registry-entries";
import { ARCHITECTURES_LIST_PATH } from "@/lib/architecture/architecture-routes";
import { CONTINUE_DRAFT_LABEL } from "@/lib/architecture/architecture-workflow-labels";
import {
  ARCHITECTURE_CREATION_CONTINUE_SECTION_TITLE,
  ARCHITECTURE_CREATION_RECENT_DRAFTS_BODY,
  ARCHITECTURE_CREATION_RECENT_DRAFTS_SECTION_TITLE,
  ARCHITECTURE_CREATION_VIEW_ALL_DRAFTS_LABEL,
} from "@/lib/create-vs-review-intake-copy";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { formatAbsoluteUpdatedAtTitle, formatRelativeTime } from "@/lib/relative-time";
import { ARCHITECTURE_CREATION_LOCAL_DRAFTS_LOADING_LABEL } from "@/lib/architectures-hub-copy";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/utils";

const ARCHITECTURE_CREATION_RESUME_PREVIEW_LIMIT = 3;

function resolveResumeSectionTitle(entryCount: number): string {
  if (entryCount === 1) {
    return ARCHITECTURE_CREATION_CONTINUE_SECTION_TITLE;
  }

  return ARCHITECTURE_CREATION_RECENT_DRAFTS_SECTION_TITLE;
}

/** `/architectures/new` — browser-local draft resume when registry entries exist (TB-1459). */
export function ArchitectureCreationLocalDraftsPanel(): React.JSX.Element | null {
  const entries = useArchitectureDraftRegistryEntries();
  const [registryHydrated, setRegistryHydrated] = useState(false);

  useEffect(() => {
    setRegistryHydrated(true);
  }, []);

  if (!registryHydrated) {
    return (
      <div
        role="status"
        aria-busy="true"
        aria-label={ARCHITECTURE_CREATION_LOCAL_DRAFTS_LOADING_LABEL}
        className="rounded-md border border-neutral-200 bg-neutral-50/40 p-4 dark:border-neutral-800 dark:bg-neutral-900/20"
        data-testid="architecture-creation-resume-drafts-loading"
      >
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
          {ARCHITECTURE_CREATION_LOCAL_DRAFTS_LOADING_LABEL}
        </p>
        <Skeleton className="mt-3 h-16 w-full max-w-xl" />
      </div>
    );
  }

  if (entries.length === 0) {
    return null;
  }

  const previewEntries = entries.slice(0, ARCHITECTURE_CREATION_RESUME_PREVIEW_LIMIT);
  const sectionTitle = resolveResumeSectionTitle(entries.length);

  return (
    <section
      className="rounded-md border border-neutral-200 bg-neutral-50/40 p-4 dark:border-neutral-800 dark:bg-neutral-900/20"
      data-testid="architecture-creation-resume-drafts"
      aria-label={sectionTitle}
    >
      <h2 className={cn("m-0", OPERATOR_TYPOGRAPHY.cardTitle)}>{sectionTitle}</h2>
      <p className={cn("m-0 mt-1 max-w-3xl text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
        {ARCHITECTURE_CREATION_RECENT_DRAFTS_BODY}
      </p>
      <ul className="m-0 mt-3 list-none space-y-3 p-0">
        {previewEntries.map((entry) => {
          const absoluteUpdated = formatAbsoluteUpdatedAtTitle(entry.lastUpdatedUtc);

          return (
            <li
              key={entry.draftId}
              className="rounded-md border border-neutral-200 bg-al-surface-raised px-3 py-2 dark:border-neutral-800"
              data-testid={`architecture-creation-resume-draft-${entry.draftId}`}
            >
              <p className={cn("m-0 line-clamp-2 break-words font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
                {entry.displayName}
              </p>
              <p className={cn("m-0 mt-1.5 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                <time dateTime={entry.lastUpdatedUtc} aria-label={`Updated ${absoluteUpdated}`}>
                  Updated {formatRelativeTime(entry.lastUpdatedUtc)}
                </time>
              </p>
              <div className="mt-2">
                <ArchitectureDraftResumeControl
                  draftId={entry.draftId}
                  label={CONTINUE_DRAFT_LABEL}
                  source="architectures-new"
                  variant="primary"
                  title={entry.displayName}
                  testId={`architecture-creation-resume-draft-continue-${entry.draftId}`}
                />
              </div>
            </li>
          );
        })}
      </ul>
      <div className="mt-3">
        <Button variant="outline" size="sm" asChild>
          <Link href={ARCHITECTURES_LIST_PATH} data-testid="architecture-creation-resume-drafts-view-all">
            {ARCHITECTURE_CREATION_VIEW_ALL_DRAFTS_LABEL}
          </Link>
        </Button>
      </div>
    </section>
  );
}
