"use client";

import { Check, Copy } from "lucide-react";
import { useCallback, useState } from "react";

import { Button } from "@/components/ui/button";
import { HELP_CLIPBOARD_COPY_ERROR, type HelpClipboardCopyStatus } from "@/lib/help/help-clipboard-copy";
import { showError } from "@/lib/toast";
import { cn } from "@/lib/utils";

export type HelpMarkdownInlineCodeProps = {
  readonly code: string;
};

/** Inline command snippet with one-click copy for help runbooks. */
export function HelpMarkdownInlineCode(props: HelpMarkdownInlineCodeProps): React.JSX.Element {
  const [copyStatus, setCopyStatus] = useState<HelpClipboardCopyStatus>("idle");

  const handleCopy = useCallback(async () => {
    try {
      await navigator.clipboard.writeText(props.code);
      setCopyStatus("success");
      window.setTimeout(() => setCopyStatus("idle"), 2000);
    } catch {
      setCopyStatus("error");
      showError("Help inline code", HELP_CLIPBOARD_COPY_ERROR);
      window.setTimeout(() => setCopyStatus("idle"), 4000);
    }
  }, [props.code]);

  const copyStatusMessage =
    copyStatus === "success"
      ? "Snippet copied to clipboard."
      : copyStatus === "error"
        ? HELP_CLIPBOARD_COPY_ERROR
        : "";

  return (
    <span className="group relative inline-flex max-w-full items-center gap-1 align-bottom">
      <code
        className={cn(
          "inline-block max-w-full overflow-x-auto whitespace-nowrap rounded bg-neutral-100 px-1 py-0.5 font-mono text-[0.9em] text-neutral-900 dark:bg-neutral-800 dark:text-neutral-100",
        )}
      >
        {props.code}
      </code>
      <Button
        type="button"
        variant="outline"
        size="sm"
        className="h-6 gap-1 px-1.5 opacity-0 transition-opacity group-hover:opacity-100 group-focus-within:opacity-100"
        onClick={() => {
          void handleCopy();
        }}
        aria-label={copyStatus === "success" ? `Copied ${props.code}` : `Copy ${props.code}`}
        data-testid="help-markdown-inline-code-copy"
      >
        {copyStatus === "success" ? <Check className="h-3 w-3" aria-hidden /> : <Copy className="h-3 w-3" aria-hidden />}
        <span className="sr-only">{copyStatus === "success" ? "Copied" : "Copy"}</span>
      </Button>
      <span className="sr-only" aria-live="polite" data-testid="help-markdown-inline-code-copy-status">
        {copyStatusMessage}
      </span>
    </span>
  );
}
