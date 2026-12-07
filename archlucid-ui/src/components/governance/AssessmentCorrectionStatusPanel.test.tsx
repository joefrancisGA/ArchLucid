import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { AssessmentCorrectionStatusPanel } from "./AssessmentCorrectionStatusPanel";

const controls = vi.hoisted(() => ({
  fetch: vi.fn(),
  scope: { tenantId: "t", workspaceId: "w", projectId: "p" },
}));

vi.mock("@/lib/historical-revalidation/assessment-correction-status-api", () => ({
  fetchAssessmentCorrectionStatus: controls.fetch,
  isAssessmentCorrectionGuid: (value: string) => /^[0-9a-f-]{36}$/i.test(value.trim()),
  isAssessmentCorrectionDescriptorSha256: (value: string) => /^[0-9a-f]{64}$/i.test(value.trim()),
}));

vi.mock("@/hooks/use-operator-scope-query-key", () => ({ useOperatorScopeQueryKey: () => controls.scope }));

describe("AssessmentCorrectionStatusPanel", () => {
  beforeEach(() => {
    controls.scope = { tenantId: "t", workspaceId: "w", projectId: "p" };
    controls.fetch.mockReset();
  });

  it("loads status on demand and offers a text export", async () => {
    controls.fetch.mockResolvedValue({
      originalAssessmentId: "11111111-1111-1111-1111-111111111111",
      authoritativeAssessmentId: null,
      state: "originalSealed",
      history: [],
    });

    render(<AssessmentCorrectionStatusPanel />);

    fireEvent.change(screen.getByLabelText("Original assessment ID"), {
      target: { value: "11111111-1111-1111-1111-111111111111" },
    });
    fireEvent.change(screen.getByLabelText("Original descriptor SHA-256"), {
      target: { value: "a".repeat(64) },
    });
    fireEvent.click(screen.getByRole("button", { name: "Load correction status" }));

    await screen.findByTestId("assessment-correction-status-result");
    expect(screen.getByText(/Original sealed assessment remains authoritative/)).toBeTruthy();
    expect(screen.getByRole("button", { name: "Download status export" })).toBeTruthy();
  });

  it("aborts an in-flight request when project scope changes", async () => {
    let respond: (value: unknown) => void = () => undefined;
    controls.fetch.mockImplementationOnce(() => new Promise((resolve) => { respond = resolve; }));

    const { rerender } = render(<AssessmentCorrectionStatusPanel />);
    fireEvent.change(screen.getByLabelText("Original assessment ID"), {
      target: { value: "11111111-1111-1111-1111-111111111111" },
    });
    fireEvent.change(screen.getByLabelText("Original descriptor SHA-256"), {
      target: { value: "a".repeat(64) },
    });
    fireEvent.click(screen.getByRole("button", { name: "Load correction status" }));
    const signal = controls.fetch.mock.calls[0][0].signal as AbortSignal;

    controls.scope = { ...controls.scope, projectId: "other" };
    rerender(<AssessmentCorrectionStatusPanel />);
    expect(signal.aborted).toBe(true);

    await act(async () => {
      respond({
        originalAssessmentId: "11111111-1111-1111-1111-111111111111",
        authoritativeAssessmentId: null,
        state: "ambiguous",
        history: [],
      });
    });
    expect(screen.queryByTestId("assessment-correction-status-result")).toBeNull();
  });

  it("hides when operator scope is incomplete", () => {
    controls.scope = { tenantId: null, workspaceId: null, projectId: null };
    const { container } = render(<AssessmentCorrectionStatusPanel />);
    expect(container.textContent).toBe("");
  });

  it("auto-loads when valid initials and autoLoad are set", async () => {
    controls.fetch.mockResolvedValue({
      originalAssessmentId: "11111111-1111-1111-1111-111111111111",
      authoritativeAssessmentId: null,
      state: "originalSealed",
      history: [],
    });

    render(
      <AssessmentCorrectionStatusPanel
        initialOriginalAssessmentId="11111111-1111-1111-1111-111111111111"
        initialOriginalDescriptorSha256={"a".repeat(64)}
        autoLoad
      />,
    );

    await screen.findByTestId("assessment-correction-status-result");
    expect(controls.fetch).toHaveBeenCalledTimes(1);
    expect(controls.fetch.mock.calls[0][0].originalAssessmentId).toBe("11111111-1111-1111-1111-111111111111");
    expect(screen.getByRole("button", { name: "Download status export" })).toBeTruthy();
  });

  it("does not auto-load when initials fail validation", async () => {
    render(
      <AssessmentCorrectionStatusPanel
        initialOriginalAssessmentId="not-a-guid"
        initialOriginalDescriptorSha256="short"
        autoLoad
      />,
    );

    await waitFor(() => {
      expect(controls.fetch).not.toHaveBeenCalled();
    });
  });
});