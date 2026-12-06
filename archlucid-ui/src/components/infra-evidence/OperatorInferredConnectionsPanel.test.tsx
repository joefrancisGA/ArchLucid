import { act, fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { OperatorInferredConnectionsPanel } from "@/components/infra-evidence/OperatorInferredConnectionsPanel";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import * as operatorInferredConnectionApi from "@/lib/infra-evidence/operator-inferred-connection-api";
import type { OperatorInferredConnectionRow } from "@/lib/infra-evidence/operator-inferred-connection-types";

vi.mock("@/lib/infra-evidence/operator-inferred-connection-api", () => ({
  listOperatorInferredConnections: vi.fn(),
  confirmOperatorInferredConnection: vi.fn(),
  dismissOperatorInferredConnection: vi.fn(),
}));

const uploadRow: OperatorInferredConnectionRow = {
  connectionId: "22222222-2222-2222-2222-222222222222",
  snapshotId: "snapshot-1",
  status: "Proposed",
  source: "upload",
  ruleName: null,
  questionText: null,
  fromArmId: null,
  fromLabel: "api",
  fromCloudResourceId: null,
  toHost: "api.example.com",
  toCatalog: null,
  toArmId: null,
  toCloudResourceId: null,
  settingName: "ARCHLUCID_API_BASE_URL",
  sourceFileFormat: "dotenv",
  provenanceKind: "DeterministicInference",
  createdUtc: "2026-01-01T00:00:00Z",
  updatedUtc: "2026-01-01T00:00:00Z",
};

function apiLoadFailure(message: string): ApiLoadFailureState {
  return {
    message,
    problem: { title: "Server error", status: 500 },
    correlationId: "corr-test",
    httpStatus: 500,
    retryAfterSeconds: null,
  };
}

describe("OperatorInferredConnectionsPanel", () => {
  beforeEach(() => {
    vi.mocked(operatorInferredConnectionApi.listOperatorInferredConnections).mockReset();
    vi.mocked(operatorInferredConnectionApi.confirmOperatorInferredConnection).mockReset();
    vi.mocked(operatorInferredConnectionApi.dismissOperatorInferredConnection).mockReset();
    vi.mocked(operatorInferredConnectionApi.listOperatorInferredConnections).mockResolvedValue([uploadRow]);
  });

  it("disables confirm until a row is selected", async () => {
    render(<OperatorInferredConnectionsPanel snapshotId="snapshot-1" />);

    expect(await screen.findByTestId("operator-inferred-connections-confirm")).toBeDisabled();

    fireEvent.click(screen.getByLabelText("Select ARCHLUCID_API_BASE_URL"));

    expect(screen.getByTestId("operator-inferred-connections-confirm")).toBeEnabled();
  });

  it("does not carry a selected proposal into a different snapshot while its list loads", async () => {
    const list = vi.mocked(operatorInferredConnectionApi.listOperatorInferredConnections);
    let finishNew!: (rows: OperatorInferredConnectionRow[]) => void;
    list.mockImplementation((id) => id === "snapshot-1"
      ? Promise.resolve([uploadRow])
      : new Promise((resolve) => { finishNew = resolve; }));
    const { rerender } = render(<OperatorInferredConnectionsPanel snapshotId="snapshot-1" />);
    fireEvent.click(await screen.findByLabelText("Select ARCHLUCID_API_BASE_URL"));
    expect(screen.getByTestId("operator-inferred-connections-confirm")).toBeEnabled();

    rerender(<OperatorInferredConnectionsPanel snapshotId="snapshot-2" />);
    expect(screen.queryByLabelText("Select ARCHLUCID_API_BASE_URL")).not.toBeInTheDocument();
    expect(list).toHaveBeenLastCalledWith("snapshot-2");

    await act(async () => finishNew([{ ...uploadRow, snapshotId: "snapshot-2", settingName: "NEXT_BASE_URL" }]));
    expect(screen.getByLabelText("Select NEXT_BASE_URL")).not.toBeChecked();
    expect(screen.getByTestId("operator-inferred-connections-confirm")).toBeDisabled();
    expect(operatorInferredConnectionApi.confirmOperatorInferredConnection).not.toHaveBeenCalled();
  });

  it("ignores a superseded snapshot's response if it finishes last", async () => {
    const list = vi.mocked(operatorInferredConnectionApi.listOperatorInferredConnections);
    let finishOld!: (rows: OperatorInferredConnectionRow[]) => void;
    list.mockImplementation((id) => id === "snapshot-1"
      ? new Promise((resolve) => { finishOld = resolve; })
      : Promise.resolve([{ ...uploadRow, snapshotId: "snapshot-2", settingName: "NEXT_BASE_URL" }]));
    const { rerender } = render(<OperatorInferredConnectionsPanel snapshotId="snapshot-1" />);
    rerender(<OperatorInferredConnectionsPanel snapshotId="snapshot-2" />);
    expect(await screen.findByLabelText("Select NEXT_BASE_URL")).toBeInTheDocument();

    await act(async () => finishOld([uploadRow]));
    expect(screen.queryByLabelText("Select ARCHLUCID_API_BASE_URL")).not.toBeInTheDocument();
    expect(screen.getByLabelText("Select NEXT_BASE_URL")).toBeInTheDocument();
  });

  it("does not use ARM id as the host when toHost is missing", async () => {
    vi.mocked(operatorInferredConnectionApi.listOperatorInferredConnections).mockResolvedValue([
      {
        ...uploadRow,
        toHost: null,
        toCatalog: null,
        toArmId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm1",
      },
    ]);

    render(<OperatorInferredConnectionsPanel snapshotId="snapshot-1" />);

    expect(await screen.findByText(/Host name was not stored\. Resource id:/)).toBeInTheDocument();
  });

  it("labels missing destination metadata without inventing a host", async () => {
    vi.mocked(operatorInferredConnectionApi.listOperatorInferredConnections).mockResolvedValue([
      { ...uploadRow, fromLabel: null, fromArmId: null, toHost: null, toCatalog: "orders", settingName: null },
    ]);

    render(<OperatorInferredConnectionsPanel snapshotId="snapshot-1" />);

    expect(await screen.findByText("Starting resource was not stored")).toBeInTheDocument();
    expect(screen.getByText("Host name was not stored / orders")).toBeInTheDocument();
    expect(screen.getByText("Setting name was not stored")).toBeInTheDocument();
  });

  it("labels missing file format without using the source kind", async () => {
    vi.mocked(operatorInferredConnectionApi.listOperatorInferredConnections).mockResolvedValue([
      { ...uploadRow, sourceFileFormat: null, source: "upload" },
    ]);

    render(<OperatorInferredConnectionsPanel snapshotId="snapshot-1" />);

    expect(await screen.findByText("Source file format was not stored.")).toBeInTheDocument();
    expect(screen.queryByText("upload")).not.toBeInTheDocument();
  });

  it("shows the API message and api-problem recovery when list throws ApiLoadFailureState", async () => {
    vi.mocked(operatorInferredConnectionApi.listOperatorInferredConnections).mockRejectedValue(
      apiLoadFailure("Database Query Failed: table missing."),
    );

    render(<OperatorInferredConnectionsPanel snapshotId="snapshot-1" />);

    expect(await screen.findByTestId("operator-mutation-inline-error")).toHaveTextContent(
      "Database Query Failed: table missing.",
    );
    expect(screen.getByTestId("operator-error-recovery-what-failed")).toHaveTextContent(
      "ArchLucid could not complete this request.",
    );
    expect(screen.queryByText("The governance change did not save.")).not.toBeInTheDocument();
    expect(screen.getByTestId("operator-inferred-connections-retry")).toBeEnabled();
    expect(screen.queryByTestId("operator-inferred-connections-table")).not.toBeInTheDocument();
  });

  it("retries list after a load failure", async () => {
    vi.mocked(operatorInferredConnectionApi.listOperatorInferredConnections)
      .mockRejectedValueOnce(apiLoadFailure("Could not reach the inventory store."))
      .mockResolvedValueOnce([uploadRow]);

    render(<OperatorInferredConnectionsPanel snapshotId="snapshot-1" />);

    fireEvent.click(await screen.findByTestId("operator-inferred-connections-retry"));

    expect(await screen.findByTestId("operator-inferred-connections-table")).toBeInTheDocument();
    expect(screen.queryByTestId("operator-mutation-inline-error")).not.toBeInTheDocument();
    expect(operatorInferredConnectionApi.listOperatorInferredConnections).toHaveBeenCalledTimes(2);
  });

  it("keeps governance-mutation recovery when confirm throws ApiLoadFailureState", async () => {
    vi.mocked(operatorInferredConnectionApi.confirmOperatorInferredConnection).mockRejectedValue(
      apiLoadFailure("Confirm rejected: connection was dismissed."),
    );

    render(<OperatorInferredConnectionsPanel snapshotId="snapshot-1" />);

    fireEvent.click(await screen.findByLabelText("Select ARCHLUCID_API_BASE_URL"));
    fireEvent.click(screen.getByTestId("operator-inferred-connections-confirm"));

    expect(await screen.findByTestId("operator-mutation-inline-error")).toHaveTextContent(
      "Confirm rejected: connection was dismissed.",
    );
    expect(screen.getByTestId("operator-error-recovery-what-failed")).toHaveTextContent(
      "The governance change did not save.",
    );
    expect(screen.queryByTestId("operator-inferred-connections-retry")).not.toBeInTheDocument();
  });
});
