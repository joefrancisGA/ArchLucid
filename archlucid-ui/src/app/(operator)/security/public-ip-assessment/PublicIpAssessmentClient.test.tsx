import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { axe, toHaveNoViolations } from "jest-axe";
import type { ReactNode } from "react";
import { beforeEach, expect, it, vi } from "vitest";

import { ApiRequestError } from "@/lib/api-request-error";

import { PublicIpAssessmentClient } from "./PublicIpAssessmentClient";
import type { PublicIpAssessment, PublicIpAssessmentItem } from "./public-ip-assessment-api";

const { fetchAssessment, fetchDiagram, downloadDiagram, context } = vi.hoisted(() => ({
  fetchAssessment: vi.fn(),
  fetchDiagram: vi.fn(),
  downloadDiagram: vi.fn(),
  context: { productLine: "security", projectId: "pilot-a" },
}));
vi.mock("@/lib/api/downloads-blob-trigger-scoped-proxy", () => ({
  downloadScopedProxyFileGet: downloadDiagram,
}));

vi.mock("./public-ip-assessment-api", async (importOriginal) => ({
  ...(await importOriginal<typeof import("./public-ip-assessment-api")>()),
  fetchPublicIpAssessment: fetchAssessment,
  fetchFreeArchitectureDiagram: fetchDiagram,
}));
vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: context.productLine }),
}));
vi.mock("@/hooks/use-operator-scope-query-key", () => ({
  useOperatorScopeQueryKey: () => ({ tenantId: "tenant", workspaceId: "workspace", projectId: context.projectId }),
}));
vi.mock("next/dynamic", () => ({
  default: () => function Viewer({ mermaidSource }: { mermaidSource: string }) {
    return <pre aria-label="Diagram source">{mermaidSource}</pre>;
  },
}));

expect.extend(toHaveNoViolations);

const SNAPSHOT = "0ac0aa42-69dc-4d01-851d-7f26b1eac7f2";
const ROW = "bce746ab-8293-49ce-9a86-2d97e8b85969";
const PIP = "/subscriptions/s/providers/Microsoft.Network/publicIPAddresses/";
const NIC = "/subscriptions/s/providers/Microsoft.Network/networkInterfaces/recorded";
const ATTACHED: PublicIpAssessmentItem = {
  publicIpResourceId: PIP + "attached",
  ipAddress: "192.0.2.1",
  attachmentStatus: "attached",
  attachedResourceId: NIC,
  intendedReachability: "restrictiveControlPresent",
  evidence: [
    { resourceRowId: ROW, kind: "publicNetworkAccessDisabled", provenance: "ObservedFact" },
    { resourceRowId: ROW, kind: "inboundDenyRulePresent", provenance: "ObservedFact" },
  ],
};
const UNKNOWN: PublicIpAssessmentItem = {
  publicIpResourceId: PIP + "unknown",
  ipAddress: null,
  attachmentStatus: "unknown",
  attachedResourceId: null,
  intendedReachability: "insufficientEvidence",
  evidence: [],
};

function response(overrides: Partial<PublicIpAssessment> = {}): PublicIpAssessment {
  return {
    snapshotId: SNAPSHOT,
    capturedUtc: "2026-11-27T12:30:00Z",
    captureStatus: "Partial",
    hasCaptureGaps: true,
    observedReachability: "notAssessed",
    page: 1,
    pageSize: 50,
    totalCount: 2,
    hasMore: false,
    items: [ATTACHED, UNKNOWN],
    ...overrides,
  };
}

function preview(initialSnapshotId = SNAPSHOT) {
  return <PublicIpAssessmentClient initialSnapshotId={initialSnapshotId} />;
}

beforeEach(() => {
  fetchAssessment.mockReset();
  fetchDiagram.mockReset();
  downloadDiagram.mockReset();
  context.productLine = "security";
  context.projectId = "pilot-a";
});

