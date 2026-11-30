/** Assess query returned without an assessment — selection or evidence gap, not a transport failure. */
export const OPERATIONAL_DEPENDENCY_COVERAGE_ASSESSMENT_MISSING_NOT_LOAD_FAILURE_LINE =
  "The request succeeded but did not return an assessment for that service, environment, and window. That is a scoped evidence gap — not proof the API failed." as const;