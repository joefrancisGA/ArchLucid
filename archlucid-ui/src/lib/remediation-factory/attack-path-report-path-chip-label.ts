import {
  PATH_INSPECT_LONG_PATH_ID_OVERFLOW_LINE,
  shouldShowPathInspectLongPathIdHonesty,
} from "@/lib/product-line/path-inspect-long-path-id-honesty-copy";

function attackPathReportPathChipCodePoints(value: string): readonly string[] {
  return Array.from(value);
}

export function formatAttackPathReportPathChipLabel(pathId: string): string {
  const trimmed = pathId.trim();
  const codePoints = attackPathReportPathChipCodePoints(trimmed);

  if (codePoints.length <= 28) {
    return trimmed;
  }

  // String.slice counts UTF-16 units, so a supplementary character on the cut becomes a lone surrogate.
  const prefix = codePoints.slice(0, 10).join("");
  const suffix = codePoints.slice(-10).join("");

  return `${prefix}…${suffix}`;
}

export function attackPathReportPathChipOverflowLine(pathIds: ReadonlyArray<string>): string | null {
  if (!pathIds.some((pathId) => shouldShowPathInspectLongPathIdHonesty(pathId))) {
    return null;
  }

  return PATH_INSPECT_LONG_PATH_ID_OVERFLOW_LINE;
}