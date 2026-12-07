"use client";
import { cn } from "@/lib/utils";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

import { Check, Copy } from "lucide-react";
import { useCallback, useState } from "react";

import { Button } from "@/components/ui/button";
import { HELP_CLIPBOARD_COPY_ERROR, type HelpClipboardCopyStatus } from "@/lib/help/help-clipboard-copy";
import { showError } from "@/lib/toast";

export type HelpMarkdownCodeBlockProps = {
  readonly code: string;
  readonly language?: string;
};

/** Fenced code block for in-app help with horizontal scroll and copy. */
export function HelpMarkdownCodeBlock(props: HelpMarkdownCodeBlockProps): React.JSX.Element {
  const [copyStatus, setCopyStatus] = useState<HelpClipboardCopyStatus>("idle");

  const handleCopy = useCallback(async () => {
    try {
      await navigator.clipboard.writeText(props.code);
      setCopyStatus("success");
      window.setTimeout(() => setCopyStatus("idle"), 2000);
    } catch {
      setCopyStatus("error");
      showError("Help code block", HELP_CLIPBOARD_COPY_ERROR);
      window.setTimeout(() => setCopyStatus("idle"), 4000);
    }
  }, [props.code]);

  const copyStatusMessage =
    copyStatus === "success"
      ? "Code copied to clipboard."
      : copyStatus === "error"
        ? HELP_CLIPBOARD_COPY_ERROR
        : "";

  return (
    <div className="relative my-4">
      <Button
        type="button"
        variant="outline"
        size="sm"
        className="absolute right-2 top-2 h-7 gap-1 px-2 text-neutral-600 dark:text-neutral-300"
        onClick={() => {
          void handleCopy();
        }}
        aria-label={copyStatus === "success" ? "Copied" : "Copy code"}
        data-testid="help-markdown-code-block-copy"
      >
        {copyStatus === "success" ? <Check className="h-3.5 w-3.5" aria-hidden /> : <Copy className="h-3.5 w-3.5" aria-hidden />}
        {copyStatus === "success" ? "Copied" : "Copy"}
      </Button>
      <p className="sr-only" aria-live="polite" data-testid="help-markdown-code-block-copy-status">
        {copyStatusMessage}
      </p>
      <pre
        className={cn("max-w-full overflow-x-auto rounded-md border border-neutral-200 bg-neutral-50 p-3 pr-16 leading-relaxed dark:border-neutral-700 dark:bg-neutral-900/80", OPERATOR_TYPOGRAPHY.body,
        )}
      >
        <code className="font-mono text-neutral-900 dark:text-neutral-100">{props.code}</code>
      </pre>
      {props.language !== undefined && props.language.length > 0 ? (
        <span className="sr-only">{`Language: ${props.language}`}</span>
      ) : null}
    </div>
  );
}
