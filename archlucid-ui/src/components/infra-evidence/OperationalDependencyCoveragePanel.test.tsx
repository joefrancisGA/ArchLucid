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
    expect(screen.getByText(/Scoped absence: not established/)).toBeInTheDocument();
    expect(screen.getByText(/No relationship was observed\. That does not establish absence\./)).toBeInTheDocument();
    expect(screen.getByText(/record relationship-45/)).toBeInTheDocument();
    expect(apiGet.mock.calls[0][0]).toBe(endpoint);
    expect(apiGet.mock.calls[1][0]).toContain(`${endpoint}?serviceId=graph%3Aorders&environment=production`);
    fireEvent.click(screen.getByRole("button", { name: "Show dependency diagram" }));
    expect(screen.getByText(/DNS: unknown/)).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Download coverage report" }));
    expect(download).toHaveBeenCalledWith("operational-dependency-coverage.md", response.assessment.reportMarkdown, "text/markdown;charset=utf-8");
  });

  it.each(["architecture", "inventory"] as const)("keeps the optional continuity projection in the %s diagram and download", async (source) => {
    const diagramMermaid = response.assessment.diagramMermaid + '\n    subgraph fnd119_scope["Modeled operational continuity (not observed)"]\n'
      + '      fnd119_n0["Orders: new-modeled-outage"]\n    end\n';
    const reportMarkdown = response.assessment.reportMarkdown + "\n\n# Operational continuity preview\nOrders: new-modeled-outage.";
    apiGet.mockResolvedValueOnce({ targets: response.targets })
      .mockResolvedValueOnce({ ...response, assessment: { ...response.assessment, diagramMermaid, reportMarkdown } });
    render(<OperationalDependencyCoveragePanel source={source} sourceId="record" />);
    fireEvent.click(screen.getByRole("button", { name: "Load dependency coverage" }));
    fireEvent.change(await screen.findByLabelText("Service or component"), { target: { value: "graph:orders" } });
    fireEvent.change(screen.getByLabelText("Environment"), { target: { value: "production" } });
    fireEvent.click(screen.getByRole("button", { name: "Assess coverage" }));
    await waitFor(() => expect(screen.getByText("Unknown", { exact: true })).toBeInTheDocument());
    fireEvent.click(screen.getByRole("button", { name: "Show dependency diagram" }));
    expect(screen.getByText(/Modeled operational continuity \(not observed\)/)).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Download coverage report" }));
    expect(download).toHaveBeenCalledWith("operational-dependency-coverage.md", reportMarkdown, "text/markdown;charset=utf-8");
  });

  it("requests only the selected read-only public-access scenario and does not show safe when the route is unknown", async () => {
    const id = "arm:/subscriptions/sub/resourcegroups/rg/providers/microsoft.storage/storageaccounts/orders";
    apiGet.mockResolvedValueOnce({ targets: [...response.targets, { id, label: "Orders data", kind: "Data" }] })
      .mockResolvedValueOnce({ ...response, publicAccessSimulation: {
        targetLabel: "Orders data", recordedPublicAccess: "enabled", baselineEvidence: { snapshotId: "snap-1", recordId: "row-1" },
        limitations: ["dependency-coverage-incomplete", "one-or-more-client-routes-unknown"],
        clients: [{ clientId: "app-1", clientLabel: "Orders client", pathClassification: "unknown", modeledAvailabilityAfter: "unknown" }],
      } });
    render(<OperationalDependencyCoveragePanel source="inventory" sourceId="record" />);
    fireEvent.click(screen.getByRole("button", { name: "Load dependency coverage" }));
    fireEvent.change(await screen.findByLabelText("Service or component"), { target: { value: "graph:orders" } });
    fireEvent.change(screen.getByLabelText("Environment"), { target: { value: "production" } });
    fireEvent.change(screen.getByLabelText("Optional read-only simulation"), { target: { value: id } });
    fireEvent.click(screen.getByRole("button", { name: "Assess coverage" }));
    expect(await screen.findByRole("heading", { name: "Simulate disabling public access to Orders data" })).toBeInTheDocument();
    expect(screen.getByText(/Client route unknown.*modeled availability after change: unknown/)).toBeInTheDocument();
    expect(screen.getByText(/No cloud configuration changed/)).toBeInTheDocument();
    expect(screen.getByText(/Setting evidence snap-1 \/ row-1/)).toBeInTheDocument();
    expect(new URL(apiGet.mock.calls[1][0], "https://operator.invalid").searchParams.get("disablePublicAccessOn")).toBe(id);
  });
  it("shows separate DNS, public access, and combined outcomes for the selected association", async () => {
    const store = "arm:/subscriptions/sub/resourcegroups/rg/providers/microsoft.storage/storageaccounts/orders";
    const link = { id: "a".repeat(64), label: "privatelink.blob → shared-vnet", zoneId: "zone-1", networkId: "vnet-1",
      evidence: { snapshotId: "snap-1", recordId: "association-1" } };
    const retained = "verified-route-retained-in-model";
    apiGet.mockResolvedValueOnce({ targets: [...response.targets, { id: store, label: "Orders data", kind: "Data" }], privateDnsLinks: [link] })
      .mockResolvedValueOnce({ ...response, privateDnsLinkSimulation: {
        status: "modeled", link, publicAccessTargetId: store, limitations: ["route-model-not-service-continuity"],
        clients: [{ clientId: "app-1", clientLabel: "Orders client", datastoreId: store, datastoreLabel: "Orders data",
          verifiedRoutes: ["uses-selected-dns-link", "verified-public-route"], dnsChange: retained, publicAccessChange: retained,
          combinedChange: "all-evidenced-routes-lost-in-model", evidence: [] }],
      } });
    render(<OperationalDependencyCoveragePanel source="inventory" sourceId="record" />);
    fireEvent.click(screen.getByRole("button", { name: "Load dependency coverage" }));
    fireEvent.change(await screen.findByLabelText("Service or component"), { target: { value: "graph:orders" } });
    fireEvent.change(screen.getByLabelText("Environment"), { target: { value: "production" } });
    fireEvent.change(screen.getByLabelText("Optional private DNS change"), { target: { value: link.id } });
    expect(screen.getByText("Selected DNS zone zone-1 on network vnet-1")).toBeInTheDocument();
    fireEvent.change(screen.getByLabelText("Optional read-only simulation"), { target: { value: store } });
    fireEvent.click(screen.getByRole("button", { name: "Assess coverage" }));
    expect(await screen.findByRole("heading", { name: `Preview removing ${link.label}` })).toBeInTheDocument();
    expect(screen.getByRole("columnheader", { name: "DNS link removed" })).toBeInTheDocument();
    expect(screen.getByRole("columnheader", { name: "Public access disabled" })).toBeInTheDocument();
    expect(screen.getByRole("columnheader", { name: "Both changes" })).toBeInTheDocument();
    expect(screen.getAllByText("A verified route remains in the model")).toHaveLength(2);
    expect(screen.getByText("All verified routes lost in the model")).toBeInTheDocument();
    expect(screen.getByText(/does not establish resolver behavior or overall service continuity/)).toBeInTheDocument();
    const params = new URL(apiGet.mock.calls[1][0], "https://operator.invalid").searchParams;
    expect(params.get("removePrivateDnsLink")).toBe(link.id);
    expect(params.get("disablePublicAccessOn")).toBe(store);
  });

  it("distinguishes catalog load failure from empty targets honesty", async () => {
    apiGet.mockRejectedValueOnce(new Error("denied"));
    render(<OperationalDependencyCoveragePanel source="architecture" sourceId="record" />);
    fireEvent.click(screen.getByRole("button", { name: "Load dependency coverage" }));
    expect(await screen.findByTestId("operational-dependency-coverage-unavailable-not-load-failure")).toBeInTheDocument();
  });

  it("distinguishes empty targets from transport failure", async () => {
    apiGet.mockResolvedValueOnce({ targets: [] });
    render(<OperationalDependencyCoveragePanel source="architecture" sourceId="record" />);
    fireEvent.click(screen.getByRole("button", { name: "Load dependency coverage" }));
    expect(await screen.findByTestId("operational-dependency-coverage-empty-targets-not-load-failure")).toBeInTheDocument();
  });

  it("distinguishes missing assessment from transport failure", async () => {
    apiGet.mockResolvedValueOnce({ targets: response.targets }).mockResolvedValueOnce({ assessment: null });
    render(<OperationalDependencyCoveragePanel source="architecture" sourceId="record" />);
    fireEvent.click(screen.getByRole("button", { name: "Load dependency coverage" }));
    fireEvent.change(await screen.findByLabelText("Service or component"), { target: { value: "graph:orders" } });
    fireEvent.change(screen.getByLabelText("Environment"), { target: { value: "production" } });
    fireEvent.click(screen.getByRole("button", { name: "Assess coverage" }));
    expect(await screen.findByTestId("operational-dependency-coverage-assessment-missing-not-load-failure")).toBeInTheDocument();
    expect(screen.queryByTestId("operational-dependency-coverage-unavailable-not-load-failure")).not.toBeInTheDocument();
  });

  it("names empty report export when assessment lacks markdown", async () => {
    const noReport = { ...response, assessment: { ...response.assessment, reportMarkdown: null } };
    apiGet.mockResolvedValueOnce({ targets: response.targets }).mockResolvedValueOnce(noReport);
    render(<OperationalDependencyCoveragePanel source="architecture" sourceId="record" />);
    fireEvent.click(screen.getByRole("button", { name: "Load dependency coverage" }));
    fireEvent.change(await screen.findByLabelText("Service or component"), { target: { value: "graph:orders" } });
    fireEvent.change(screen.getByLabelText("Environment"), { target: { value: "production" } });
    fireEvent.click(screen.getByRole("button", { name: "Assess coverage" }));
    expect(await screen.findByTestId("operational-dependency-coverage-report-export-empty-not-load-failure")).toBeInTheDocument();
  });
});
