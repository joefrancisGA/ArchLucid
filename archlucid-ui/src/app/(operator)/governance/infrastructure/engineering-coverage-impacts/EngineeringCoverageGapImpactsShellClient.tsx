"use client";

import Link from "next/link";
import { useSearchParams } from "next/navigation";
import type { ReactElement } from "react";

import { Button } from "@/components/ui/button";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { buildEvidenceContradictionDiagramReconcileWorkbenchHref } from "@/lib/findings/build-evidence-contradiction-diagram-reconcile-workbench-href";
import { ENGINEERING_COVERAGE_IMPACTS_MISSING_SCOPE_NOT_EMPTY_LINE } from "@/lib/findings/engineering-coverage-impacts-missing-scope-honesty-copy";
import { cn } from "@/lib/utils";

export function EngineeringCoverageGapImpactsShellClient(): ReactElement {
  const searchParams = useSearchParams();
  const caseId = searchParams.get("caseId")?.trim() ?? "";
  const runId = searchParams.get("runId")?.trim() ?? "";
  const snapshotId = searchParams.get("snapshotId")?.trim() ?? "";
  const findingId = searchParams.get("findingId")?.trim() ?? "";
  const returnHref = buildEvidenceContradictionDiagramReconcileWorkbenchHref({
    runId,
    snapshotId,
    findingId,
  });

  return (
    <div className="mx-auto max-w-2xl space-y-4 p-6" data-testid="engineering-coverage-impacts-shell">
      <h1 className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}>
        Engineering coverage gap impacts
      </h1>
      <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>
        Case <code className="break-all">{caseId || "unknown"}</code> for run{" "}
        <code className="break-all">{runId || "unknown"}</code>. Impacts remain authoritative on the API; this shell
        only surfaces navigation back to the diagram reconcile workbench when scope pins are present.
      </p>
      {caseId.length === 0 || runId.length === 0 || snapshotId.length === 0 ? (
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="engineering-coverage-impacts-missing-scope-not-empty">
          {ENGINEERING_COVERAGE_IMPACTS_MISSING_SCOPE_NOT_EMPTY_LINE}
        </p>
      ) : null}
      {returnHref !== null ? (
        <Button type="button" variant="outline" size="sm" asChild>
          <Link
            href={returnHref}
            data-testid="engineering-impacts-return-diagram-reconcile"
          >
            Return to diagram reconcile
          </Link>
        </Button>
      ) : (
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
          Missing snapshot pin — open diagram reconcile from SecureNow navigation with run and snapshot query params.
        </p>
      )}
      {caseId.length > 0 && runId.length > 0 ? (
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
          Raw impacts API:{" "}
          <Link
            className={OPERATOR_LINK.inline}
            href={`/api/proxy/v1/internal/engineering/coverage-gaps/${caseId}/impacts`}
            target="_blank"
            rel="noreferrer"
          >
            Open JSON impacts
          </Link>
        </p>
      ) : null}
    </div>
  );
}