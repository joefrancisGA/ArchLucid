/** No snapshot id selected yet — not a failed assessment read. */
export const PUBLIC_IP_ASSESSMENT_AWAITING_SNAPSHOT_LINE =
  "Enter a stored snapshot id and load the assessment. No public IP rows are shown until a snapshot is selected — that is not a failed assessment read." as const;

/** Assessment API failure — distinct from zero public IPs on a successful read. */
export const PUBLIC_IP_ASSESSMENT_LOAD_FAILURE_NOT_EMPTY_CAPTURE_LINE =
  "This message is a failed assessment read for the selected snapshot — not proof that the environment has no public IPs." as const;

/** Successful read with zero recorded public IPs. */
export const PUBLIC_IP_ASSESSMENT_ZERO_RECORDED_NOT_LOAD_FAILURE_LINE =
  "No public IP entries were returned for this capture. That is not the same as a failed assessment load." as const;