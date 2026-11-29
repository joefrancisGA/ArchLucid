export const SECURENOW_TIME_TO_VALUE_NOT_SLA_LINE =
  "Suggested order only — not a timed SLA or usage score." as const;

export const SECURENOW_TIME_TO_VALUE_NEEDS_COLLECTION_LEAD =
  "SecureNow value starts after a successful Reader capture on this scope. Finish collection before findings or path deltas." as const;

export const SECURENOW_TIME_TO_VALUE_NEEDS_SECOND_CAPTURE_LEAD =
  "One capture is on record. Run a second capture before path-id added, removed, and unchanged lists mean anything." as const;

export const SECURENOW_TIME_TO_VALUE_EXPLORE_STORED_PATHS_LEAD =
  "Stored paths exist on this scope. Open ranked paths to inspect the first stored rank — not a maturity score or usage KPI." as const;

export const SECURENOW_ACCELERATOR_INDEX_FIXTURE_UNTIL_CAPTURE_LINE =
  "Specialty walks stay synthetic fixtures until Reader capture succeeds on this workspace." as const;
