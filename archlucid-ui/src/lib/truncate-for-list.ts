import { graphemePrefix } from "@/lib/unicode-text-boundaries";

/** Single-line preview for dense tables (not for security redaction). */
export function truncateForList(text: string, maxChars: number): string {
  const t = text.trim();

  if (t.length <= maxChars) {
    return t;
  }

  return `${graphemePrefix(t, maxChars - 1).trimEnd()}…`;
}
