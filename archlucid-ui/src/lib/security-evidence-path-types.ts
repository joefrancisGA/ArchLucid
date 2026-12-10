export type SecurityEvidencePathHop = {
  hopOrdinal: number | null;
  fromNodeLabel: string;
  toNodeLabel: string;
  edgeType: string;
  provenanceKind: string;
  hopConfidenceBand: string;
  inferenceSource: string | null;
  evidenceReference: string;
  cloudResourceId: string | null;
};

export const SECURITY_EVIDENCE_PATH_NODE_NAME_NOT_STORED = "Node name was not stored." as const;

export const SECURITY_EVIDENCE_PATH_NODE_NAME_STORED_EMPTY = "Node name was stored empty." as const;

export const SECURITY_EVIDENCE_PATH_RELATIONSHIP_TYPE_NOT_STORED =
  "Relationship type was not stored." as const;

export const SECURITY_EVIDENCE_PATH_HOP_ORDER_NOT_STORED = "Hop order was not stored." as const;

export const SECURITY_EVIDENCE_PATH_HOP_EVIDENCE_NOT_STORED = "Hop evidence was not stored." as const;

export const SECURITY_EVIDENCE_PATH_PATTERN_NOT_STORED = "Pattern was not stored." as const;

export const SECURITY_EVIDENCE_PATH_WEAKEST_HOP_REASON_NOT_STORED = "Weakest-hop reason was not stored." as const;

export const SECURITY_EVIDENCE_PATH_BLAST_RADIUS_NOT_STORED = "Blast radius was not stored." as const;

export const SECURITY_EVIDENCE_PATH_BLAST_RADIUS_PROSE_NOT_STORED =
  "Blast radius prose was not stored." as const;

export const SECURITY_EVIDENCE_PATH_RECOMMENDED_CHANGE_NOT_STORED = "Recommended change was not stored." as const;

export const SECURITY_EVIDENCE_PATH_COMPUTED_UTC_NOT_STORED = "Computed time was not stored." as const;

function normalizeSecurityEvidencePathHopNodeDisplayName(name: string): string {
  const trimmed = name.trim();

  if (trimmed.length === 0) {
    return SECURITY_EVIDENCE_PATH_NODE_NAME_STORED_EMPTY;
  }

  if (
    trimmed === SECURITY_EVIDENCE_PATH_NODE_NAME_NOT_STORED
    || trimmed === "Node name was not stored"
  ) {
    return SECURITY_EVIDENCE_PATH_NODE_NAME_NOT_STORED;
  }

  if (
    trimmed === SECURITY_EVIDENCE_PATH_NODE_NAME_STORED_EMPTY
    || trimmed === "Node name was stored empty"
  ) {
    return SECURITY_EVIDENCE_PATH_NODE_NAME_STORED_EMPTY;
  }

  return trimmed;
}

export function securityEvidencePathHopNodeName(label: string): string {
  const trimmed = label.trim();

  if (trimmed.length === 0) {
    return SECURITY_EVIDENCE_PATH_NODE_NAME_STORED_EMPTY;
  }

  const lastSegment = trimmed.split("/").filter((segment) => segment.length > 0).at(-1);

  return normalizeSecurityEvidencePathHopNodeDisplayName(lastSegment ?? trimmed);
}

export function securityEvidencePathHopNodeIsInternetBoundary(nodeLabel: string): boolean {
  return securityEvidencePathHopNodeName(nodeLabel).toLowerCase() === "internet";
}

export type SecurityEvidencePathWeakestHop = {
  hopOrdinal: number | null;
  edgeType: string;
  hopConfidenceBand: string;
  provenanceKind: string;
  reason: string;
};

export type SecurityEvidencePathCutPoint = {
  cutPointId: string;
  cutKind: string;
  cutOrder: number | null;
  fromNodeLabel: string | null;
  toNodeLabel: string | null;
  edgeType: string | null;
  explanationSummary: string;
  suggestedPatternKey: string | null;
  operationalCostClass: string;
  pathsCollapsedCount: number | null;
  leverageScore: number | null;
  collapsedPathIds: ReadonlyArray<string>;
};

export type SecurityEvidencePathRoutingRow = {
  role: string;
  principalId: string | null;
  displayName: string | null;
  provenanceKind: string;
  sourceReference: string;
};

export type SecurityEvidencePathExplanationTemplate = {
  actor: string | null;
  identity: string | null;
  network: string | null;
  asset: string | null;
  weakControl: string | null;
  proposedChange: string | null;
  verify: string | null;
  architectSentence: string | null;
};

