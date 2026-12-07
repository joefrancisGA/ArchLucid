import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("@/hooks/use-recurrence-schedule-preview-query", () => ({
  useRecurrenceSchedulePreviewQuery: () => ({
    isError: true,
    error: new Error("Preview service unavailable"),
    data: undefined,
    isPending: false,
  }),
}));

import { RecurrenceScheduleActivationSummary } from "@/components/governance/RecurrenceScheduleActivationSummary";

describe("RecurrenceScheduleActivationSummary (ASPECTS-FE-D-45825)", () => {
  it("surfaces preview load failures in the activation summary", () => {
    render(<RecurrenceScheduleActivationSummary cronExpression="0 8 * * 1" isActive />);

    expect(screen.getByTestId("recurrence-activation-preview-error")).toHaveTextContent(
      "Preview service unavailable",
    );
  });
});