it("keeps evidence available without showing or fetching a disabled diagram", async () => {
  fetchAssessment.mockResolvedValue(response());
  render(preview());

  const table = await screen.findByRole("table", { name: "Public IPs recorded in the inventory" });
  expect(within(table).getByText("192.0.2.1")).toBeInTheDocument();
  fireEvent.click(within(table).getByText("Evidence references (2)"));
  expect(within(table).getAllByText(ROW)).toHaveLength(2);
  expect(screen.queryByRole("button", { name: /(?:view|download) recorded architecture/i })).not.toBeInTheDocument();
  expect(fetchDiagram).not.toHaveBeenCalled();
  expect(downloadDiagram).not.toHaveBeenCalled();
});

it("lists recorded restrictive controls when intended reachability cites storage configuration", async () => {
  fetchAssessment.mockResolvedValue(response());
  render(preview());

  const table = await screen.findByRole("table", { name: "Public IPs recorded in the inventory" });
  expect(within(table).getByText("Recorded public network access disabled")).toBeInTheDocument();
  expect(within(table).getByText("Recorded inbound deny rule")).toBeInTheDocument();
});

it("downloads only the assessed snapshot's full diagram when that preview is enabled", async () => {
  fetchAssessment.mockResolvedValue(response());
  downloadDiagram.mockResolvedValue(undefined);
  const { rerender } = render(preview());
  await screen.findByRole("table");
  expect(screen.queryByRole("button", { name: /download recorded architecture/i })).not.toBeInTheDocument();
  rerender(<PublicIpAssessmentClient initialSnapshotId={SNAPSHOT} diagramEnabled />);
  fireEvent.click(await screen.findByRole("button", { name: /download recorded architecture/i }));
  await waitFor(() => expect(downloadDiagram).toHaveBeenCalledWith(
    `/api/proxy/v1/securenow/free/architecture-diagram/${SNAPSHOT}`,
    expect.objectContaining({ expectedContentTypePrefixes: ["text/x-mermaid"] }),
  ));
});

it("uses distinct React keys for the viewer and download for one snapshot", async () => {
  fetchAssessment.mockResolvedValue(response());
  const consoleError = vi.spyOn(console, "error");
  try {
    render(<PublicIpAssessmentClient initialSnapshotId={SNAPSHOT} diagramEnabled />);

    expect(await screen.findByRole("button", { name: "View recorded architecture" })).toBeVisible();
    expect(screen.getByRole("button", { name: "Download recorded architecture" })).toBeVisible();

    const duplicateKeys = consoleError.mock.calls.filter(([message]) =>
      typeof message === "string" && message.includes("Encountered two children with the same key"));
    expect(duplicateKeys).toEqual([]);
  } finally {
    consoleError.mockRestore();
  }
});

it("collapses the snapshot form after a preloaded URL load and surfaces the primary IP in the summary", async () => {
  fetchAssessment.mockResolvedValue(response({ totalCount: 1, items: [ATTACHED], hasMore: false }));
  render(preview());

  await screen.findByRole("button", { name: "Change snapshot" });
  expect(screen.queryByRole("button", { name: "Load assessment" })).not.toBeInTheDocument();
  const summary = screen.getByRole("region", { name: "Assessment summary" });
  expect(summary).toHaveTextContent(
    "Address 192.0.2.1 has a recorded inbound deny rule in inventory; live reachability was not tested.",
  );
});

