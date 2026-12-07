"use client";

import { useCallback, useState } from "react";

import { Button } from "@/components/ui/button";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { HELP_CLIPBOARD_COPY_ERROR, type HelpClipboardCopyStatus } from "@/lib/help/help-clipboard-copy";
import { showError } from "@/lib/toast";
import { cn } from "@/lib/utils";

type HelpCopyableValueProps = {
  readonly label: string;
  readonly value: string;
  readonly testId?: string;
};

export function HelpCopyableValue(props: HelpCopyableValueProps): React.ReactElement {
  const [copyStatus, setCopyStatus] = useState<HelpClipboardCopyStatus>("idle");
  const value = props.value.trim();
  const hasValue = value.length > 0;

  const copy = useCallback(async () => {
    if (!hasValue) {
      return;
    }

    try {
      await navigator.clipboard.writeText(value);
      setCopyStatus("success");
      window.setTimeout(() => setCopyStatus("idle"), 2000);
    } catch {
      setCopyStatus("error");
      showError(props.label, HELP_CLIPBOARD_COPY_ERROR);
      window.setTimeout(() => setCopyStatus("idle"), 4000);
    }
  }, [hasValue, props.label, value]);

  const copyStatusMessage =
    copyStatus === "success"
      ? `${props.label} copied to clipboard.`
      : copyStatus === "error"
        ? HELP_CLIPBOARD_COPY_ERROR
        : "";

  return (
    <div className="space-y-1" data-testid={props.testId}>
      <p className={cn("m-0 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.label)}>{props.label}</p>
      <div className="flex flex-wrap items-start gap-2">
        <code
          className={cn(
            "min-w-0 flex-1 break-all rounded-md border border-neutral-200 bg-neutral-50 px-2 py-1.5 dark:border-neutral-800 dark:bg-neutral-950",
            OPERATOR_TYPOGRAPHY.micro,
          )}
        >
          {hasValue ? value : " — "}
        </code>
        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={!hasValue}
          aria-label={hasValue ? `Copy ${props.label}` : `Copy ${props.label} unavailable`}
          data-testid={props.testId ? `${props.testId}-copy` : undefined}
          onClick={() => void copy()}
        >
          {copyStatus === "success" ? "Copied" : "Copy"}
        </Button>
      </div>
      <p className="sr-only" aria-live="polite" data-testid={props.testId ? `${props.testId}-copy-status` : undefined}>
        {copyStatusMessage}
      </p>
    </div>
  );
}
