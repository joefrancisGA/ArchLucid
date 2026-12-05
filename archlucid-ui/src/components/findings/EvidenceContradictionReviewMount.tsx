"use client";

import type { ReactElement } from "react";

import { Button } from "@/components/ui/button";
import { triggerBrowserBlobDownload } from "@/lib/api/downloads-blob-trigger-browser";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { useEvidenceContradictionEngineeringCaseLink } from "@/lib/findings/use-evidence-contradiction-engineering-case-link";
import {
  CONTRADICTION_LIMIT,
  CONTRADICTION_STATUS,
  formatEvidenceContradictionReview,
  type EvidenceContradictionReview,
} from "@/lib/findings/evidence-contradiction-review";
import { cn } from "@/lib/utils";

export type EvidenceContradictionReviewMountProps = {
  readonly review: EvidenceContradictionReview;
  readonly className?: string;
  readonly testId?: string;
  readonly runId?: string;
  readonly findingId?: string;
};

/** FND-115 — advisory competing observations; never a secure/insecure verdict. */
export function EvidenceContradictionReviewMount(props: EvidenceContradictionReviewMountProps): ReactElement {
  const testId = props.testId ?? "evidence-contradiction-review-mount";
  const engineeringCaseLink = useEvidenceContradictionEngineeringCaseLink(props.runId, props.findingId);

  return (
    <aside
      aria-label={CONTRADICTION_STATUS}
      className={cn(
        "rounded-md border border-al-border bg-al-surface-raised px-3 py-2 dark:border-neutral-700",
        props.className,
      )}
      data-testid={testId}
    >
      <p className={cn("m-0 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>{CONTRADICTION_STATUS}</p>
      <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>{CONTRADICTION_LIMIT}</p>
      <ul aria-label="Competing observations" className="m-0 mt-2 list-disc space-y-1 pl-4">
        {props.review.observations.map((row, index) => (
          <li key={`${row.evidenceReference}:${index}`} className={OPERATOR_TYPOGRAPHY.body}>
            Recorded as <strong>{row.value}</strong> · Source {row.source} · Evidence reference{" "}
            <code className="break-all">{row.evidenceReference}</code> · {row.provenance}
          </li>
        ))}
      </ul>
      <p className={cn("m-0 mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>{props.review.nextStep}</p>
      <div className="mt-2 flex flex-wrap gap-2">
        <Button
          type="button"
          variant="outline"
          size="sm"
          onClick={() => {
            void triggerBrowserBlobDownload(
              new Blob([formatEvidenceContradictionReview(props.review)], { type: "text/plain;charset=utf-8" }),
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
    </aside>
  );
}