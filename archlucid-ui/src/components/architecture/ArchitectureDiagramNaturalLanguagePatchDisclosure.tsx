"use client";

import { useMemo, useState } from "react";

import { Button } from "@/components/ui/button";
import {
  ARCHITECTURE_DIAGRAM_NL_PATCH_ACCEPT_ACTION,
  ARCHITECTURE_DIAGRAM_NL_PATCH_DISCARD_ACTION,
  ARCHITECTURE_DIAGRAM_NL_PATCH_DISCLOSURE_SUMMARY,
  ARCHITECTURE_DIAGRAM_NL_PATCH_PROMPT_LABEL,
} from "@/lib/architecture/architecture-diagram-copy";
import type { ArchitectureDiagramPatch } from "@/lib/architecture/architecture-diagram-patch-types";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";
import { proposeArchitectureDiagramPatchesFromText } from "@/lib/architecture/propose-architecture-diagram-patches-from-text";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

export type ArchitectureDiagramNaturalLanguagePatchDisclosureProps = {
  readonly model: ArchitectureDiagramModel;
  readonly canEdit: boolean;
  readonly onAcceptPatches: (patches: readonly ArchitectureDiagramPatch[]) => void;
};

export function ArchitectureDiagramNaturalLanguagePatchDisclosure(
  props: ArchitectureDiagramNaturalLanguagePatchDisclosureProps,
): React.JSX.Element | null {
  const [prompt, setPrompt] = useState("");
  const [previewPatches, setPreviewPatches] = useState<readonly ArchitectureDiagramPatch[]>([]);
  const [previewWarnings, setPreviewWarnings] = useState<readonly string[]>([]);

  const proposal = useMemo(() => {
    if (prompt.trim().length === 0) {
      return null;
    }

    return proposeArchitectureDiagramPatchesFromText(prompt, props.model);
  }, [prompt, props.model]);

  if (!props.canEdit) {
    return null;
  }

  return (
    <details className="rounded-md border border-neutral-200 p-3 dark:border-neutral-800" data-testid="architecture-diagram-nl-patch-disclosure">
      <summary className={cn("cursor-pointer font-medium", OPERATOR_TYPOGRAPHY.body)}>
        {ARCHITECTURE_DIAGRAM_NL_PATCH_DISCLOSURE_SUMMARY}
      </summary>
      <div className="mt-3 space-y-2">
        <label className={cn("block", OPERATOR_TYPOGRAPHY.helper)} htmlFor="architecture-diagram-nl-patch-prompt">
          {ARCHITECTURE_DIAGRAM_NL_PATCH_PROMPT_LABEL}
        </label>
        <textarea
          id="architecture-diagram-nl-patch-prompt"
          className="min-h-[4.5rem] w-full rounded-md border border-neutral-300 bg-white p-2 text-sm dark:border-neutral-700 dark:bg-neutral-950"
          value={prompt}
          onChange={(event) => {
            setPrompt(event.target.value);
            setPreviewPatches([]);
            setPreviewWarnings([]);
          }}
        />
        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={prompt.trim().length === 0}
          onClick={() => {
            if (proposal === null) {
              return;
            }

            setPreviewPatches(proposal.patches);
            setPreviewWarnings(proposal.warnings);
          }}
        >
          Preview patches
        </Button>
        {previewWarnings.map((warning) => (
          <p key={warning} className={cn("m-0 text-amber-800 dark:text-amber-200", OPERATOR_TYPOGRAPHY.helper)} role="status">
            {warning}
          </p>
        ))}
        {previewPatches.length > 0 ? (
          <ul className="m-0 list-disc pl-5" data-testid="architecture-diagram-nl-patch-preview">
            {previewPatches.map((patch) => (
              <li key={`${patch.kind}-${"id" in patch ? patch.id : "edge"}`} className={OPERATOR_TYPOGRAPHY.helper}>
                {patch.kind}
                {"id" in patch ? ` (${patch.id})` : ""}
              </li>
            ))}
          </ul>
        ) : null}
        <div className="flex flex-wrap gap-2">
          <Button
            type="button"
            variant="default"
            size="sm"
            disabled={previewPatches.length === 0}
            data-testid="architecture-diagram-nl-patch-accept"
            onClick={() => {
              props.onAcceptPatches(previewPatches);
              setPrompt("");
              setPreviewPatches([]);
              setPreviewWarnings([]);
            }}
          >
            {ARCHITECTURE_DIAGRAM_NL_PATCH_ACCEPT_ACTION}
          </Button>
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={() => {
              setPreviewPatches([]);
              setPreviewWarnings([]);
            }}
          >
            {ARCHITECTURE_DIAGRAM_NL_PATCH_DISCARD_ACTION}
          </Button>
        </div>
      </div>
    </details>
  );
}