import { graphemePrefix, graphemeSuffix } from "@/lib/unicode-text-boundaries";

export function truncateMiddle(text: string, maxLength: number): string {
  const trimmed = text.trim();

  if (trimmed.length <= maxLength) {
    return trimmed;
  }

  if (maxLength < 4) {
    return `${graphemePrefix(trimmed, maxLength)}…`;
  }

  const headLength = Math.ceil((maxLength - 1) / 2);
  const tailLength = Math.floor((maxLength - 1) / 2);

  return `${graphemePrefix(trimmed, headLength)}…${graphemeSuffix(trimmed, tailLength)}`;
}
