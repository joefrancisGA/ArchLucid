/** Which click-time audit export block may name capture, seal, or finalize. */
export type RunScopedAuditExportClickBlockKind = "none" | "unsealed" | "finalize" | "other";

/** Role, permission, and career-posture blocks keep their own copy. */
export function runScopedAuditExportClickNamesPrerequisite(
  kind: RunScopedAuditExportClickBlockKind,
): boolean {
  return kind === "unsealed" || kind === "finalize";
}
