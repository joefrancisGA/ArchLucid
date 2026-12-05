import { act, fireEvent, screen, waitFor, within } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { DigestsBrowseContent } from "@/components/digests/DigestsBrowseContent";
import { renderWithOperatorQuery } from "@/testing/operator-query-test-helpers";
import { DIGEST_EXPORT_ACTION_LABEL } from "@/lib/digest-delivery-presentation";
import {
  DIGEST_COVERAGE_COLUMN_HEADER,
  DIGEST_COVERAGE_COMPARED_LABEL,
} from "@/lib/digest-period-coverage";
import { digestRowElementId } from "@/lib/digests-browse-deep-link";
import {
  DIGESTS_BROWSE_INCLUDES_SECTION_TITLE,
  DIGESTS_BROWSE_SETUP_UNKNOWN_TITLE,
} from "@/lib/digests-browse-copy";
import type { WeeklyDigestHealthDto } from "@/types/operate-rhythm";

const digestBrowseApiMocks = vi.hoisted(() => ({
  listArchitectureDigests: vi.fn(),
  getArchitectureDigest: vi.fn(),
  listDigestDeliveryAttempts: vi.fn(),
  listDigestDeliveryAttemptsBatch: vi.fn(),
}));

const navigation = vi.hoisted(() => ({
  searchParams: new URLSearchParams(),
  router: { replace: vi.fn() },
}));

vi.mock("next/navigation", async (importOriginal) => {
  const { extendNextNavigationVitestMock } = await import("@/testing/next-navigation-vitest-mock");
  return extendNextNavigationVitestMock(importOriginal, {
    useSearchParams: () => navigation.searchParams as ReturnType<typeof import("next/navigation").useSearchParams>,
    useRouter: () => navigation.router as ReturnType<typeof import("next/navigation").useRouter>,
  });
});

vi.mock("@/hooks/use-operate-capability", () => ({
  useOperateCapability: () => true,
}));

vi.mock("@/lib/api", () => digestBrowseApiMocks);

vi.mock("@/lib/api/advisory-digests-api", () => digestBrowseApiMocks);

import {
  getArchitectureDigest,
  listArchitectureDigests,
  listDigestDeliveryAttempts,
  listDigestDeliveryAttemptsBatch,
} from "@/lib/api";

const healthSnap: WeeklyDigestHealthDto = {
  enabledAdvisoryScheduleCount: 0,
  digestSubscriptionCount: 0,
  enabledDigestSubscriptionCount: 0,
  digestSubscriptionsByEmailChannel: 0,
  digestSubscriptionsBySlackChannel: 0,
  digestSubscriptionsByTeamsChannel: 0,
  executiveEmailDigestIsConfigured: false,
  executiveEmailDigestEnabled: false,
  executiveDigestRecipientCount: 0,
  executiveDigestIanaTimeZoneId: "UTC",
  executiveDigestDayOfWeek: 1,
  executiveDigestHourOfDay: 8,
  setupGaps: [
    "No enabled advisory scan schedule — weekly architecture digests will not be generated on a cadence.",
    "No digest subscriptions — generated digests have no outbound recipients in this scope.",
  ],
};

const digestRow = {
  digestId: "d1",
  tenantId: "t",
  workspaceId: "w",
  projectId: "p",
  runId: "aaaaaaaa-1111-2222-3333-444444444444",
  comparedToRunId: "bbbbbbbb-5555-6666-7777-888888888888",
  generatedUtc: "2026-07-08T12:00:00Z",
  title: "Weekly architecture digest",
  summary: "Summary line",
  contentMarkdown: "# Body",
  metadataJson: "{}",
};

