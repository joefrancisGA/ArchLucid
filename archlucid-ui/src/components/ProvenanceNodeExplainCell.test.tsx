import { act, fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { ProvenanceNodeExplainCell } from "./ProvenanceNodeExplainCell";
import type { ProvenanceNodeExplanationFetchResult } from "@/lib/fetch-provenance-node-explanation";

const { requestExplanation } = vi.hoisted(() => ({ requestExplanation: vi.fn() }));

vi.mock("@/lib/fetch-provenance-node-explanation", () => ({
  fetchProvenanceNodeExplanationViaProxy: requestExplanation,
}));

function explainNode() {
  fireEvent.click(screen.getByRole("button", { name: "Explain node" }));
}

describe("ProvenanceNodeExplainCell", () => {
  beforeEach(() => requestExplanation.mockReset());

  it("coalesces another click for the same node while the explanation is pending", async () => {
    const pending = Promise.withResolvers<ProvenanceNodeExplanationFetchResult>();
    requestExplanation
      .mockReturnValueOnce(pending.promise)
      .mockResolvedValue({ message: "Retry result", aggregateProxyHref: null });
    render(<ProvenanceNodeExplainCell runId="review-a" nodeId="node-a" />);

    const button = screen.getByRole("button", { name: "Explain node" });
    fireEvent.click(button);
    fireEvent.click(button);
    expect(requestExplanation).toHaveBeenCalledTimes(1);
    expect(button).toBeDisabled();
    expect(screen.getByText("Requesting explanation…")).toBeVisible();

    await act(async () => {
      pending.resolve({ message: "First result", aggregateProxyHref: null });
    });
    expect(screen.getByText("First result")).toBeVisible();
    expect(button).toBeEnabled();

    fireEvent.click(button);
    expect(await screen.findByText("Retry result")).toBeVisible();
    expect(requestExplanation).toHaveBeenCalledTimes(2);
  });

  it("keeps a late response for the previous node from replacing the new node's result", async () => {
    let finishOldRequest!: (result: ProvenanceNodeExplanationFetchResult) => void;
    requestExplanation.mockImplementationOnce(() => new Promise((resolve) => {
      finishOldRequest = resolve;
    }));
    requestExplanation.mockResolvedValueOnce({
      message: "Node B result",
      aggregateProxyHref: "/api/proxy/review-a/provenance",
    });

    const { rerender } = render(<ProvenanceNodeExplainCell runId="review-a" nodeId="node-a" />);
    explainNode();
    rerender(<ProvenanceNodeExplainCell runId="review-a" nodeId="node-b" />);
    explainNode();
    expect(await screen.findByText("Node B result")).toBeVisible();

    await act(async () => {
      finishOldRequest({ message: "Node A result", aggregateProxyHref: null });
    });

    expect(requestExplanation.mock.calls).toEqual([["review-a", "node-a"], ["review-a", "node-b"]]);
    expect(screen.getByText("Node B result")).toBeVisible();
    expect(screen.queryByText("Node A result")).not.toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Open review-level summary" }))
      .toHaveAttribute("href", "/api/proxy/review-a/provenance");
  });

  it("clears a finished explanation when the review changes with the same node ID", async () => {
    requestExplanation.mockResolvedValueOnce({
      message: "Review A result",
      aggregateProxyHref: "/api/proxy/review-a/provenance",
    });

    const { rerender } = render(<ProvenanceNodeExplainCell runId="review-a" nodeId="shared-node" />);
    explainNode();
    expect(await screen.findByText("Review A result")).toBeVisible();
    expect(screen.getByRole("link", { name: "Open review-level summary" })).toBeInTheDocument();

    rerender(<ProvenanceNodeExplainCell runId="review-b" nodeId="shared-node" />);

    expect(screen.queryByText("Review A result")).not.toBeInTheDocument();
    expect(screen.queryByRole("link", { name: "Open review-level summary" })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Explain node" })).toBeEnabled();
  });
});