it("leads with the recorded count and separates capture gaps from untested reachability", async () => {
  fetchAssessment.mockResolvedValue(response({ totalCount: 51, hasMore: true }));
  render(<PublicIpAssessmentClient initialSnapshotId={SNAPSHOT} diagramEnabled />);

  const heading = await screen.findByRole("heading", { name: "51 public IPs recorded" });
  const diagramButton = screen.getByRole("button", { name: /View .*architecture/ });
  expect(heading.compareDocumentPosition(diagramButton) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  const summary = screen.getByRole("region", { name: "Assessment summary" });
  expect(summary).toHaveTextContent("Configuration assessed from an incomplete inventory.");
  expect(summary).toHaveTextContent("Live reachability was not tested.");

  const denyRule = within(screen.getByRole("table")).getByText(
    "This assessment does not show whether the rule applies to the traffic or takes precedence.",
  );
  expect(denyRule).toBeVisible();
  expect(denyRule.closest("details")).toBeNull();
});

it("keeps public IP evidence and the full read-only diagram tied to the selected snapshot", async () => {
  const diagram = "flowchart LR\n  PIP --> NIC";
  fetchAssessment.mockResolvedValue(response());
  fetchDiagram.mockResolvedValue(diagram);
  render(<PublicIpAssessmentClient initialSnapshotId="" diagramEnabled />);

  fireEvent.change(screen.getByRole("textbox", { name: "Snapshot ID" }), { target: { value: SNAPSHOT } });
  fireEvent.click(screen.getByRole("button", { name: "Load assessment" }));

  const table = await screen.findByRole("table", { name: "Public IPs recorded in the inventory" });
  expect(within(table).getByText("192.0.2.1")).toBeInTheDocument();
  fireEvent.click(within(table).getByText("Evidence references (2)"));
  expect(within(table).getAllByText(ROW)).toHaveLength(2);
  expect(fetchAssessment).toHaveBeenCalledExactlyOnceWith(SNAPSHOT, 1, expect.any(AbortSignal));
  expect(fetchDiagram).not.toHaveBeenCalled();

  fireEvent.click(screen.getByRole("button", { name: "View recorded architecture" }));
  const view = screen.getByRole("region", { name: "Recorded architecture" });
  expect(await within(view).findByLabelText("Diagram source")).toHaveTextContent("PIP --> NIC");
  expect(view).toHaveTextContent("Live reachability was not tested");
  expect(view).toHaveTextContent("This snapshot has capture gaps");
  expect(fetchDiagram).toHaveBeenCalledExactlyOnceWith(SNAPSHOT, expect.any(AbortSignal));
  expect(within(table).getAllByText(ROW)).toHaveLength(2);
  expect(screen.queryByRole("button", { name: /remediat|apply fix/i })).not.toBeInTheDocument();
});

it("shows IPv4, recorded restrictions, capture gaps, and row citations without a live connectivity claim", async () => {
  fetchAssessment.mockResolvedValue(response());
  const { container } = render(preview(), { wrapper: ({ children }: { children: ReactNode }) => <main>{children}</main> });

  const table = await screen.findByRole("table", { name: "Public IPs recorded in the inventory" });
  const rows = within(table).getAllByRole("row");
  expect(rows[1]).toHaveTextContent("192.0.2.1");
  expect(rows[1]).toHaveTextContent("Attachment recorded");
  expect(within(rows[1]!).getByText("recorded")).toBeInTheDocument();
  expect(rows[1]).toHaveTextContent("Recorded public network access disabled");
  expect(rows[1]).toHaveTextContent("Recorded inbound deny rule");
  fireEvent.click(within(rows[1]!).getByText("Technical justification"));
  expect(rows[1]).toHaveTextContent("whether that rule matches this IP's traffic or takes precedence");
  expect(rows[1]).toHaveTextContent("Observed reachability remains not assessed");
  expect(rows[2]).toHaveTextContent("Address unavailable");
  expect(rows[2]).toHaveTextContent("Attachment unknown");
  expect(rows[2]).toHaveTextContent("Insufficient evidence");
  expect(screen.getByText("Live reachability was not tested.")).toBeVisible();
  expect(screen.getByText(/No traffic was sent to these addresses/)).toBeVisible();
  expect(screen.getByText(/This assessment may omit addresses/)).toBeInTheDocument();
  expect(container.querySelector("time")).toHaveAttribute("datetime", "2026-11-27T12:30:00.000Z");
  fireEvent.click(within(rows[1]!).getByText("Evidence references (2)"));
  expect(within(rows[1]!).getByText(NIC)).toBeInTheDocument();
  expect(within(rows[1]!).getAllByText(ROW)).toHaveLength(2);
  expect(within(rows[1]!).queryByRole("link")).not.toBeInTheDocument();
  const summaryRegion = screen.getByRole("region", { name: "Assessment summary" });
  fireEvent.click(within(summaryRegion).getByText("Snapshot reference"));
  expect(within(summaryRegion).getByText(SNAPSHOT)).toBeInTheDocument();
  expect(await axe(container)).toHaveNoViolations();
});

it("describes no recorded attachment without claiming the resource is detached", async () => {
  fetchAssessment.mockResolvedValue(response({
    capturedUtc: null,
    items: [{
      ...UNKNOWN,
      ipAddress: "2001:db8::1",
      attachmentStatus: "noAttachmentObserved",
      intendedReachability: "noAttachmentInEvidence",
    }],
    totalCount: 1,
  }));
  render(preview());

  expect(await screen.findByText("2001:db8::1")).toBeInTheDocument();
  expect(screen.getByText("No attachment recorded in this capture")).toBeInTheDocument();
  expect(screen.getByText("Captured time was not stored.")).toBeInTheDocument();
  expect(screen.queryByText(/detached|unreachable/i)).not.toBeInTheDocument();
});

it("loads only valid IDs and drops a manually selected result when the project changes", async () => {
  fetchAssessment.mockResolvedValue(response());
  const { rerender } = render(preview(""));
  const field = screen.getByRole("textbox", { name: "Snapshot ID" });
  const load = screen.getByRole("button", { name: "Load assessment" });

  fireEvent.change(field, { target: { value: "../wrong-path" } });
  expect(load).toBeDisabled();
  expect(field).toHaveAttribute("aria-invalid", "true");
  expect(fetchAssessment).not.toHaveBeenCalled();

  fireEvent.change(field, { target: { value: SNAPSHOT } });
  fireEvent.click(load);
  expect(await screen.findByText("192.0.2.1")).toBeInTheDocument();
  expect(fetchAssessment).toHaveBeenCalledWith(SNAPSHOT, 1, expect.any(AbortSignal));

  context.projectId = "pilot-b";
  rerender(preview(""));
  expect(screen.queryByText("192.0.2.1")).not.toBeInTheDocument();
  expect(screen.getByRole("textbox", { name: "Snapshot ID" })).toHaveValue("");
  expect(fetchAssessment).toHaveBeenCalledTimes(1);
});

it("aborts an in-flight read when the product changes and does not render its result", async () => {
  fetchAssessment.mockReturnValue(new Promise(() => {}));
  const { rerender } = render(preview());
  await waitFor(() => expect(fetchAssessment).toHaveBeenCalledTimes(1));
  const signal = fetchAssessment.mock.calls[0]?.[2] as AbortSignal;

  context.productLine = "architecture";
  rerender(preview());

  expect(signal.aborted).toBe(true);
  expect(screen.queryByTestId("securenow-free-public-ip-assessment")).not.toBeInTheDocument();
});

it("requests the next page, honors hasMore, and allows going back", async () => {
  const firstPage = Array.from({ length: 50 }, (_, index) => ({
    ...ATTACHED,
    ipAddress: `192.0.2.${index + 1}`,
    publicIpResourceId: PIP + index,
  }));
  fetchAssessment.mockImplementation((_snapshot: string, page: number) => Promise.resolve(page === 1
    ? response({ hasMore: true, totalCount: 51, items: firstPage })
    : response({ page: 2, totalCount: 51, items: [UNKNOWN] })));
  render(preview());

  expect(await screen.findByText("Page 1 · 1–50 of 51 recorded")).toBeInTheDocument();
  expect(screen.getByRole("button", { name: "Previous page" })).toBeDisabled();
  fireEvent.click(screen.getByRole("button", { name: "Next page" }));
  expect(await screen.findByText("Page 2 · 51–51 of 51 recorded")).toBeInTheDocument();
  expect(screen.queryByText("192.0.2.1")).not.toBeInTheDocument();
  expect(screen.getByRole("button", { name: "Next page" })).toBeDisabled();
  expect(fetchAssessment).toHaveBeenCalledWith(SNAPSHOT, 2, expect.any(AbortSignal));
  fireEvent.click(screen.getByRole("button", { name: "Previous page" }));
  expect(await screen.findByText("Page 1 · 1–50 of 51 recorded")).toBeInTheDocument();
});

it.each([
  [404, /unavailable in the current scope/i],
  [403, /don’t have access/i],
  [409, /couldn’t verify the snapshot evidence/i],
])("shows a safe, distinct failure state for %s without rendering an empty result", async (httpStatus, message) => {
  fetchAssessment.mockRejectedValue(new ApiRequestError("raw upstream diagnostic", {
    httpStatus, correlationId: null, problem: null,
  }));
  render(preview());

  expect(await screen.findByRole("alert")).toHaveTextContent(message);
  expect(screen.queryByText("raw upstream diagnostic")).not.toBeInTheDocument();
  expect(screen.queryByText("No public IP addresses recorded")).not.toBeInTheDocument();
});

it("removes previously loaded evidence when the same snapshot is no longer granted", async () => {
  fetchAssessment
    .mockResolvedValueOnce(response())
    .mockRejectedValueOnce(new ApiRequestError("Not Found", {
      httpStatus: 404, correlationId: null, problem: null,
    }));
  render(preview());

  expect(await screen.findByText("192.0.2.1")).toBeInTheDocument();
  fireEvent.click(screen.getByRole("button", { name: "Change snapshot" }));
  fireEvent.click(screen.getByRole("button", { name: "Load assessment" }));
  expect(await screen.findByRole("alert")).toHaveTextContent(/unavailable in the current scope/i);
  expect(screen.queryByRole("table")).not.toBeInTheDocument();
});

it("labels zero rows as inventory absence and still shows capture uncertainty", async () => {
  fetchAssessment.mockResolvedValue(response({ totalCount: 0, items: [] }));
  render(preview());

  expect(await screen.findByText("No public IP addresses recorded")).toBeInTheDocument();
  expect(screen.getByText(/This does not establish that the environment has none/)).toBeInTheDocument();
  expect(screen.getByText(/This assessment may omit addresses/)).toBeInTheDocument();
  expect(screen.getByRole("button", { name: "Next page" })).toBeDisabled();
});


it("aborts the diagram and closes its view when the participant changes project", async () => {
  fetchAssessment.mockResolvedValue(response());
  fetchDiagram.mockReturnValue(new Promise(() => {}));
  const { rerender } = render(<PublicIpAssessmentClient initialSnapshotId={SNAPSHOT} diagramEnabled />);
  fireEvent.click(await screen.findByRole("button", { name: "View recorded architecture" }));
  await waitFor(() => expect(fetchDiagram).toHaveBeenCalledTimes(1));
  const signal = fetchDiagram.mock.calls[0]![1] as AbortSignal;
  context.projectId = "pilot-b";
  rerender(<PublicIpAssessmentClient initialSnapshotId={SNAPSHOT} diagramEnabled />);
  await screen.findByRole("button", { name: "View recorded architecture" });
  expect(signal.aborted).toBe(true);
  expect(screen.queryByRole("button", { name: "Hide recorded architecture" })).not.toBeInTheDocument();
  expect(fetchDiagram).toHaveBeenCalledTimes(1);
});

it.each([
  { name: "complete empty", gaps: false, items: [], expected: "No public IPs recorded in this capture" },
  { name: "incomplete empty", gaps: true, items: [], expected: "No public IPs recorded in this capture" },
  { name: "recorded attachment", gaps: false, items: [ATTACHED], expected: "1 public IP recorded" },
])("distinguishes $name in the first result summary without claiming live exposure", async ({ gaps, items, expected }) => {
  fetchAssessment.mockResolvedValue(response({
    captureStatus: gaps ? "Partial" : "Succeeded", hasCaptureGaps: gaps, totalCount: items.length, items,
  }));
  render(preview());
  const results = await screen.findByRole("region", { name: "Assessment results" });
  const summary = within(results).getByRole("region", { name: "Assessment summary" });
  expect(within(summary).getByRole("heading", { name: expected })).toBeVisible();
  expect(summary).toHaveTextContent(gaps
    ? "Configuration assessed from an incomplete inventory."
    : "Configuration assessed from the recorded inventory.");
  expect(summary).toHaveTextContent("Live reachability was not tested.");
  if (items.length) {
    expect(within(results).getByText("Attachment recorded")).toBeVisible();
  } else {
    expect(results).toHaveTextContent("This does not establish that the environment has none");
  }
});
