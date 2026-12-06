import { render, screen, waitFor, within } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import type { RunSummary } from "@/types/authority";
import { HAS_EXISTING_RUNS_CACHE_KEY } from "@/lib/operator/operator-run-presence";
import { resetOperatorQueryClientForTests } from "@/lib/query/operator-query-client";
import { renderWithOperatorQuery } from "@/testing/render-with-operator-query";

const listRunsByProjectPaged = vi.fn();
const loadProjectRunsMergedWithDemoFallbackMock = vi.hoisted(() => vi.fn());

vi.mock("@/lib/api", () => ({
  listRunsByProjectPaged: (...args: unknown[]) => listRunsByProjectPaged(...args),
}));

vi.mock("@/lib/query/operator-query-persist-client", () => ({
  setupOperatorQueryClientPersistence: () => {},
}));

vi.mock("@/lib/operator/operator-run-picker-client", () => ({
  loadProjectRunsMergedWithDemoFallback: (...args: unknown[]) =>
    loadProjectRunsMergedWithDemoFallbackMock(...args),
}));

const demoUiEnvMock = { buyerPolishedShell: false };

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: () => demoUiEnvMock.buyerPolishedShell,
  };
});

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
  useProductionEvalChrome: () => true,
}));

vi.mock("@/lib/workspace-mode/use-teaching-chrome-visible", () => ({
  useTeachingChromeVisible: () => true,
}));

const useAskProjectRunsQueryMock = vi.fn();

vi.mock("@/hooks/use-ask-project-runs-query", () => ({
  useAskProjectRunsQuery: (...args: unknown[]) => useAskProjectRunsQueryMock(...args),
}));

vi.mock("@/hooks/use-tenant-trial-status-query", () => ({
  useTenantTrialStatusQuery: () => ({
    isPending: false,
    data: { status: "Inactive" },
  }),
}));

import { OperatorCoArchitectHomeStrip } from "@/components/operator/OperatorCoArchitectHomeStrip";
import { WelcomeBanner } from "./WelcomeBanner";

const SESSION_DISMISS_KEY = "archlucid_welcome_dismissed_session";

function renderHomeWithCoArchitectStrip() {
  renderWithOperatorQuery(
    <>
      <OperatorCoArchitectHomeStrip />
      <WelcomeBanner />
    </>,
  );
}

const emptyRunsPage = {
  items: [] as RunSummary[],
  totalCount: 0,
  page: 1,
  pageSize: 1,
  hasMore: false,
};

afterEach(() => {
  localStorage.clear();
  sessionStorage.clear();
  vi.clearAllMocks();
});

beforeEach(() => {
  sessionStorage.clear();
  resetOperatorQueryClientForTests();
  demoUiEnvMock.buyerPolishedShell = false;
  useAskProjectRunsQueryMock.mockReturnValue({
    isPending: false,
    data: emptyRunsPage,
  });
  listRunsByProjectPaged.mockResolvedValue(emptyRunsPage);
  loadProjectRunsMergedWithDemoFallbackMock.mockResolvedValue({ items: [], loadError: false });
  globalThis.fetch = vi.fn(async (input: RequestInfo | URL) => {
    const url = typeof input === "string" ? input : input instanceof URL ? input.toString() : input.url;

    if (url.includes("/api/proxy/v1/tenant/trial-status")) {
      return new Response(JSON.stringify({ status: "Inactive" }), { status: 200 });
    }

    return new Response("not found", { status: 404 });
  }) as unknown as typeof fetch;
});

