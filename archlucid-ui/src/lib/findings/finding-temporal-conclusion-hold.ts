export function normalizeTemporalConclusionHold(raw: unknown): "unknown" | "incompatible" | null {
  if (raw === undefined || raw === null) return null;
  return raw === "incompatible" ? "incompatible" : "unknown";
}

export function describeTemporalConclusionHold(raw: unknown): string | null {
  const hold = normalizeTemporalConclusionHold(raw);
  if (hold === null) return null;
  return hold === "incompatible"
    ? "The evidence does not support a common time window."
    : "The available evidence does not establish when the required conditions were true.";
}
