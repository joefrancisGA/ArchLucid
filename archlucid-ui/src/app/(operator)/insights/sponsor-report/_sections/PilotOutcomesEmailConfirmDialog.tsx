"use client";

import { cn } from "@/lib/utils";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { SponsorSendPathHonestyPanel } from "@/components/help/SponsorSendPathHonestyPanel";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import type { PilotOutcomesEmailPreview } from "./pilot-value-report-pilot-page-view-model";

type Props = {
  readonly open: boolean;
  readonly preview: PilotOutcomesEmailPreview | null;
  readonly busy: boolean;
  readonly onClose: () => void;
  readonly onConfirm: () => void;
};

export function PilotOutcomesEmailConfirmDialog(props: Props) {
  if (props.preview === null) {
    return null;
  }

  const preview = props.preview;

  return (
    <Dialog
      open={props.open}
      onOpenChange={(nextOpen) => {
        if (!nextOpen && !props.busy) {
          props.onClose();
        }
      }}
    >
      <DialogContent
        className="sm:max-w-lg"
        data-testid="pilot-outcomes-email-dialog"
        closeAriaLabel="Dismiss send sponsor briefing dialog"
        onPointerDownOutside={(event) => {
          if (props.busy) {
            event.preventDefault();
          }
        }}
        onEscapeKeyDown={(event) => {
          if (props.busy) {
            event.preventDefault();
          }
        }}
      >
        <DialogHeader>
          <DialogTitle className={OPERATOR_TYPOGRAPHY.pageTitle}>Send sponsor briefing</DialogTitle>
          <DialogDescription className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>
            Review what will be included before opening your email client.
          </DialogDescription>
        </DialogHeader>

        <dl className={cn("space-y-2", OPERATOR_TYPOGRAPHY.body)}>
          <div>
            <dt className="text-al-text-secondary">Recipient</dt>
            <dd className="m-0">{preview.recipient}</dd>
          </div>
          <div>
            <dt className="text-al-text-secondary">Reporting period</dt>
            <dd className="m-0">{preview.reportingPeriodLabel}</dd>
          </div>
          <div>
            <dt className="text-al-text-secondary">Included sections</dt>
            <dd className="m-0">
              <ul className="m-0 list-disc pl-5">
                {preview.includedSections.map((section) => (
                  <li key={section}>{section}</li>
                ))}
              </ul>
            </dd>
          </div>
          <div>
            <dt className="text-al-text-secondary">Format</dt>
            <dd className="m-0">{preview.attachmentFormat}</dd>
          </div>
          <div>
            <dt className="text-al-text-secondary">Based on current saved data</dt>
            <dd className="m-0">{preview.basedOnCurrentData ? "Yes" : "No — period has no finalized reviews"}</dd>
          </div>
        </dl>

        <SponsorSendPathHonestyPanel
          className="mt-2"
          showSsoOptional={false}
          testIdPrefix="pilot-outcomes-email"
        />

        <DialogFooter className="mt-2 sm:justify-end">
          <Button type="button" variant="outline" onClick={props.onClose} disabled={props.busy}>
            Cancel
          </Button>
          <Button type="button" variant="default" onClick={() => void props.onConfirm()} disabled={props.busy}>
            {props.busy ? "Sending sponsor report…" : "Open email to send"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}