describe("WelcomeBanner — renders heading and CTAs", () => {
  it("shows welcome heading, co-architect strip CTAs, value card, and example link when not dismissed", async () => {
    renderHomeWithCoArchitectStrip();

    await waitFor(() => {
      expect(screen.getByRole("banner", { name: "Welcome" })).toBeInTheDocument();
    });

    const banner = screen.getByRole("banner", { name: "Welcome" });

    expect(
      within(banner).getByRole("heading", {
        name: "Your first architecture review — four steps",
      }),
    ).toBeInTheDocument();

    expect(
      within(banner).getByText((_, node) => {
        const el = node instanceof HTMLElement ? node : null;
        const text = el?.textContent ?? "";

        return (
          el?.tagName === "P" &&
          text.toLowerCase().includes("guided assessment") &&
          text.toLowerCase().includes("review") &&
          text.toLowerCase().includes("attach evidence") &&
          !text.toLowerCase().includes("co-architect") &&
          !text.toLowerCase().includes("pipeline")
        );
      }),
    ).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Create from evidence" })).toHaveAttribute("href", "/architecture/reviews/new");
    expect(screen.getByRole("link", { name: "Describe the architecture" })).toHaveAttribute("href", "/architecture/reviews/new?intent=describe");
    expect(screen.getByText("Finalized review record")).toBeInTheDocument();
    expect(screen.getByText(/one request produces everything needed for review/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/What one completed architecture review delivers/i)).toBeInTheDocument();
    const exampleLinks = screen.getAllByRole("link", { name: /see completed sample/i });
    expect(exampleLinks.length).toBeGreaterThanOrEqual(1);
    expect(exampleLinks[0]).toHaveAttribute("href", "/showcase/customer-intake-modernization");
    expect(screen.getByTestId("opt-in-tour-launcher")).toBeInTheDocument();
  });

  it("shows returning-user copy when at least one run exists", async () => {
    const run: RunSummary = {
      runId: "00000000-0000-0000-0000-000000000099",
      projectId: "default",
      description: "Demo",
      createdUtc: "2026-01-15T12:00:00.000Z",
      hasFindingsSnapshot: false,
      hasGoldenManifest: false,
    };
    listRunsByProjectPaged.mockResolvedValue({
      items: [run],
      totalCount: 1,
      page: 1,
      pageSize: 1,
      hasMore: false,
    });
    useAskProjectRunsQueryMock.mockReturnValue({
      isPending: false,
      data: {
        items: [run],
        totalCount: 1,
        page: 1,
        pageSize: 1,
        hasMore: false,
      },
    });
    loadProjectRunsMergedWithDemoFallbackMock.mockResolvedValue({ items: [run], loadError: false });

    renderHomeWithCoArchitectStrip();

    await waitFor(() => {
      expect(screen.getByRole("heading", { name: "Architecture review workspace" })).toBeInTheDocument();
    });

    expect(within(screen.getByRole("banner", { name: "Welcome" })).getByText(/Open in-progress architecture reviews/i)).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Create from evidence" })).toHaveAttribute("href", "/architecture/reviews/new");
    expect(screen.getByRole("link", { name: /see completed sample/i })).toHaveAttribute(
      "href",
      "/showcase/customer-intake-modernization",
    );
  });
});

describe("WelcomeBanner — buyer-polished zero-review tour callout", () => {
  it("shows New here callout with tour launcher when buyer-polished and zero reviews", async () => {
    demoUiEnvMock.buyerPolishedShell = true;

    render(<WelcomeBanner />);

    await waitFor(() => {
      expect(screen.getByRole("banner", { name: "New here tour callout" })).toBeInTheDocument();
    });

    expect(screen.getByRole("heading", { name: "New here?" })).toBeInTheDocument();
    expect(
      screen.getByText(/Take a quick 6-step tour to see how a review goes from upload to architecture snapshot/i),
    ).toBeInTheDocument();
    expect(screen.getByTestId("opt-in-tour-launcher")).toBeInTheDocument();
  });

  it("does not mistake a failed review lookup for an empty workspace", async () => {
    demoUiEnvMock.buyerPolishedShell = true;
    localStorage.setItem(HAS_EXISTING_RUNS_CACHE_KEY, "1");
    useAskProjectRunsQueryMock.mockReturnValue({
      isPending: false,
      data: { items: [], loadError: true },
    });

    const { rerender } = render(<WelcomeBanner />);

    expect(screen.queryByRole("banner", { name: "New here tour callout" })).not.toBeInTheDocument();
    expect(localStorage.getItem(HAS_EXISTING_RUNS_CACHE_KEY)).toBe("1");

    useAskProjectRunsQueryMock.mockReturnValue({
      isPending: false,
      data: { ...emptyRunsPage, loadError: false },
    });
    rerender(<WelcomeBanner />);

    expect(await screen.findByRole("banner", { name: "New here tour callout" })).toBeInTheDocument();
    expect(localStorage.getItem(HAS_EXISTING_RUNS_CACHE_KEY)).toBe("0");
  });

  it("does not show New here callout in operator shell mode", async () => {
    demoUiEnvMock.buyerPolishedShell = false;

    renderHomeWithCoArchitectStrip();

    await waitFor(() => {
      expect(screen.getByRole("banner", { name: "Welcome" })).toBeInTheDocument();
    });

    expect(screen.queryByRole("banner", { name: "New here tour callout" })).not.toBeInTheDocument();
    expect(screen.queryByRole("heading", { name: "New here?" })).not.toBeInTheDocument();
  });
});

describe("WelcomeBanner — session flag respected on re-render", () => {
  it("stays hidden when session dismissed flag is set", async () => {
    sessionStorage.setItem(SESSION_DISMISS_KEY, "1");
    render(<WelcomeBanner />);

    await waitFor(() => {
      expect(screen.queryByRole("banner", { name: "Welcome" })).not.toBeInTheDocument();
    });
  });
});
