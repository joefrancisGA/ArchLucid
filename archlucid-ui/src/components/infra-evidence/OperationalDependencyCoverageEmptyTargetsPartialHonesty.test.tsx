import { render, screen } from "@testing-library/react";
import { beforeEach, expect, it, vi } from "vitest";

import { OperationalDependencyCoverageEmptyTargetsPartialHonesty } from "./OperationalDependencyCoverageEmptyTargetsPartialHonesty";

const { readPartial } = vi.hoisted(() => ({ readPartial: vi.fn() }));
vi.mock("@/hooks/use-latest-snapshot-capture-partial", () => ({ useLatestSnapshotCaptureIsPartial: readPartial }));
vi.mock("@/hooks/use-latest-partial-capture-snapshot-id", () => ({ useLatestPartialCaptureSnapshotId: () => null }));
vi.mock("@/hooks/use-securenow-partial-capture-return-path", () => ({
  useSecureNowPartialCaptureReturnPath: () => "/governance/infrastructure/resources",
}));

beforeEach(() => readPartial.mockReset());

it("delegates the partial-capture check to the shared strip and only mounts it when enabled", () => {
  readPartial.mockReturnValue(true);
  const { rerender } = render(<OperationalDependencyCoverageEmptyTargetsPartialHonesty enabled={false} />);
  const warning = "operational-dependency-coverage-empty-targets-partial-capture";
  expect(readPartial).not.toHaveBeenCalled();
  expect(screen.queryByTestId(warning)).not.toBeInTheDocument();

  rerender(<OperationalDependencyCoverageEmptyTargetsPartialHonesty enabled />);
  expect(screen.getByTestId(warning)).toHaveTextContent(/partial inventory capture can omit dependency classes/i);
  expect(readPartial).toHaveBeenCalledWith(true);

  readPartial.mockReturnValue(false);
  rerender(<OperationalDependencyCoverageEmptyTargetsPartialHonesty enabled />);
  expect(screen.queryByTestId(warning)).not.toBeInTheDocument();
});
