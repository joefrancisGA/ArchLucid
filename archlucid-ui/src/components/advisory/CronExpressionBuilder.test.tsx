import { fireEvent, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { CronExpressionBuilder } from "./CronExpressionBuilder";
import * as governanceApi from "@/lib/api/governance-stickiness-api";
import { renderWithOperatorQuery as render } from "@/testing/operator-query-test-helpers";

vi.mock("@/lib/api/governance-stickiness-api", () => ({
  previewRecurrenceScheduleRuns: vi.fn(),
}));

describe("CronExpressionBuilder", () => {
  beforeEach(() => {
    vi.mocked(governanceApi.previewRecurrenceScheduleRuns).mockReset().mockResolvedValue({
      isValid: true,
      nextRunUtc: [
        "2026-03-27T07:00:00.000Z",
        "2026-03-28T07:00:00.000Z",
        "2026-03-29T07:00:00.000Z",
        "2026-03-30T07:00:00.000Z",
        "2026-03-31T07:00:00.000Z",
      ],
    });
  });

  it("shows server-backed next five scheduled runs for the current expression", async () => {
    render(<CronExpressionBuilder value="0 7 * * *" onChange={vi.fn()} />);

    expect(screen.getByTestId("cron-next-runs-preview")).toBeInTheDocument();
    expect(screen.getByText(/Next 5 scheduled runs \(UTC\)/i)).toBeInTheDocument();

    await waitFor(() => {
      expect(governanceApi.previewRecurrenceScheduleRuns).toHaveBeenCalledWith({
        cronExpression: "0 7 * * *",
        count: 5,
      });
    });

    expect(await screen.findAllByRole("listitem")).toHaveLength(5);
  });

  it("withdraws the preview and save validity when the expression changes", async () => {
    const onChange = vi.fn();
    const onPreviewValidityChange = vi.fn();
    const { rerender } = render(
      <CronExpressionBuilder
        value="0 7 * * *"
        onChange={onChange}
        onPreviewValidityChange={onPreviewValidityChange}
      />,
    );
    expect(await screen.findAllByRole("listitem")).toHaveLength(5);
    expect(onPreviewValidityChange).toHaveBeenLastCalledWith(true);

    vi.mocked(governanceApi.previewRecurrenceScheduleRuns).mockResolvedValueOnce({
      isValid: false,
      validationError: "Unsupported or invalid cron expression.",
      nextRunUtc: [],
    });
    rerender(
      <CronExpressionBuilder
        value="0 x * * *"
        onChange={onChange}
        onPreviewValidityChange={onPreviewValidityChange}
      />,
    );

    expect(onPreviewValidityChange).toHaveBeenLastCalledWith(false);
    expect(screen.queryAllByRole("listitem")).toHaveLength(0);
    expect(await screen.findByRole("alert")).toHaveTextContent("Unsupported or invalid cron expression.");
  });

  it("surfaces validation errors for unsupported cron expressions", async () => {
    vi.mocked(governanceApi.previewRecurrenceScheduleRuns).mockResolvedValue({
      isValid: false,
      validationError: "Unsupported or invalid cron expression.",
      nextRunUtc: [],
    });

    render(<CronExpressionBuilder value="not-a-real-cron" onChange={vi.fn()} />);

    expect(await screen.findByRole("alert")).toHaveTextContent("Unsupported or invalid cron expression.");
  });

  it("keeps save validity false when a preview contains an unreadable occurrence", async () => {
    vi.mocked(governanceApi.previewRecurrenceScheduleRuns).mockResolvedValue({
      isValid: true,
      nextRunUtc: ["2026-03-27T07:00:00.000Z", "unreadable-date"],
    });
    const onPreviewValidityChange = vi.fn();

    render(
      <CronExpressionBuilder
        value="0 7 * * *"
        onChange={vi.fn()}
        onPreviewValidityChange={onPreviewValidityChange}
      />,
    );

    expect(await screen.findByRole("alert")).toHaveTextContent("The schedule preview returned an unreadable run date.");
    expect(screen.queryAllByRole("listitem")).toHaveLength(0);
    expect(onPreviewValidityChange).toHaveBeenLastCalledWith(false);
    expect(onPreviewValidityChange).not.toHaveBeenCalledWith(true);
  });

  it("calls onChange when the expression input changes", () => {
    const onChange = vi.fn();

    render(<CronExpressionBuilder value="@daily" onChange={onChange} />);

    fireEvent.change(screen.getByTestId("cron-expression-input"), {
      target: { value: "@hourly" },
    });

    expect(onChange).toHaveBeenCalledWith("@hourly");
  });

  it("skips preview fetch and panel when hidePreview is true (AD-P0-3)", async () => {
    render(<CronExpressionBuilder value="0 7 * * *" onChange={vi.fn()} hidePreview />);

    expect(screen.queryByTestId("cron-next-runs-preview")).toBeNull();

    await waitFor(() => {
      expect(governanceApi.previewRecurrenceScheduleRuns).not.toHaveBeenCalled();
    });
  });

  it("keeps hook order when hidePreview and onPreviewValidityChange toggle", async () => {
    const onPreviewValidityChange = vi.fn();
    const onChange = vi.fn();

    const { rerender } = render(
      <CronExpressionBuilder value="0 7 * * *" onChange={onChange} hidePreview />,
    );

    rerender(
      <CronExpressionBuilder
        value="0 7 * * *"
        onChange={onChange}
        hidePreview={false}
        onPreviewValidityChange={onPreviewValidityChange}
      />,
    );

    await waitFor(() => {
      expect(onPreviewValidityChange).toHaveBeenCalledWith(true);
    });

    rerender(
      <CronExpressionBuilder
        value="0 7 * * *"
        onChange={onChange}
        hidePreview
        onPreviewValidityChange={onPreviewValidityChange}
      />,
    );

    expect(onPreviewValidityChange).toHaveBeenLastCalledWith(true);
    expect(screen.queryByTestId("cron-next-runs-preview")).toBeNull();
  });
});
