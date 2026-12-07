"use client";

import { cn } from "@/lib/utils";
import { useCallback, useState, type ReactNode, type SetStateAction } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { Loader2 } from "lucide-react";

import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog";
import { RunDetailDeliverablesBlockedPrerequisiteLine } from "@/components/runs/RunDetailDeliverablesBlockedPrerequisiteLine";
import { Button } from "@/components/ui/button";
import { downloadTerraformAdvisoryExportZip } from "@/lib/api";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { recordFirstExportOpenedOnce } from "@/lib/first-tenant-funnel-telemetry";
import { showError } from "@/lib/toast";
import { EXPORT_TERRAFORM_ADVISORY_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/exports/export-terraform-advisory-finalize-not-load-failure-copy";
import {
  runCollateralExportBlockedBecauseUnsealed,
  runCollateralSealedManifestCopyBlockedReason,
} from "@/lib/runs/run-collateral-sealed-manifest-guard";
import { terraformAdvisoryExportMutationBlockedReason } from "@/lib/runs/terraform-advisory-export-mutation-blocked-reason";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  parseTerraformAdvisoryExportConfirmOpenFromSearch,
  terraformAdvisoryExportConfirmHrefFromSearch,
} from "@/lib/reviews/terraform-advisory-export-confirm-url";
import { resolveReviewUrlStatePathname } from "@/lib/architecture/review-url-state-pathname";

export type ExportTerraformAdvisoryButtonProps = {
  runId: string;
  readonly manifestVersion?: string | null;
  readonly deliverablesExportBlockedReason?: string | null;
};

/** Run detail action: downloads advisory Terraform placeholder ZIP via API (disclaimer gate). */
export function ExportTerraformAdvisoryButton(props: ExportTerraformAdvisoryButtonProps): ReactNode {
  const { runId, manifestVersion = null } = props;
  const router = useRouter();
  const pathname = resolveReviewUrlStatePathname(usePathname(), runId);
  const searchParams = useSearchParams();
  const terraformExportConfirmParam = searchParams.get("terraformExportConfirm");
  const [open, setOpenState] = useState(() =>
    parseTerraformAdvisoryExportConfirmOpenFromSearch(terraformExportConfirmParam),
  );
  const [busy, setBusy] = useState(false);
  const sealedManifestBlockedReason = runCollateralSealedManifestCopyBlockedReason({
    runId,
    manifestVersion,
  });
  const deliverablesBlockedReason = props.deliverablesExportBlockedReason?.trim() ?? "";
  const exportBlockedReason =
    deliverablesBlockedReason.length > 0 ? deliverablesBlockedReason : sealedManifestBlockedReason;

  const syncTerraformExportConfirmToUrl = useCallback(
    (confirmOpen: boolean) => {
      router.replace(
        terraformAdvisoryExportConfirmHrefFromSearch(searchParams.toString(), confirmOpen, pathname),
        { scroll: false },
      );
    },
    [pathname, router, searchParams],
  );

  const setOpen = useCallback(
    (value: SetStateAction<boolean>) => {
      setOpenState((current) => {
        const next = typeof value === "function" ? value(current) : value;
        syncTerraformExportConfirmToUrl(next);

        return next;
      });
    },
    [syncTerraformExportConfirmToUrl],
  );

  const runDownload = useCallback(async () => {
    if (exportBlockedReason !== null) {
      return;
    }

    setBusy(true);

    try {
      recordFirstExportOpenedOnce();
      await downloadTerraformAdvisoryExportZip(runId);
      setOpen(false);
    } catch (e) {
      const failure = toApiLoadFailure(e);
      const blocked = terraformAdvisoryExportMutationBlockedReason(failure);

      showError("Could not download Terraform export", blocked ?? failure.message);
    } finally {
      setBusy(false);
    }
  }, [exportBlockedReason, runId]);

  return (
    <>
      <div className="flex flex-col gap-1">
        <Button
          type="button"
          variant="outline"
          size="sm"
          data-testid="export-terraform-advisory-button"
          disabled={exportBlockedReason !== null}
          onClick={() => setOpen(true)}
        >
          Export to Terraform
        </Button>
        {exportBlockedReason !== null ? (
          <>
            <p
              role="alert"
              className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="export-terraform-advisory-blocked-reason"
            >
              {exportBlockedReason}
            </p>
            {deliverablesBlockedReason.length === 0
              && runCollateralExportBlockedBecauseUnsealed({ runId, manifestVersion }) ? (
              <RunDetailDeliverablesBlockedPrerequisiteLine
                packageSealed={false}
                testIdSuffix="terraform-advisory"
              />
            ) : null}
            <p
              className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="export-terraform-advisory-finalize-not-load-failure"
            >
              {EXPORT_TERRAFORM_ADVISORY_FINALIZE_NOT_LOAD_FAILURE_LINE}
            </p>
          </>
        ) : null}
      </div>
      <AlertDialog
        open={open}
        onOpenChange={(next) => {
          if (busy) {
            return;
          }

          setOpen(next);
        }}
      >
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Export advisory Terraform</AlertDialogTitle>
            <AlertDialogDescription>
              Downloads a ZIP of comment-only advisory Terraform (.tf comments and ADVISORY.md). ArchLucid does not
              emit apply-ready resource blocks from this export.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={busy}>Cancel</AlertDialogCancel>
            <AlertDialogAction
              disabled={busy}
              className={cn(
                "border-transparent bg-neutral-900 text-neutral-50 shadow-sm hover:bg-neutral-800 hover:text-neutral-50 focus-visible:ring-neutral-400 dark:bg-neutral-200 dark:text-neutral-900 dark:hover:bg-neutral-300 dark:focus-visible:ring-neutral-500",
              )}
              onClick={(e) => {
                e.preventDefault();
                void runDownload();
              }}
            >
              {busy ? (
                <span className="inline-flex items-center gap-2">
                  <Loader2 className="h-4 w-4 shrink-0 animate-spin" aria-hidden />
                  Downloading…
                </span>
              ) : (
                "Download ZIP"
              )}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </>
  );
}
