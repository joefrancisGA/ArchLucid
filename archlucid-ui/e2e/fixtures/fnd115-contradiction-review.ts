import { FIXTURE_PROJECT_ID } from "./ids";
import { fixtureRunDetail } from "./run-detail";

export const FND115_RUN_ID = "f0011500-0000-4000-8000-000000000001";
export const FND115_FINDING_ID = "fnd115-storage-contradiction";
export const FND115_CASE_ID = "f0011500-0000-4000-8000-000000000002";
export const FND115_IMPACTS_PATH = `/v1/internal/engineering/coverage-gaps/${FND115_CASE_ID}/impacts`;

export function fixtureFnd115ContradictionRun() {
  const detail = fixtureRunDetail();
  return {
    ...detail,
    run: {
      ...detail.run,
      runId: FND115_RUN_ID,
      scopeProjectId: FIXTURE_PROJECT_ID,
      description: "FND-115 evidence review",
    },
    analysisCoverage: {
      ...detail.analysisCoverage,
      reasonCodes: ["unresolved_evidence_conflict"],
    },
    findingsSnapshot: {
      checklistCoverage: [{
        findingId: FND115_FINDING_ID,
        findingType: "EvidenceContradiction",
        policyRuleId: "unresolved-evidence-contradiction",
        rationale: "Two scoped receipts disagree about Azure Storage exposure.",
        properties: {
          "evidenceContradiction.review.v1": JSON.stringify({
            schemaVersion: 1,
            observations: [
              { value: "true", source: "inventory-capture", evidenceReference: "inventory-receipt-a", provenance: "ObservedFact" },
              { value: "false", source: "control-plane-read", evidenceReference: "control-plane-receipt-b", provenance: "ObservedFact" },
            ],
            nextStep: "Ask an authorized reviewer to compare both scoped receipts.",
          }),
        },
      }],
    },
  };
}