describe("DigestsBrowseContent", () => {
  beforeEach(() => {
    vi.mocked(listArchitectureDigests).mockReset();
    vi.mocked(listDigestDeliveryAttempts).mockReset();
    vi.mocked(listDigestDeliveryAttemptsBatch).mockReset();
    vi.mocked(getArchitectureDigest).mockReset();
    vi.mocked(listDigestDeliveryAttemptsBatch).mockResolvedValue([]);
    navigation.searchParams = new URLSearchParams();
    window.location.hash = "";
  });

  it("keeps digest history visible without claiming non-delivery when attempts cannot be read", async () => {
    vi.mocked(listArchitectureDigests).mockResolvedValue([digestRow]);
    vi.mocked(listDigestDeliveryAttemptsBatch).mockRejectedValue(new Error("delivery history unavailable"));

    renderWithOperatorQuery(<DigestsBrowseContent hidePageHeader healthSnap={healthSnap} />);

    const history = await screen.findByRole("table", { name: "Architecture digest history" });
    await waitFor(() => expect(listDigestDeliveryAttemptsBatch).toHaveBeenCalledWith(["d1"]));
    expect(within(history).getByText("Delivery status unverified")).toBeInTheDocument();
    expect(within(history).queryByText("Not delivered")).not.toBeInTheDocument();
  });

  it("shows Not delivered after a successful read explicitly reports no attempts", async () => {
    vi.mocked(listArchitectureDigests).mockResolvedValue([digestRow]);
    vi.mocked(listDigestDeliveryAttemptsBatch).mockResolvedValue([{ digestId: "d1", attempts: [] }]);

    renderWithOperatorQuery(<DigestsBrowseContent hidePageHeader healthSnap={healthSnap} />);

    const history = await screen.findByRole("table", { name: "Architecture digest history" });
    expect(await within(history).findByText("Not delivered")).toBeInTheDocument();
    expect(within(history).queryByText("Delivery status unverified")).not.toBeInTheDocument();
  });

  it("shows a structured skeleton while the first list load runs (TB-1502)", async () => {
    let resolveList: (rows: (typeof digestRow)[]) => void = () => undefined;
    vi.mocked(listArchitectureDigests).mockReturnValue(
      new Promise((resolve) => {
        resolveList = resolve;
      }),
    );

    renderWithOperatorQuery(<DigestsBrowseContent hidePageHeader healthSnap={healthSnap} />);

    expect(screen.getByTestId("digests-browse-skeleton")).toBeInTheDocument();
    expect(screen.queryByText("Loading digests…")).not.toBeInTheDocument();

    resolveList([]);

    await waitFor(() => {
      expect(screen.queryByTestId("digests-browse-skeleton")).not.toBeInTheDocument();
    });
  });

  it("renders one guided empty composition, not a stacked tower (TB-1480)", async () => {
    vi.mocked(listArchitectureDigests).mockResolvedValue([]);

    renderWithOperatorQuery(<DigestsBrowseContent hidePageHeader healthSnap={healthSnap} />);

    const empty = await screen.findByTestId("digests-browse-empty-state");

    // Exactly one next-step story: the checklist. No competing summary empty state.
    expect(within(empty).getByTestId("digests-browse-setup-checklist")).toBeInTheDocument();
    // When subscriptions are absent, setup remains actionable while explicitly
    // distinguishing missing recipients from a digest catalog read failure.
    expect(within(empty).getByTestId("digests-browse-subscription-list-only-empty")).toBeInTheDocument();
    expect(screen.queryByTestId("digests-empty-state")).not.toBeInTheDocument();

    // Includes preview stays behind disclosure until the operator expands it (TB-1480).
    expect(within(empty).getByTestId("digests-browse-includes-disclosure")).toBeInTheDocument();
    expect(screen.getByText(DIGESTS_BROWSE_INCLUDES_SECTION_TITLE)).toBeInTheDocument();
    expect(screen.getByTestId("digests-browse-includes-disclosure")).not.toHaveAttribute("open");
  });

  it("keeps the checklist history step status-only instead of self-linking to Browse", async () => {
    vi.mocked(listArchitectureDigests).mockResolvedValue([]);

    renderWithOperatorQuery(<DigestsBrowseContent hidePageHeader healthSnap={healthSnap} />);

    const historyStep = await screen.findByTestId("digests-browse-checklist-item-history");

    expect(within(historyStep).queryByRole("link")).not.toBeInTheDocument();
    expect(within(historyStep).getByText("Pending")).toBeInTheDocument();
    expect(screen.queryByRole("link", { name: "Review generated history" })).not.toBeInTheDocument();
  });

  it("falls back to an honest empty state when setup status could not be read", async () => {
    vi.mocked(listArchitectureDigests).mockResolvedValue([]);

    renderWithOperatorQuery(<DigestsBrowseContent hidePageHeader healthSnap={null} />);

    expect(await screen.findByTestId("digests-empty-state")).toBeInTheDocument();
    expect(screen.getByText(DIGESTS_BROWSE_SETUP_UNKNOWN_TITLE)).toBeInTheDocument();
    expect(screen.queryByTestId("digests-browse-setup-checklist")).not.toBeInTheDocument();
  });

  it("renders honest coverage instead of Compared/Current labels (TB-1503)", async () => {
    vi.mocked(listArchitectureDigests).mockResolvedValue([digestRow]);
    vi.mocked(listDigestDeliveryAttemptsBatch).mockResolvedValue([{ digestId: "d1", attempts: [] }]);

    renderWithOperatorQuery(<DigestsBrowseContent hidePageHeader healthSnap={healthSnap} />);

    expect(await screen.findByRole("table", { name: "Architecture digest history" })).toBeInTheDocument();
    expect(
      screen.getByRole("columnheader", { name: DIGEST_COVERAGE_COLUMN_HEADER }),
    ).toBeInTheDocument();
    expect(screen.getByText(DIGEST_COVERAGE_COMPARED_LABEL)).toBeInTheDocument();
    expect(screen.getByText("bbbbbbbb → aaaaaaaa")).toBeInTheDocument();
    expect(screen.queryByText("Compared period")).not.toBeInTheDocument();
    expect(screen.queryByText("Current period")).not.toBeInTheDocument();
  });

  it("gives each history row a stable id for the #digest hash target (TB-1501)", async () => {
    vi.mocked(listArchitectureDigests).mockResolvedValue([digestRow]);
    vi.mocked(listDigestDeliveryAttemptsBatch).mockResolvedValue([{ digestId: "d1", attempts: [] }]);

    renderWithOperatorQuery(<DigestsBrowseContent hidePageHeader healthSnap={healthSnap} />);

    await screen.findByRole("table", { name: "Architecture digest history" });

    expect(document.getElementById(digestRowElementId("d1"))).not.toBeNull();
  });

  it("auto-selects the digest named in the location hash (TB-1501)", async () => {
    window.location.hash = "#digest-d1";
    vi.mocked(listArchitectureDigests).mockResolvedValue([digestRow]);
    vi.mocked(listDigestDeliveryAttemptsBatch).mockResolvedValue([{ digestId: "d1", attempts: [] }]);
    vi.mocked(listDigestDeliveryAttempts).mockResolvedValue([]);
    vi.mocked(getArchitectureDigest).mockResolvedValue(digestRow);

    renderWithOperatorQuery(<DigestsBrowseContent hidePageHeader healthSnap={healthSnap} />);

    await waitFor(() => {
      expect(getArchitectureDigest).toHaveBeenCalledWith("d1");
    });

    expect(await screen.findByTestId("digests-preview-body")).toHaveTextContent("# Body");
    expect(screen.getByRole("button", { name: DIGEST_EXPORT_ACTION_LABEL })).toBeInTheDocument();
  });

  it("keeps the selected digest in the URL when selecting a row opens its preview", async () => {
    navigation.searchParams = new URLSearchParams("tab=get-started&runId=review&preview=0");
    vi.mocked(listArchitectureDigests).mockResolvedValue([digestRow]);
    vi.mocked(getArchitectureDigest).mockResolvedValue(digestRow);
    vi.mocked(listDigestDeliveryAttempts).mockResolvedValue([]);

    const { rerender } = renderWithOperatorQuery(<DigestsBrowseContent hidePageHeader healthSnap={healthSnap} />);
    fireEvent.click(await screen.findByRole("button", { name: digestRow.title }));

    expect(await screen.findByTestId("digests-preview-body")).toHaveTextContent("# Body");
    const href = navigation.router.replace.mock.lastCall?.[0];
    expect(Object.fromEntries(new URL(href, "https://example.test").searchParams)).toEqual({
      tab: "get-started", runId: "review", digest: "d1",
    });
    expect(navigation.router.replace).toHaveBeenCalledTimes(1);

    navigation.searchParams = new URL(href, "https://example.test").searchParams;
    rerender(<DigestsBrowseContent hidePageHeader healthSnap={healthSnap} />);

    expect(getArchitectureDigest).toHaveBeenCalledTimes(1);
    expect(navigation.router.replace).toHaveBeenCalledTimes(1);
  });

  it("restores a bookmarked digest without reopening its collapsed preview", async () => {
    navigation.searchParams = new URLSearchParams("tab=get-started&digest=d1&preview=0");
    vi.mocked(listArchitectureDigests).mockResolvedValue([digestRow]);
    vi.mocked(getArchitectureDigest).mockResolvedValue(digestRow);
    vi.mocked(listDigestDeliveryAttempts).mockResolvedValue([]);

    renderWithOperatorQuery(<DigestsBrowseContent hidePageHeader healthSnap={healthSnap} />);

    const toggle = await screen.findByTestId("digests-preview-toggle");
    expect(toggle).toHaveAttribute("aria-expanded", "false");
    expect(screen.queryByTestId("digests-preview-body")).not.toBeInTheDocument();
    expect(navigation.router.replace).not.toHaveBeenCalled();
  });

  it("ignores a hash that does not match a listed digest", async () => {
    window.location.hash = "#digest-missing";
    vi.mocked(listArchitectureDigests).mockResolvedValue([digestRow]);
    vi.mocked(listDigestDeliveryAttemptsBatch).mockResolvedValue([{ digestId: "d1", attempts: [] }]);

    renderWithOperatorQuery(<DigestsBrowseContent hidePageHeader healthSnap={healthSnap} />);

    await screen.findByRole("table", { name: "Architecture digest history" });

    expect(getArchitectureDigest).not.toHaveBeenCalled();
  });

  it("responds to digest hash navigation after loading a query-selected digest", async () => {
    const nextDigest = { ...digestRow, digestId: "d2", contentMarkdown: "# Next digest body" };
    navigation.searchParams = new URLSearchParams({ digest: digestRow.digestId });
    vi.mocked(listArchitectureDigests).mockResolvedValue([digestRow, nextDigest]);
    vi.mocked(listDigestDeliveryAttempts).mockResolvedValue([]);
    vi.mocked(getArchitectureDigest).mockImplementation(async (id) => id === nextDigest.digestId ? nextDigest : digestRow);

    renderWithOperatorQuery(<DigestsBrowseContent hidePageHeader healthSnap={healthSnap} />);

    expect(await screen.findByTestId("digests-preview-body")).toHaveTextContent("# Body");
    window.history.replaceState(null, "", "#digest-d2");
    fireEvent(window, new HashChangeEvent("hashchange"));

    await waitFor(() => expect(screen.getByTestId("digests-preview-body")).toHaveTextContent("# Next digest body"));
  });

  it("maps delivery status and hides raw exception text (TB-1504)", async () => {
    const failedAttempt = {
      attemptId: "a1",
      digestId: "d1",
      subscriptionId: "s1",
      attemptedUtc: "2026-07-08T12:05:00Z",
      status: "Failed",
      channelType: "Email",
      destination: "ops@example.com",
      errorMessage: "smtp timeout: System.Net.Mail.SmtpException",
    };

    vi.mocked(listArchitectureDigests).mockResolvedValue([digestRow]);
    vi.mocked(listDigestDeliveryAttemptsBatch).mockResolvedValue([
      { digestId: "d1", attempts: [failedAttempt] },
    ]);
    vi.mocked(listDigestDeliveryAttempts).mockResolvedValue([failedAttempt]);
    vi.mocked(getArchitectureDigest).mockResolvedValue(digestRow);

    renderWithOperatorQuery(<DigestsBrowseContent hidePageHeader healthSnap={healthSnap} />);

    await screen.findByRole("table", { name: "Architecture digest history" });
    fireEvent.click(screen.getByRole("button", { name: "Weekly architecture digest" }));

    const attempts = await screen.findByTestId("digests-delivery-attempts");

    expect(within(attempts).getByText(/Delivery failed/)).toBeInTheDocument();
    expect(within(attempts).queryByText(/SmtpException/)).not.toBeInTheDocument();

    // Raw diagnostic stays available, but only inside Technical details.
    const diagnostics = screen.getByTestId("digests-delivery-diagnostics");

    expect(within(diagnostics).getByText(/SmtpException/)).toBeInTheDocument();
  });

  it("keeps delivery history for the latest opened digest when an older request finishes late", async () => {
    const firstDigest = { ...digestRow, title: "First digest" };
    const secondDigest = { ...digestRow, digestId: "d2", title: "Second digest" };
    const firstAttempt = {
      attemptId: "a1",
      digestId: firstDigest.digestId,
      subscriptionId: "s1",
      attemptedUtc: "2026-07-08T12:05:00Z",
      status: "Succeeded" as const,
      channelType: "Email" as const,
      destination: "first@example.com",
    };
    const secondAttempt = {
      ...firstAttempt,
      attemptId: "a2",
      digestId: secondDigest.digestId,
      destination: "second@example.com",
    };
    let finishFirstHistory: (attempts: (typeof firstAttempt)[]) => void = () => undefined;
    const firstHistory = new Promise<(typeof firstAttempt)[]>((resolve) => {
      finishFirstHistory = resolve;
    });
    vi.mocked(listArchitectureDigests).mockResolvedValue([firstDigest, secondDigest]);
    vi.mocked(getArchitectureDigest).mockResolvedValueOnce(firstDigest).mockResolvedValueOnce(secondDigest);
    vi.mocked(listDigestDeliveryAttempts).mockReturnValueOnce(firstHistory).mockResolvedValueOnce([secondAttempt]);

    renderWithOperatorQuery(<DigestsBrowseContent hidePageHeader healthSnap={healthSnap} />);

    fireEvent.click(await screen.findByRole("button", { name: firstDigest.title }));
    await waitFor(() => expect(listDigestDeliveryAttempts).toHaveBeenCalledWith(firstDigest.digestId));
    fireEvent.click(screen.getByRole("button", { name: secondDigest.title }));
    await screen.findByText(`Email: ${secondAttempt.destination}`);

    await act(async () => finishFirstHistory([firstAttempt]));

    expect(screen.getByText(`Email: ${secondAttempt.destination}`)).toBeInTheDocument();
    expect(screen.queryByText(`Email: ${firstAttempt.destination}`)).not.toBeInTheDocument();
  });

  it("renders the digest history table when digests exist", async () => {
    const succeededAttempt = {
      attemptId: "a1",
      digestId: "d1",
      subscriptionId: "s1",
      attemptedUtc: "2026-07-08T12:05:00Z",
      status: "Succeeded",
      channelType: "Email",
      destination: "ops@example.com",
    };
    vi.mocked(listArchitectureDigests).mockResolvedValue([digestRow]);
    vi.mocked(listDigestDeliveryAttemptsBatch).mockResolvedValue([
      { digestId: "d1", attempts: [succeededAttempt] },
    ]);

    renderWithOperatorQuery(<DigestsBrowseContent hidePageHeader healthSnap={healthSnap} />);

    expect(await screen.findByRole("table", { name: "Architecture digest history" })).toBeInTheDocument();
    expect(screen.getByTestId("digests-browse-continue-last-viewed-row")).toBeInTheDocument();
    expect(screen.getAllByText("Weekly architecture digest").length).toBeGreaterThanOrEqual(1);
    await waitFor(() => {
      expect(screen.getByText("ops@example.com")).toBeInTheDocument();
    });
  });
});
