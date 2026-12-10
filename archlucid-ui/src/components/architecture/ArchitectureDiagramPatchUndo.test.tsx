import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { expect, it, vi } from "vitest";

import { ArchitectureDiagramPanel } from "./ArchitectureDiagramPanel";
import {
  getActiveArchitectureDiagramVersion,
  readArchitectureDiagramCache,
} from "@/lib/architecture/architecture-diagram-storage";

vi.mock("@/components/architecture/ArchitectureDiagramViewer", () => ({
  ArchitectureDiagramViewer: ({ mermaidSource }: { mermaidSource: string }) => (
    <div data-testid="diagram-source">{mermaidSource}</div>
  ),
}));

it("protects raw Mermaid, discards an unaccepted preview, and restores exact hand edits after accepting a patch", async () => {
  const runId = "diagram-patch-undo";
  const raw = 'flowchart TB\n  %% keep this hand-edit comment\n  api["Claims API"]\n  analyst["Claims analyst"]\n';
  window.localStorage.clear();
  render(<ArchitectureDiagramPanel runId={runId} architectureName="Claims platform" canEdit
    userAssertions={{ architectureName: "Claims platform", architectureOverview: "Claims intake.",
      businessOutcome: "Faster triage.", peopleAndSystems: [{ label: "Claims owner", kind: "Human" }] }}
    sourceText={"## Systems and services\n- Claims API\n## Users and stakeholders\n- Claims analyst\n## Data flows\nClaims analyst -> Claims API"} />);

  const cache = () => readArchitectureDiagramCache(runId);
  const active = () => getActiveArchitectureDiagramVersion(cache());
  await screen.findByTestId("diagram-source");
  const generated = active()!;
  fireEvent.click(screen.getByRole("button", { name: "Edit diagram" }));
  fireEvent.change(screen.getByLabelText("Mermaid source"), { target: { value: raw } });
  fireEvent.click(screen.getByTestId("architecture-diagram-save-mermaid"));
  const handEdit = active()!;
  expect(handEdit.mermaidSource).toBe(raw);
  await screen.findByTestId("architecture-diagram-inferred-locked");
  expect(screen.queryByText("Describe a change")).not.toBeInTheDocument();

  const openHistory = () => {
    fireEvent.click(screen.getByRole("button", { name: "Edit diagram" }));
    if (!(screen.getByTestId("architecture-diagram-version-history") as HTMLDetailsElement).open) {
      fireEvent.click(screen.getByText("Diagram versions saved on this device"));
    }
  };
  openHistory();
  fireEvent.click(screen.getByRole("button", { name: new RegExp("^" + generated.label) }));
  await waitFor(() => expect(active()?.versionId).toBe(generated.versionId));

  fireEvent.click(await screen.findByText("Describe a change"));
  const prompt = screen.getByTestId("architecture-diagram-nl-patch-disclosure").querySelector("textarea")!;
  fireEvent.change(prompt, { target: { value: "connect Claims API to Claims analyst" } });
  fireEvent.click(screen.getByRole("button", { name: "Preview patches" }));
  expect(screen.getByTestId("architecture-diagram-nl-patch-preview")).toHaveTextContent("add-edge");
  expect(cache()?.versions).toHaveLength(2);
  expect(active()?.versionId).toBe(generated.versionId);
  fireEvent.click(screen.getByRole("button", { name: "Discard" }));
  expect(screen.queryByTestId("architecture-diagram-nl-patch-preview")).not.toBeInTheDocument();
  expect(cache()?.versions).toHaveLength(2);

  fireEvent.click(screen.getByRole("button", { name: "Preview patches" }));
  fireEvent.click(screen.getByRole("button", { name: "Accept patch" }));
  expect(cache()?.versions).toHaveLength(3);
  expect(active()?.label).toBe("Described diagram change");
  expect(active()?.mermaidSource).not.toBe(raw);
  expect(active()?.mermaidSource).toMatch(
    /system_claims_api (?:-\.->|-->)\|[^|]*\| user_claims_analyst\b/,
  );
  expect(active()?.mermaidSource).toMatch(/system_claims_api\[.*?submitted[\s\S]*?\]:::inferredNode/);

  openHistory();
  fireEvent.click(screen.getByRole("button", { name: /^Edited diagram/ }));
  await waitFor(() => expect(active()?.versionId).toBe(handEdit.versionId));
  expect(active()?.mermaidSource).toBe(raw);
  expect(cache()?.versions).toHaveLength(3);
});
