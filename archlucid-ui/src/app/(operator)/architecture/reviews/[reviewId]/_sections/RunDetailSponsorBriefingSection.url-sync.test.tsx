import { render, screen, waitFor } from "@testing-library/react";
import { createElement, type ReactNode } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { RUN_DETAIL_SPONSOR_BRIEFING_OPEN_PARAM } from "@/lib/runs/run-detail-sponsor-briefing-disclosure-url";

import { RunDetailSponsorBriefingSection } from "./RunDetailSponsorBriefingSection";
import { SearchParamsUrlSyncRerenderHost } from "@/testing/search-params-url-sync-harness";

vi.mock("./run-detail-sponsor-briefing-deferred-chunks", () => ({
  EmailRunToSponsorBannerDeferred: () => null,
  PilotRoiValidationHandoffClientDeferred: () => null,
}));

const searchParamsHarness = vi.hoisted(() =>
  globalThis.__archlucidCreateSearchParamsUrlSyncHarness("reviewTab=overview"),
);

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/run-abc",
  useSearchParams: () => new URLSearchParams(searchParamsHarness.state.query),
}));

function SearchParamsRerenderHost({ children }: { readonly children: ReactNode }) {
  return createElement(SearchParamsUrlSyncRerenderHost, { harness: searchParamsHarness }, children);
}

describe("RunDetailSponsorBriefingSection URL sync", () => {
  beforeEach(() => {
    searchParamsHarness.reset();
    window.history.replaceState({}, "", "/architecture/reviews/run-abc?reviewTab=overview");
  });

  it("honors runDetailSponsorBriefingOpen=0 on the first client paint", () => {
    searchParamsHarness.applyQuery(`reviewTab=overview&${RUN_DETAIL_SPONSOR_BRIEFING_OPEN_PARAM}=0`);
    window.history.replaceState(
      {},
      "",
      `/architecture/reviews/run-abc?reviewTab=overview&${RUN_DETAIL_SPONSOR_BRIEFING_OPEN_PARAM}=0`,
    );

    render(
      <SearchParamsRerenderHost>
        <RunDetailSponsorBriefingSection
          runId="run-abc"
          manifestId="manifest-1"
          curatedSampleRun={false}
          buyerPolishedArtifactTable={true}
          sponsorDocxAvailable={false}
        />
      </SearchParamsRerenderHost>,
    );

    expect(screen.getByTestId("run-detail-sponsor-briefing")).not.toHaveAttribute("open");
  });

  it("follows runDetailSponsorBriefingOpen query changes without a popstate event", async () => {
    const { rerender } = render(
      <SearchParamsRerenderHost>
        <RunDetailSponsorBriefingSection
          runId="run-abc"
          manifestId="manifest-1"
          curatedSampleRun={false}
          buyerPolishedArtifactTable={true}
          sponsorDocxAvailable={false}
        />
      </SearchParamsRerenderHost>,
    );

    const details = () => screen.getByTestId("run-detail-sponsor-briefing");
    expect(details()).toHaveAttribute("open");

    searchParamsHarness.applyQuery(`reviewTab=overview&${RUN_DETAIL_SPONSOR_BRIEFING_OPEN_PARAM}=0`);
    window.history.replaceState(
      {},
      "",
      `/architecture/reviews/run-abc?reviewTab=overview&${RUN_DETAIL_SPONSOR_BRIEFING_OPEN_PARAM}=0`,
    );
    rerender(
      <SearchParamsRerenderHost>
        <RunDetailSponsorBriefingSection
          runId="run-abc"
          manifestId="manifest-1"
          curatedSampleRun={false}
          buyerPolishedArtifactTable={true}
          sponsorDocxAvailable={false}
        />
      </SearchParamsRerenderHost>,
    );

    await waitFor(() => {
      expect(details()).not.toHaveAttribute("open");
    });
  });
});
