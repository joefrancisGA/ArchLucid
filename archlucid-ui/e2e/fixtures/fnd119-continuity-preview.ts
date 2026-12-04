import type { components } from "@/lib/openapi-schemas";

type CoverageResponse = components["schemas"]["OperationalDependencyCoverageResponse"];

export const FND119_TARGET = { id: "graph:fnd119-orders", label: "FND119 orders", kind: "BusinessService" } as const;
export const FND119_FROM = "2026-11-24T00:00:00Z";
export const FND119_MATCHING_TO = "2026-11-27T23:59:59.999Z";
export const FND119_DIFFERENT_TO = "2026-11-28T23:59:59.999Z";
export const FND119_SCENARIO_LABEL = "Modeled operational continuity (not observed)";
export const FND119_MODELED_OUTCOME = "FND119 orders: new-modeled-outage";
export const FND119_BASELINE_DIAGRAM_LABEL = "DNS: unknown";

type Workbench = {
  source: "ArchitectureGraph" | "AzureInventory";
  pin: string;
  action: "IdentityGrant" | "SharedNetworkDependency";
};

/** Synthetic API projections only. The mounted HTTP fixture separately verifies signed-receipt selection. */
export function fnd119AssessmentFixture(workbench: Workbench, toUtc: string) {
  const withScenario = toUtc === FND119_MATCHING_TO;
  const recordId = workbench.action === "IdentityGrant" ? "fixture-identity-grant" : "fixture-network-attachment";
  const proof = `signed-continuity:sha256:${"b".repeat(64)}`;
  const baselineDiagram = `flowchart TD\n  n0["FND119 orders"] -. coverage .-> n1["${FND119_BASELINE_DIAGRAM_LABEL}"]\n`;
  const baselineReport = [
    "# Operational dependency coverage",
    `Observation window: ${FND119_FROM} to ${toUtc}`,
    "DNS: unknown. Scoped absence: not established.",
    `Evidence: ${workbench.pin} / ${recordId}`,
    "",
  ].join("\n");

  const diagramMermaid = withScenario ? baselineDiagram + [
    "",
    `    subgraph fnd119_scope["${FND119_SCENARIO_LABEL}"]`,
    `    fnd119_n0["${workbench.action}"]`,
    `    fnd119_n0 --> fnd119_n1["${FND119_MODELED_OUTCOME}"]`,
    "    end",
    "",
  ].join("\n") : baselineDiagram;
  const reportMarkdown = withScenario ? baselineReport + [
    "",
    "---",
    "",
    "# Operational continuity preview",
    "Counterfactual model only. No changes to customer resources and no observed outage or approval.",
    `## ${workbench.action}`,
    "- FND119 orders: available → unavailable (new-modeled-outage).",
    `- Evidence: ${proof}/node/0`,
    "- Limitation: recovery-time-not-modeled",
    "",
  ].join("\n") : baselineReport;

  return {
    targets: [FND119_TARGET],
    targetsTruncated: false,
    assessment: {
      schemaVersion: 1,
      serviceId: FND119_TARGET.id,
      serviceLabel: FND119_TARGET.label,
      environment: "staging",
      fromUtc: FND119_FROM,
      toUtc,
      classes: [{
        dependencyClass: "DnsConfiguration",
        status: "unknown",
        canAssertScopedAbsence: false,
        reasons: ["no-relationship-was-observed-not-proof-of-absence"],
        readOnlyVerification: "Read the resolver configuration.",
        checks: [],
      }],
      sources: [{ source: workbench.source, snapshotId: workbench.pin, version: "1", recordedUtc: "2026-11-25T00:00:00Z" }],
      relationships: [{
        dependentId: FND119_TARGET.id,
        dependentLabel: FND119_TARGET.label,
        dependencyId: "fixture-prerequisite",
        dependencyLabel: "Recorded prerequisite",
        dependencyClass: workbench.action === "IdentityGrant" ? "Identity" : "NetworkAttachment",
        status: "verified",
        reason: "recorded-observation-not-class-completeness",
        evidence: {
          snapshotId: workbench.pin,
          recordId,
          nativeRelationship: workbench.action === "IdentityGrant" ? "USES_IDENTITY" : "appServiceToSubnet",
          provenance: "ObservedFact",
          sourceRule: null,
        },
      }],
      relationshipsTruncated: false,
      diagramMermaid,
      reportMarkdown,
    },
  } satisfies CoverageResponse;
}
