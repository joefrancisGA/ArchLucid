import { act, fireEvent, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { FirstValueReachedCallout } from "@/components/FirstValueReachedCallout";
import { useTenantTrialStatusQuery } from "@/hooks/use-tenant-trial-status-query";
import { createOperatorQueryClient } from "@/lib/query/operator-query-client";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";
import { renderWithOperatorQuery } from "@/testing/operator-query-test-helpers";

const DISMISS_KEY = "archlucid_first_value_callout_dismissed_v1";
const REFRESHED_REVIEW_ID = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";

function TrialQueryObserver() {
  const { data } = useTenantTrialStatusQuery();
  return <div data-testid="trial-query-observer">{data?.trialWelcomeRunId}</div>;
}

describe("FirstValueReachedCallout", () => {
  beforeEach(() => {
    window.localStorage.clear();
    vi.stubGlobal(
      "fetch",
      vi.fn(async (url: string) => {
        if (url.includes("/v1/tenant/trial-status")) {
          return {
            ok: true,
            json: async () => ({
              firstCommitUtc: "2026-06-01T12:00:00Z",
              trialWelcomeRunId: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
            }),
          };
        }

        return { ok: false, json: async () => ({}) };
      }),
    );
  });

  afterEach(() => {
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
  });

  it("renders deep-link when firstCommitUtc is set", async () => {
    renderWithOperatorQuery(<FirstValueReachedCallout />);

    await waitFor(() => {
      expect(screen.getByTestId("first-value-reached-callout")).toBeInTheDocument();
    });

    const link = screen.getByTestId("first-value-reached-open-review");
    expect(link).toHaveAttribute("href", "/architecture/reviews/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa");
  });

  it("renders nothing when firstCommitUtc is null", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(async () => ({
        ok: true,
        json: async () => ({ firstCommitUtc: null, trialWelcomeRunId: null }),
      })),
    );

    renderWithOperatorQuery(<FirstValueReachedCallout />);

    await waitFor(() => {
      expect(screen.queryByTestId("first-value-reached-callout")).not.toBeInTheDocument();
    });
  });

  it("stays hidden after dismissal", async () => {
    const { unmount } = renderWithOperatorQuery(<FirstValueReachedCallout />);

    await waitFor(() => {
      expect(screen.getByTestId("first-value-reached-callout")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("first-value-reached-dismiss"));
    expect(window.localStorage.getItem(DISMISS_KEY)).toBe("1");

    unmount();
    renderWithOperatorQuery(<FirstValueReachedCallout />);
    expect(screen.queryByTestId("first-value-reached-callout")).not.toBeInTheDocument();
  });

  it.each([false, true])("stays dismissed after a trial-status update (blocked storage: %s)", async (blockedStorage) => {
    const queryClient = createOperatorQueryClient();
    renderWithOperatorQuery(
      <>
        <FirstValueReachedCallout />
        <TrialQueryObserver />
      </>,
      { queryClient },
    );
    expect(await screen.findByTestId("first-value-reached-callout")).toBeVisible();

    if (blockedStorage) {
      vi.spyOn(Storage.prototype, "setItem").mockImplementationOnce(() => {
        throw new DOMException("Storage not available", "SecurityError");
      });
    }
    fireEvent.click(screen.getByTestId("first-value-reached-dismiss"));
    expect(screen.queryByTestId("first-value-reached-callout")).not.toBeInTheDocument();
    expect(window.localStorage.getItem(DISMISS_KEY)).toBe(blockedStorage ? null : "1");

    act(() => {
      queryClient.setQueryData(operatorQueryKeys.tenantTrialStatus, {
        firstCommitUtc: "2026-06-01T12:00:00Z",
        trialWelcomeRunId: REFRESHED_REVIEW_ID,
      });
    });
    await waitFor(() =>
      expect(screen.getByTestId("trial-query-observer")).toHaveTextContent(REFRESHED_REVIEW_ID),
    );

    expect(screen.queryByTestId("first-value-reached-callout")).not.toBeInTheDocument();
  });
});
