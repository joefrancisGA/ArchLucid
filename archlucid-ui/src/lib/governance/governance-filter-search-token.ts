const GOVERNANCE_FILTER_INVISIBLE_FORMAT_CHARS = /[\u200B-\u200D\u2060\uFEFF]/gu;

export function normalizeGovernanceFilterSearchToken(raw: string): string {
  return raw.replace(GOVERNANCE_FILTER_INVISIBLE_FORMAT_CHARS, "").trim();
}