"use client";

import { cn } from "@/lib/utils";
import type { ReactElement } from "react";

import { SeverityTag } from "@/components/ui/severity-tag";
import { Button } from "@/components/ui/button";
import { triggerBrowserBlobDownload } from "@/lib/api/downloads-blob-trigger-browser";
import { CONTRADICTION_LIMIT, formatEvidenceContradictionReview, type EvidenceContradictionReview } from "@/lib/findings/evidence-contradiction-review";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  FINDINGS_SNAPSHOT_CHECKLIST_CATEGORY_NOT_STORED,
  FINDINGS_SNAPSHOT_CHECKLIST_RECOMMENDATION_NOT_STORED,
  type ChecklistCoverageItem,
} from "@/lib/findings/findings-snapshot-insight-density";
import {
  severityBadgeLabel,
  severityKindFromNumericValue,
} from "@/lib/quick-decision-severity-labels";
import { useEvidenceContradictionEngineeringCaseLink } from "@/lib/findings/use-evidence-contradiction-engineering-case-link";

export type CoverageChecklistPanelProps = {
  readonly items: readonly ChecklistCoverageItem[];
  readonly className?: string;
  readonly runId?: string;
};

/** TB-384: compact hygiene checklist separate from decision-grade findings. */
export function CoverageChecklistPanel(props: CoverageChecklistPanelProps): ReactElement | null {
  if (props.items.length === 0) {
    return null;
  }

  return (
    <section
      aria-labelledby="coverage-checklist-heading"
      className={cn(
        "rounded-md border border-neutral-200 bg-al-surface-raised p-4 dark:border-neutral-700",
        props.className,
      )}
      data-testid="coverage-checklist-panel"
    >
      <div className="mb-3 space-y-1">
        <h3
          id="coverage-checklist-heading"
          className={cn("m-0 font-semibold text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}
        >
          Coverage checklist
        </h3>
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
          Basic hygiene observations demoted from decision-grade findings — review for completeness, not governance blocking.
        </p>
      </div>
      <ul className="m-0 list-none space-y-2 p-0">
        {props.items.map((item) => (
          <li
            key={item.findingId}
            className="rounded-md border border-neutral-200 bg-white px-3 py-2 dark:border-neutral-700 dark:bg-neutral-950/40"
            data-testid={`coverage-checklist-item-${item.findingId}`}
          >
            <div className="flex flex-wrap items-center gap-2">
              <SeverityTag
                severity={severityBadgeLabel(item.severityValue)}
                kind={severityKindFromNumericValue(item.severityValue)}
                label={severityBadgeLabel(item.severityValue)}
              />
              <span className={cn("font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>{item.title}</span>
            </div>
            <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
              {item.category ?? FINDINGS_SNAPSHOT_CHECKLIST_CATEGORY_NOT_STORED}
            </p>
            <p className={cn("m-0 mt-1 leading-relaxed text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>
              {item.recommendation !== null && item.recommendation.trim().length > 0
                ? item.recommendation
                : FINDINGS_SNAPSHOT_CHECKLIST_RECOMMENDATION_NOT_STORED}
            </p>
            {item.contradiction !== undefined ? (
              <ContradictionReview runId={props.runId} findingId={item.findingId} review={item.contradiction} />
            ) : null}
          </li>
        ))}
      </ul>
    </section>
  );
}

function ContradictionReview({
  runId,
  findingId,
  review,
}: {
  readonly runId?: string;
  readonly findingId: string;
  readonly review: EvidenceContradictionReview;
}) {
  const engineeringCaseLink = useEvidenceContradictionEngineeringCaseLink(runId, findingId);

  return (
    <div className="mt-2 space-y-2">
      <p className={OPERATOR_TYPOGRAPHY.body}>{CONTRADICTION_LIMIT}</p>
      <ul aria-label="Competing observations" className="list-disc space-y-1 pl-4">
        {review.observations.map((row, index) => (
          <li key={`${row.evidenceReference}:${index}`} className={OPERATOR_TYPOGRAPHY.body}>
            Recorded as <strong>{row.value}</strong> · Source {row.source} · Evidence reference{" "}
            <code className="break-all">{row.evidenceReference}</code> · {row.provenance}
          </li>
        ))}
      </ul>
      <p className={OPERATOR_TYPOGRAPHY.body}>{review.nextStep}</p>
      <div className="flex flex-wrap gap-2">
        <Button
          type="button"
          variant="outline"
          size="sm"
          onClick={() => {
            void triggerBrowserBlobDownload(
              new Blob([formatEvidenceContradictionReview(review)], { type: "text/plain;charset=utf-8" }),
              "unresolved-evidence-conflict.txt",
            ).catch((error) => {
              console.error("Failed to download unresolved evidence report", error);
            });
          }}
        >
          Download unresolved evidence report
        </Button>
        {engineeringCaseLink.href !== null ? (
          <Button type="button" variant="outline" size="sm" asChild>
            <a
              href={engineeringCaseLink.href}
              rel="noreferrer"
              target="_blank"
              data-testid="evidence-contradiction-engineering-case-link"
            >
              Open engineering case impacts
            </a>
          </Button>
        ) : null}
      </div>
    </div>
  );
}
