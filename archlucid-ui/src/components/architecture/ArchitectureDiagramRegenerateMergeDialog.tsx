"use client";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  ARCHITECTURE_DIAGRAM_REGENERATE_MERGE_APPLY,
  ARCHITECTURE_DIAGRAM_REGENERATE_MERGE_DISCARD_EDITS,
  ARCHITECTURE_DIAGRAM_REGENERATE_MERGE_LEAD,
  ARCHITECTURE_DIAGRAM_REGENERATE_MERGE_TITLE,
} from "@/lib/architecture/architecture-diagram-copy";
import type { MergeArchitectureDiagramVersionsResult } from "@/lib/architecture/merge-architecture-diagram-versions";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";
import { useState } from "react";

export type ArchitectureDiagramRegenerateMergeDialogProps = {
  readonly open: boolean;
  readonly mergePreview: MergeArchitectureDiagramVersionsResult | null;
  readonly onOpenChange: (open: boolean) => void;
  readonly onApplyMerge: () => void;
  readonly onDiscardEdits: () => void;
};

export function ArchitectureDiagramRegenerateMergeDialog(
  props: ArchitectureDiagramRegenerateMergeDialogProps,
): React.JSX.Element {
  const [confirmed, setConfirmed] = useState(false);
  const canApply = props.mergePreview !== null && confirmed;

  return (
    <Dialog
      open={props.open}
      onOpenChange={(open) => {
        if (!open) {
          setConfirmed(false);
        }

        props.onOpenChange(open);
      }}
    >
      <DialogContent data-testid="architecture-diagram-regenerate-merge-dialog">
        <DialogHeader>
          <DialogTitle>{ARCHITECTURE_DIAGRAM_REGENERATE_MERGE_TITLE}</DialogTitle>
          <DialogDescription>{ARCHITECTURE_DIAGRAM_REGENERATE_MERGE_LEAD}</DialogDescription>
        </DialogHeader>
        {props.mergePreview !== null ? (
          <div className="space-y-2">
            <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
              {props.mergePreview.userOnlyNodeIds.length} user-only node(s); {props.mergePreview.incomingOnlyNodeIds.length}{" "}
              new inferred node(s); {props.mergePreview.conflicts.length} conflict(s).
            </p>
            {props.mergePreview.conflicts.map((conflict) => (
              <p key={conflict.id} className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
                Conflict on {conflict.id}: kept “{conflict.userLabel}”, incoming “{conflict.incomingLabel}”.
              </p>
            ))}
          </div>
        ) : null}
        {props.mergePreview !== null ? (
          <label className={cn("flex items-center gap-2", OPERATOR_TYPOGRAPHY.helper)}>
            <input
              type="checkbox"
              checked={confirmed}
              onChange={(event) => setConfirmed(event.target.checked)}
              data-testid="architecture-diagram-regenerate-merge-confirm"
            />
            I reviewed merge additions and conflicts.
          </label>
        ) : null}
        <div className="flex flex-wrap justify-end gap-2">
          <Button type="button" variant="outline" onClick={() => props.onDiscardEdits()}>
            {ARCHITECTURE_DIAGRAM_REGENERATE_MERGE_DISCARD_EDITS}
          </Button>
          <Button
            type="button"
            variant="default"
            disabled={!canApply}
            data-testid="architecture-diagram-regenerate-merge-apply"
            onClick={() => props.onApplyMerge()}
          >
            {ARCHITECTURE_DIAGRAM_REGENERATE_MERGE_APPLY}
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  );
}