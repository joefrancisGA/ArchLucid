import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { OperationalDependencyCoveragePanel } from "./OperationalDependencyCoveragePanel";

const { apiGet, download } = vi.hoisted(() => ({ apiGet: vi.fn(), download: vi.fn() }));
vi.mock("@/lib/api-client", () => ({ apiGet }));
vi.mock("@/lib/graph-view-model-export", () => ({ downloadBrowserTextFile: download }));
vi.mock("next/dynamic", () => ({ default: () => ({ source }: { source: string }) => <pre>{source}</pre> }));

const response = {
  targets: [{ id: "graph:orders", label: "Orders", kind: "BusinessService" }],
  assessment: {
    serviceId: "graph:orders", serviceLabel: "Orders", environment: "production",
    fromUtc: "2026-11-24T00:00:00Z", toUtc: "2026-11-27T23:59:59Z",
    classes: [{ dependencyClass: "DnsConfiguration", status: "unknown", canAssertScopedAbsence: false,
      reasons: ["no-relationship-was-observed-not-proof-of-absence"], readOnlyVerification: "Read the resolver configuration." }],
    relationships: [{ dependentLabel: "Orders", dependencyLabel: "Private endpoint", status: "verified", evidence: {
      snapshotId: "captured-123", recordId: "relationship-45", nativeRelationship: "privateEndpointTarget", provenance: "ObservedFact",
    } }],
    sources: [{ snapshotId: "captured-123", source: "AzureInventory", version: "v1", recordedUtc: "2026-11-25T00:00:00Z" }],
    diagramMermaid: "flowchart TD\n  n0 --> n1[\"DNS: unknown\"]",
    reportMarkdown: "# Coverage\nDNS: unknown. Scoped absence: not established.",
  },
};

describe("OperationalDependencyCoveragePanel", () => {
  beforeEach(() => { apiGet.mockReset(); download.mockReset(); });
  afterEach(cleanup);

  it.each([
    ["architecture", "/v1/runs/record/operational-dependency-coverage"],
    ["inventory", "/v1/infra-evidence/snapshots/record/operational-dependency-coverage"],
  ] as const)("preserves evidence, unknown status, diagram and export on the %s route", async (source, endpoint) => {
    apiGet.mockResolvedValueOnce({ targets: response.targets }).mockResolvedValueOnce(response);
    render(<OperationalDependencyCoveragePanel source={source} sourceId="record" />);
    expect(apiGet).not.toHaveBeenCalled();
    fireEvent.click(screen.getByRole("button", { name: "Load dependency coverage" }));
    fireEvent.change(await screen.findByLabelText("Service or component"), { target: { value: "graph:orders" } });
    fireEvent.change(screen.getByLabelText("Environment"), { target: { value: "production" } });
    fireEvent.click(screen.getByRole("button", { name: "Assess coverage" }));
    await waitFor(() => expect(screen.getByText("Unknown", { exact: true })).toBeInTheDocument());
    expect(screen.getByText(/No relationship was observed\. That does not establish absence\./)).toBeInTheDocument();
    expect(screen.getByText(/record relationship-45/)).toBeInTheDocument();
    expect(apiGet.mock.calls[0][0]).toBe(endpoint);
    expect(apiGet.mock.calls[1][0]).toContain(`${endpoint}?serviceId=graph%3Aorders&environment=production`);
    fireEvent.click(screen.getByRole("button", { name: "Show dependency diagram" }));
    expect(screen.getByText(/DNS: unknown/)).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Download coverage report" }));
    expect(download).toHaveBeenCalledWith("operational-dependency-coverage.md", response.assessment.reportMarkdown, "text/markdown;charset=utf-8");
  });
});
