import { describe, expect, it } from "vitest";
import { buildEvidenceBasisFields, deriveRunTrustEvidenceReadinessFromCard } from "./run-trust-evidence-readiness";
import type { RunTrustEvidenceCard } from "@/types/authority";

const available = { title: "Evidence", status: "Available" };
const completeCard: RunTrustEvidenceCard = {
  executionMode: available,
  goldenManifest: available,
  auditTrail: available,
  agentTraces: available,
  artifactBundlePointer: available,
  traceabilityExport: available,
  aiExplainability: available,
  links: [],
};

describe("trust evidence proof classification", () => {
  it("recognizes persisted Real mode independently of generic availability status", () => {
    const input = { structuralExecutionMode: "Real" };
    expect(buildEvidenceBasisFields(completeCard, false, input)[0].status).toBe("Real-mode verified");
    expect(deriveRunTrustEvidenceReadinessFromCard(completeCard, false, input).verdict).toBe("complete");
    expect(deriveRunTrustEvidenceReadinessFromCard({ ...completeCard, auditTrail: undefined }, false, input).verdict).toBe("gaps");
  });

  it("keeps the rehearsal caveat in buyer copy and does not treat simulator proof as available live evidence", () => {
    const input = { structuralExecutionMode: "Simulator" };
    const field = buildEvidenceBasisFields(completeCard, true, input)[0];
    expect(field.status).toBe("Rule-based analysis only");
    expect(field.detail).toMatch(/rehearsal/i);
    expect(deriveRunTrustEvidenceReadinessFromCard(completeCard, true, input).verdict).toBe("gaps");
    expect(deriveRunTrustEvidenceReadinessFromCard(completeCard, true).verdict).toBe("gaps");
  });
});
