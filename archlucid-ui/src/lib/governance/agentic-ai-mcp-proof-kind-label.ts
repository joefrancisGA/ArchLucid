export function agenticAiMcpProofKindLabel(proofKind: string): string {
  const normalized = proofKind.trim();

  if (normalized === "SecureNowPath")
    return "SecureNow path";

  if (normalized === "GoldenManifest")
    return "GPI manifest";

  return normalized;
}