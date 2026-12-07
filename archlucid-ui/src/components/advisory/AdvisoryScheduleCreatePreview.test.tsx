import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { AdvisoryScheduleCreatePreview } from "@/components/advisory/AdvisoryScheduleCreatePreview";
import { ADVISORY_SCANS_SCHEDULES_UPCOMING_PREVIEW_EMPTY } from "@/lib/advisory-copy";

describe("AdvisoryScheduleCreatePreview", () => {
  it("shows an explicit empty line after a completed preview with zero runs", () => {
    render(
      <AdvisoryScheduleCreatePreview
        preview={{ loading: false, isValid: true, validationError: null, runs: [] }}
      />,
    );

    expect(screen.getByTestId("advisory-schedule-upcoming-preview-empty")).toHaveTextContent(
      ADVISORY_SCANS_SCHEDULES_UPCOMING_PREVIEW_EMPTY,
    );
  });

  it("does not show the empty line while preview is still loading", () => {
    render(
      <AdvisoryScheduleCreatePreview
        preview={{ loading: true, isValid: true, validationError: null, runs: [] }}
      />,
    );

    expect(screen.queryByTestId("advisory-schedule-upcoming-preview-empty")).not.toBeInTheDocument();
    expect(screen.getByText(/Updating preview/i)).toBeInTheDocument();
  });
});