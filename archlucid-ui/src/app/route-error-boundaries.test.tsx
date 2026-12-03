import { fireEvent, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import OperatorError from "./(operator)/error";
import AppError from "./error";

const { preserveIdleSnapshots, reportClientError } = vi.hoisted(() => ({
  preserveIdleSnapshots: vi.fn(() => true),
  reportClientError: vi.fn(),
}));

vi.mock("@/lib/auth/error-boundary-idle-snapshot", () => ({
  persistLivelihoodIdleSnapshotsBeforeErrorRecovery: preserveIdleSnapshots,
}));
vi.mock("@/lib/error-telemetry", () => ({ reportClientError }));
vi.mock("@/components/usability/ErrorRecoveryCareerHonestyStrip", () => ({
  ErrorRecoveryCareerHonestyStrip: () => <p>Operator recovery guidance</p>,
}));

describe("route error boundaries", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.spyOn(console, "error").mockImplementation(() => {});
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it.each([
    { boundary: "shared", Component: AppError, showsOperatorGuidance: false },
    { boundary: "operator", Component: OperatorError, showsOperatorGuidance: true },
  ])("preserves retry, diagnostics and idle snapshot handling for the $boundary fallback", ({
    Component,
    showsOperatorGuidance,
  }) => {
    const error = Object.assign(new Error("render failed"), { digest: "test-digest" });
    const reset = vi.fn();
    render(<Component error={error} reset={reset} />);

    expect(screen.queryByText("Operator recovery guidance") !== null).toBe(showsOperatorGuidance);
    expect(screen.getByTestId("app-error-idle-snapshot-preserved")).toBeInTheDocument();
    expect(screen.getByText("test-digest")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Help" })).toHaveAttribute("href", "/help");
    expect(preserveIdleSnapshots).toHaveBeenCalled();
    expect(reportClientError).toHaveBeenCalledWith(error, {
      source: "app-error-boundary",
      digest: "test-digest",
    });
    fireEvent.click(screen.getByRole("button", { name: "Retry" }));
    expect(reset).toHaveBeenCalledOnce();
  });
});