export type SecurityEvidencePathDetail = {
  pathId: string;
  snapshotId: string;
  pathKind: string;
  pathConfidenceBand: string;
  weakestHopOrdinal: number | null;
  weakestHopReason: string;
  hops: ReadonlyArray<SecurityEvidencePathHop>;
  weakestHop: SecurityEvidencePathWeakestHop | null;
  explanationTemplate: SecurityEvidencePathExplanationTemplate | null;
  relatedCutPoints: ReadonlyArray<SecurityEvidencePathCutPoint>;
  routing: ReadonlyArray<SecurityEvidencePathRoutingRow>;
  stateAwarePathAuthority: AttackerSecurityStatePathAuthority | null;
};

export type OperationalSecurityFindingMetadataRow = {
  metadataKey: string;
  metadataValue: string | null;
};

export type AttackerSecurityStatePathAuthority = {
  authorizesExecution: boolean;
  contractVersion: number | null;
  pathFeasibilityStatus: string;
  reasonCode: string;
  reportingGate: string;
  searchComplete: boolean;
  suppressAuthoritativeExposureClaims: boolean;
};

export type OperationalSecurityFindingDetail = {
  findingId: string;
  pathId: string | null;
  title: string | null;
  metadata: ReadonlyArray<OperationalSecurityFindingMetadataRow>;
  stateAwarePathAuthority: AttackerSecurityStatePathAuthority | null;
};

export type SecurityEvidencePathRankSummary = {
  pathId: string;
  snapshotId: string;
  rankOrder: number | null;
  ruleVersion: string;
  technicalExposureScore: number | null;
  privilegeDepthScore: number | null;
  blastRadiusScore: number | null;
  businessConsequenceScore: number | null;
  confidenceBandScore: number | null;
  compositeSortScore: number | null;
  explanationSummary: string;
  pathKind: string;
  pathConfidenceBand: string;
  computedUtc: string;
  aiAgentExposure?: boolean;
  aiRetrievalStoreWriteExposure?: boolean;
  aiEgressExposure?: boolean;
  aiDeclaredInfluenceExposure?: boolean;
  relatedCutPoints: ReadonlyArray<SecurityEvidencePathCutPoint>;
  stateAwarePathAuthority: AttackerSecurityStatePathAuthority | null;
};

export type SecurityEvidencePathRankedPage = {
  items: ReadonlyArray<SecurityEvidencePathRankSummary>;
  totalCount: number;
  page: number;
  pageSize: number;
  topCutPoints: ReadonlyArray<SecurityEvidencePathCutPoint>;
};

export type SecurityEvidencePathReportUnevaluatedGroup = {
  reasonCode: string;
  whyText: string;
  pathCount: number | null;
  pathIds: ReadonlyArray<string>;
  engineName: string | null;
  limitValue: number | null;
  pathsEmitted: number | null;
};

export type SecurityEvidencePathAttackPathReport = {
  analysisCoverage?: import("./analysis-coverage").AnalysisCoverage | null;
  snapshotId: string;
  vulnerableAttackPaths: ReadonlyArray<SecurityEvidencePathRankSummary>;
  unevaluatedGroups: ReadonlyArray<SecurityEvidencePathReportUnevaluatedGroup>;
};

export type SecurityEvidencePathRankDetail = {
  pathId: string;
  snapshotId: string;
  rankOrder: number | null;
  ruleVersion: string;
  technicalExposureScore: number | null;
  privilegeDepthScore: number | null;
  blastRadiusScore: number | null;
  businessConsequenceScore: number | null;
  confidenceBandScore: number | null;
  compositeSortScore: number | null;
  explanationSummary: string;
  breakdownJson: string;
  pathKind: string;
  pathConfidenceBand: string;
  dimensionProse: {
    technicalExposure: string;
    privilegeDepth: string;
    blastRadius: string;
    businessConsequence: string;
    confidenceBand: string;
    overall: string;
  };
  computedUtc: string;
  nextStoredPathRankContext: string;
  stateAwarePathAuthority: AttackerSecurityStatePathAuthority | null;
};

export type SecurityEvidencePathProposedRemediation = {
  recommendedChange: string;
  recommendedChangeSource: string;
  verificationQueries: ReadonlyArray<string>;
  preconditions: ReadonlyArray<string>;
  suggestedPatternKey: string | null;
};

export type SecurityEvidencePathExplanation = {
  explanationId: string;
  pathId: string;
  executiveSummary: string;
  businessImpactHypotheses: ReadonlyArray<string>;
  proposedRemediation: SecurityEvidencePathProposedRemediation;
  citedEvidenceRefs: ReadonlyArray<string>;
  provenanceKind: string;
  simulatorLabel: string | null;
  modelOutputRejection: string | null;
  createdUtc: string;
};

export type SecurityEvidencePathExplanationResult = {
  succeeded: boolean;
  errorMessage: string | null;
  explanation: SecurityEvidencePathExplanation | null;
};
