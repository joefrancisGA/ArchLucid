export function parseAlertTuningCandidateThresholds(raw: string): number[] {
  return raw
    .split(",")
    .map((part) => part.trim())
    .filter((part) => part.length > 0)
    .map(Number)
    .filter(Number.isFinite);
}
