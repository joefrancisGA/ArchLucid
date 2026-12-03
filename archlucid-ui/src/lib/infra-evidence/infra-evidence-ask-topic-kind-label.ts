const INFRA_EVIDENCE_ASK_TOPIC_KIND_LABELS: Record<string, string> = {
  SubscriptionChange: "Subscription change",
  Drift: "Inventory drift",
  DiagramGap: "Diagram gap",
  PatternCoverage: "Pattern coverage",
  ArchitectureAsOfDate: "Architecture as of date",
  AuditControlEvidence: "Audit control evidence",
  ResourceOverview: "Resource overview",
  InventoryChange: "Inventory change",
};

export function formatInfraEvidenceAskTopicKindLabel(topicKind: string): string {
  const trimmed = topicKind.trim();

  if (trimmed.length === 0) {
    return topicKind.length === 0 ? "Topic was not stored." : "Topic was stored empty.";
  }

  const mapped = INFRA_EVIDENCE_ASK_TOPIC_KIND_LABELS[trimmed];

  if (mapped != null) {
    return mapped;
  }


  return `Topic code ${trimmed} has no reviewer label.`;
}
