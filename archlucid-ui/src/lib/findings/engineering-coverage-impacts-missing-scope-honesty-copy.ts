/** Deep-link shell without case/run/snapshot pins cannot load authoritative impacts. */
export const ENGINEERING_COVERAGE_IMPACTS_MISSING_SCOPE_NOT_EMPTY_LINE =
  "Engineering coverage impacts stay authoritative on the API. Without case, run, and snapshot pins in the URL, this shell cannot load impact rows — that is not an empty impact set." as const;