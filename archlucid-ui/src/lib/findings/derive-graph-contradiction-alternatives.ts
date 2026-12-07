import type { ChecklistCoverageItem } from "@/lib/findings/findings-snapshot-insight-density";

/** Advisory diagram annotation text per conflict; never a topology edge. */
export function deriveGraphContradictionAlternatives(
  checklistCoverage: readonly ChecklistCoverageItem[],
): readonly string[] {
  const alternatives = checklistCoverage.flatMap((row) =>
    row.contradiction === undefined
      ? []
      : [[...new Set(row.contradiction.observations.map((item) => item.value))].sort().join(" / ")],
  );

  return [...new Set(alternatives)].slice(0, 10);
}