export const HELP_CLIPBOARD_COPY_ERROR =
  "Copy to clipboard failed. Select the text and copy manually." as const;

export type HelpClipboardCopyStatus = "idle" | "success" | "error";