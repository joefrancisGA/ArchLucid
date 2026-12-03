import { act, renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import type { ReportProblemContext } from "@/lib/report-problem-context";
import { type ReportProblemSubmitResult, useReportProblemDialog } from "./use-report-problem-dialog";

const showError = vi.hoisted(() => vi.fn());

vi.mock("@/lib/toast", () => ({ showError }));

const context: ReportProblemContext = {
  reviewId: null, tenantId: null, workspaceId: null, productVersion: null, uiVersion: null,
  apiCommitSha: null, uiCommitSha: null, deployStamp: null, environment: null, browserClient: null,
  correlationId: null, clientRequestId: null, routePath: "/architecture/reviews",
  errorCode: null, errorTitle: null, httpStatus: null, submittedAtUtc: "2026-01-08T15:30:00.000Z",
};

describe("useReportProblemDialog submission lifetime", () => {
  beforeEach(() => showError.mockClear());

  it.each(["accepted", "rejected"])("ignores an old %s response after reopening the dialog", async (outcome) => {
    const previous = Promise.withResolvers<ReportProblemSubmitResult>();
    const current = Promise.withResolvers<ReportProblemSubmitResult>();
    const onSubmit = vi.fn().mockReturnValueOnce(previous.promise).mockReturnValueOnce(current.promise);
    const { result, rerender } = renderHook(
      ({ open }) => useReportProblemDialog({ open, context, onSubmit }),
      { initialProps: { open: true } },
    );

    act(() => result.current.setConsentGranted(true));
    act(() => { void result.current.handleSubmit(); });
    rerender({ open: false });
    rerender({ open: true });
    act(() => result.current.setConsentGranted(true));
    act(() => { void result.current.handleSubmit(); });
    expect(onSubmit).toHaveBeenCalledTimes(2);

    await act(async () => {
      if (outcome === "accepted") {
        previous.resolve({ referenceId: "support-old", supportBundleAttachWarning: null });
      } else {
        previous.reject(new Error("An older support request failed"));
      }
    });

    expect(result.current.phase).toBe("form");
    expect(result.current.referenceId).toBeNull();
    expect(result.current.submitting).toBe(true);
    expect(showError).not.toHaveBeenCalled();

    await act(async () => current.resolve({ referenceId: "support-current", supportBundleAttachWarning: null }));
    expect(result.current.referenceId).toBe("support-current");
    expect(result.current.phase).toBe("acknowledged");
  });
});
