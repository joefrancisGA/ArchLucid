/** RankOpenFindingsAsync lists status Open for the workspace. It does not take a snapshot id. */
export const REMEDIATION_FACTORY_FINDINGS_AUDIENCE_LINE =
  "These are SecureNow findings with open status in this workspace. Recurred findings are counted as open and are not listed here." as const;

export function remediationFactoryPriorityQueueFocusLine(count: number): string {
  const noun = count === 1 ? "finding" : "findings";

  return `Priority queue: ${count} ${noun} with open status in this workspace. Step focus is on the selected path below.`;
}
