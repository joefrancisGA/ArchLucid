/** Whole path total for the unevaluated-group label. A stored 1.2 is not 1.2 paths. */
export function remediationFactoryWholePathCount(pathCount: number | null, linkedCount: number): number {
  if (pathCount === null || !Number.isFinite(pathCount)) {
    return linkedCount;
  }

  const whole = Math.max(0, Math.floor(pathCount));

  if (whole < linkedCount) {
    return linkedCount;
  }

  return whole;
}

export function formatRemediationFactoryAttackPathOverflowLine(remainingPathCount: number): string {
  // Math.floor(NaN) is NaN, and NaN <= 0 is false, so the sentence would read "NaN more".
  if (!Number.isFinite(remainingPathCount)) {
    return "";
  }

  const count = Math.max(0, Math.floor(remainingPathCount));

  if (count <= 0) {
    return "";
  }

  const noun = count === 1 ? "stored path" : "stored paths";
  const verb = count === 1 ? "is" : "are";

  // The omitted ids stay off this row. No table under the report lists them.
  return `and ${count} more ${noun} ${verb} not listed on this row.`;
}