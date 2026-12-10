import { fireEvent, render, screen, within } from "@testing-library/react";
import { useSyncExternalStore, type ReactElement, type ReactNode } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { notifyExternalStoreListeners } from "@/testing/search-params-url-sync-harness";

const runsListSearchParamsHarness = vi.hoisted(() => {
  const listeners = new Set<() => void>();
  const state = { routerQuery: "", committedQuery: "" };

  const parseQueryFromHref = (href: string): string => {
    try {
      const url = new URL(href, "http://localhost/");

      return url.search.startsWith("?") ? url.search.slice(1) : url.search;
    } catch {
      const qIndex = href.indexOf("?");

      return qIndex >= 0 ? href.slice(qIndex + 1) : "";
    }
  };

  return {
    state,
    parseQueryFromHref,
    subscribe(listener: () => void): () => void {
      listeners.add(listener);

      return () => {
        listeners.delete(listener);
      };
    },
    applyHref(href: string): void {
      const query = parseQueryFromHref(href);
      state.routerQuery = query;
      state.committedQuery = query;

      notifyExternalStoreListeners(listeners);
    },
    applyRouterHref(href: string): void {
      state.routerQuery = parseQueryFromHref(href);

      notifyExternalStoreListeners(listeners);
    },
    syncRouterFromCommitted(): void {
      state.routerQuery = state.committedQuery;

      notifyExternalStoreListeners(listeners);
    },
    reset(): void {
      state.routerQuery = "";
      state.committedQuery = "";
    },
  };
});

const runsListWorkspaceModeHarness = vi.hoisted(() => ({
  mode: "working" as "working" | "guided",
}));

vi.mock("@/lib/navigation/replace-if-href-changed", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/navigation/replace-if-href-changed")>();

  return {
    ...actual,
    readWindowLocationSearch: () => runsListSearchParamsHarness.state.committedQuery,
    commitHrefIfChanged: (href: string, _options?: { readonly notify?: boolean }) => {
      runsListSearchParamsHarness.state.committedQuery = runsListSearchParamsHarness.parseQueryFromHref(href);

      return true;
    },
  };
});

vi.mock("next/navigation", async (importOriginal) => {
  const actual = await importOriginal<typeof import("next/navigation")>();
  return {
    ...actual,
    useSearchParams: () => new URLSearchParams(runsListSearchParamsHarness.state.routerQuery),
    usePathname: () => "/architecture/reviews",
    useRouter: () => ({
      replace: (href: string) => {
        runsListSearchParamsHarness.applyHref(href);
      },
      push: vi.fn(),
    }),
    redirect: vi.fn(),
    permanentRedirect: vi.fn(),
    notFound: vi.fn(),
  };
});

vi.mock("@/components/WorkspaceModeProvider", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/components/WorkspaceModeProvider")>();

  return {
    ...actual,
    useWorkspaceMode: () => ({
      mode: runsListWorkspaceModeHarness.mode,
      mounted: true,
      accountSyncState: "synced",
      isWorkingMode: runsListWorkspaceModeHarness.mode === "working",
      setAndPersist: vi.fn(),
    }),
  };
});

import {
  buyerPolishedShellVitestOverride,
  extendBuyerPolishedShellVitestMock,
} from "@/testing/buyer-polished-shell-vitest-override";

vi.mock("@/lib/demo-ui-env", async (importOriginal) =>
  extendBuyerPolishedShellVitestMock(importOriginal),
);

vi.mock("@/components/runs/RunStatusBadge", () => ({
  RunStatusBadge: () => null,
}));

import { RunsListClient } from "./RunsListClient";

import { SHOWCASE_STATIC_DEMO_RUN_ID } from "@/lib/showcase-static-demo";

import type { RunSummary } from "@/types/authority";

beforeEach(() => {
  buyerPolishedShellVitestOverride.value = false;
  runsListWorkspaceModeHarness.mode = "working";
  runsListSearchParamsHarness.reset();
});

afterEach(() => {
  buyerPolishedShellVitestOverride.value = null;
  runsListWorkspaceModeHarness.mode = "working";
  runsListSearchParamsHarness.reset();
  vi.useRealTimers();
});

const sampleRun: RunSummary = {
  runId: "00000000-0000-0000-0000-000000000099",
  projectId: "default",
  description: "Demo",
  createdUtc: "2026-01-15T12:00:00.000Z",
  hasContextSnapshot: true,
  hasGraphSnapshot: false,
  hasFindingsSnapshot: true,
  hasGoldenManifest: false,
};

function RunsListSearchParamsRerenderHost({ children }: { readonly children: ReactNode }): ReactElement {
  useSyncExternalStore(
    runsListSearchParamsHarness.subscribe,
    () => `${runsListSearchParamsHarness.state.routerQuery}\u0000${runsListSearchParamsHarness.state.committedQuery}`,
    () => "",
  );

  return <>{children}</>;
}

function renderRunsList(ui: ReactElement, searchQuery = "") {
  runsListSearchParamsHarness.state.routerQuery = searchQuery;
  runsListSearchParamsHarness.state.committedQuery = searchQuery;

  return render(<RunsListSearchParamsRerenderHost>{ui}</RunsListSearchParamsRerenderHost>);
}

describe("RunsListClient inspector", () => {
  it("preserves committed filter= on the Previous link when useSearchParams lags on page 2", () => {
    const secondRun = { ...sampleRun, runId: "00000000-0000-0000-0000-0000000000bb", description: "Second" };
    renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={2} pageSize={20} totalCount={40} />,
      "page=2",
    );
    runsListSearchParamsHarness.state.committedQuery = "page=2&filter=orphan-candidates";
    runsListSearchParamsHarness.applyRouterHref("/architecture/reviews?page=2");
    fireEvent.popState(window);
    const previousLink = screen.getByRole("link", { name: /previous/i });
    expect(previousLink).toHaveAttribute("href", expect.stringContaining("filter=orphan-candidates"));
    expect(previousLink).toHaveAttribute("href", expect.stringContaining("page=1"));
  });


  it("treats trimmed filter=orphan-candidates deep links as orphan-candidates context", () => {
    renderRunsList(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
      "filter=%20orphan-candidates%20",
    );

    expect(screen.getByTestId("runs-list-orphan-candidates-filter-banner")).toBeInTheDocument();
  });



  it("shows Page 2 in pagination chrome when committed page= lags behind server props", () => {
    const secondRun = { ...sampleRun, runId: "00000000-0000-0000-0000-0000000000bb", description: "Second" };
    renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={40} />,
      "page=1",
    );
    runsListSearchParamsHarness.state.committedQuery = "page=2";
    runsListSearchParamsHarness.applyRouterHref("/architecture/reviews?page=1");
    fireEvent.popState(window);
    const paginationNav = screen.getByRole("navigation", { name: "Reviews pagination" });
    expect(within(paginationNav).getByText(/Page 2 of 2/i)).toBeInTheDocument();
  });
  it("PROBE keeps finalized scope chip current when router drops scope= after commit", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";
    renderRunsList(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      "scope=finalized",
    );
    runsListSearchParamsHarness.applyRouterHref("/architecture/reviews");
    runsListSearchParamsHarness.state.committedQuery = "scope=finalized";
    const finalized = screen.getByRole("link", { name: /show:\s*finalized packages/i });
    expect(finalized).toHaveAttribute("aria-current", "page");
  });
  it("does not open inspector when Space activates compare in the needs-attention section", () => {
    const needsAttention: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000aa",
      hasFindingsSnapshot: true,
      hasGoldenManifest: false,
    };
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient runs={[needsAttention, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    const checkbox = within(screen.getByTestId(`runs-row-${needsAttention.runId}`)).getByRole("checkbox");
    fireEvent.keyDown(checkbox, { key: " ", code: "Space" });

    expect(screen.queryByTestId("run-inspector-preview")).toBeNull();
    expect(screen.getByTestId("run-inspector-empty")).toBeInTheDocument();
  });
  it("keeps orphan context banner after Escape clears q= when useSearchParams drops filter=", () => {
    renderRunsList(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
      "filter=orphan-candidates&q=Demo",
    );
    runsListSearchParamsHarness.applyRouterHref("/architecture/reviews");
    const filterInput = screen.getByLabelText(/Filter reviews by name or description/i);
    fireEvent.keyDown(filterInput, { key: "Escape", code: "Escape" });
    expect(screen.getByTestId("runs-list-orphan-candidates-filter-banner")).toBeInTheDocument();
  });
  it("preserves committed page in the Next pagination link when useSearchParams lags behind committed page", () => {
    const secondRun = { ...sampleRun, runId: "00000000-0000-0000-0000-0000000000bb", description: "Second" };
    renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={60} nextCursor="cursor-page-3" />,
      "page=1",
    );
    runsListSearchParamsHarness.state.committedQuery = "page=2&cursor=cursor-page-2";
    runsListSearchParamsHarness.applyRouterHref("/architecture/reviews?page=1");
    fireEvent.popState(window);
    const nextLink = screen.getByRole("link", { name: "Next" });
    expect(nextLink).toHaveAttribute("href", expect.stringContaining("page=3"));
    expect(nextLink).toHaveAttribute("href", expect.stringContaining("cursor=cursor-page-3"));
  });
  it("preserves committed pageSize in the Previous pagination link when useSearchParams lags on page 2", () => {
    const secondRun = { ...sampleRun, runId: "00000000-0000-0000-0000-0000000000bb", description: "Second" };

    renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={2} pageSize={20} totalCount={80} />,
      "page=2",
    );
    runsListSearchParamsHarness.state.committedQuery = "page=2&pageSize=50";
    runsListSearchParamsHarness.applyRouterHref("/architecture/reviews?page=2");
    fireEvent.popState(window);

    const previousLink = screen.getByRole("link", { name: /previous/i });

    expect(previousLink).toHaveAttribute("href", expect.stringContaining("pageSize=50"));
    expect(previousLink).toHaveAttribute("href", expect.stringContaining("page=1"));
  });
  it("preserves committed projectId in the Next pagination link when useSearchParams lags after project navigation", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={40} nextCursor="cursor-page-2" />,
      "projectId=default&page=1",
    );

        runsListSearchParamsHarness.state.committedQuery = "projectId=acme&page=1&cursor=c1";
    runsListSearchParamsHarness.applyRouterHref("/architecture/reviews?page=1");
    fireEvent.popState(window);

    const nextLink = screen.getByRole("link", { name: "Next" });

    expect(nextLink).toHaveAttribute("href", expect.stringContaining("projectId=acme"));
    expect(nextLink).toHaveAttribute("href", expect.stringContaining("page=2"));
  });


      it("preserves pending q= when filter disclosure toggles before debounce completes", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    renderRunsList(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
      "scope=finalized",
    );

    fireEvent.change(screen.getByLabelText(/Search reviews by title or description/i), {
      target: { value: "Demo" },
    });

    const details = screen.getByText("Filter reviews", { selector: "summary" }).closest("details") as HTMLDetailsElement;
    details.open = true;
    fireEvent(details, new Event("toggle", { bubbles: true }));

    expect(runsListSearchParamsHarness.state.committedQuery).toContain("q=Demo");
    expect(runsListSearchParamsHarness.state.committedQuery).toContain("runsListFilterOpen=1");
  });

it("preserves committed sort= when filter disclosure opens while useSearchParams lags", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    renderRunsList(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
      "scope=finalized",
    );

    runsListSearchParamsHarness.applyRouterHref("/architecture/reviews?scope=finalized");
    runsListSearchParamsHarness.state.committedQuery = "sort=created-asc&scope=finalized";
    fireEvent.popState(window);

    runsListSearchParamsHarness.state.committedQuery = "sort=created-asc&scope=finalized&runsListFilterOpen=1";
    fireEvent.popState(window);

    expect(runsListSearchParamsHarness.state.committedQuery).toContain("sort=created-asc");
  });

it("opens filter disclosure when runsListFilterOpen= is committed before useSearchParams catches up", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    renderRunsList(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
      "scope=finalized",
    );

    runsListSearchParamsHarness.state.committedQuery = "runsListFilterOpen=1&scope=finalized";
    fireEvent.popState(window);

    const filterDisclosure = screen.getByText("Filter reviews", { selector: "summary" }).closest("details");
    expect(filterDisclosure).toHaveAttribute("open");
  });


  it("collapses showcase alias + canonical rows into one table row (unique data-testid)", () => {
    const aliasRun: RunSummary = {
      runId: "customer-intake-modernization-run",
      projectId: "default",
      description: "Claims Intake Modernization",
      createdUtc: "2026-01-10T14:15:22.000Z",
      hasContextSnapshot: true,
      hasGraphSnapshot: true,
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };
    const canonicalRun: RunSummary = {
      ...aliasRun,
      runId: SHOWCASE_STATIC_DEMO_RUN_ID,
    };

    render(
      <RunsListClient runs={[aliasRun, canonicalRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
    );

    expect(screen.getAllByTestId(`runs-row-${SHOWCASE_STATIC_DEMO_RUN_ID}`)).toHaveLength(1);
  });

  it("keeps the inspector empty until a row is selected", () => {
    render(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
    );

    expect(screen.getByTestId("run-inspector-empty")).toBeInTheDocument();
    expect(screen.queryByTestId("run-inspector-preview")).toBeNull();

    fireEvent.click(screen.getByTestId(`runs-row-${sampleRun.runId}`));

    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();
  });

  it("opens inspector preview when a row is clicked (not the Open review link)", () => {
    render(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
    );
    fireEvent.click(screen.getByTestId(`runs-row-${sampleRun.runId}`));
    const preview = screen.getByTestId("run-inspector-preview");
    expect(preview).toBeInTheDocument();
    fireEvent.click(within(preview).getByRole("button", { name: /technical details \(ids\)/i }));
    expect(within(preview).getByText("Workspace")).toBeInTheDocument();
  });

  it("closes inspector when X is clicked", () => {
    render(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
    );
    fireEvent.click(screen.getByTestId(`runs-row-${sampleRun.runId}`));
    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();
    fireEvent.click(screen.getByTestId("inspector-panel-close"));
    expect(screen.queryByTestId("run-inspector-preview")).toBeNull();
    expect(screen.getByTestId("run-inspector-empty")).toBeInTheDocument();
  });

  it("closes inspector on Escape after selection", () => {
    render(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
    );
    fireEvent.click(screen.getByTestId(`runs-row-${sampleRun.runId}`));
    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();
    fireEvent.keyDown(window, { key: "Escape" });
    expect(screen.queryByTestId("run-inspector-preview")).toBeNull();
  });

  it("clears inspectorRunId from committed URL when Escape closes the inspector while useSearchParams still lags", () => {
    renderRunsList(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
      `inspectorRunId=${sampleRun.runId}`,
    );

    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();

    fireEvent.keyDown(window, { key: "Escape" });

    expect(screen.queryByTestId("run-inspector-preview")).toBeNull();
    expect(runsListSearchParamsHarness.state.committedQuery).not.toContain("inspectorRunId=");
    expect(runsListSearchParamsHarness.state.routerQuery).toContain(`inspectorRunId=${sampleRun.runId}`);
  });

  it("stays closed after Escape when useSearchParams still lags inspectorRunId until rerender", () => {
    const view = renderRunsList(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
      `inspectorRunId=${sampleRun.runId}`,
    );

    fireEvent.keyDown(window, { key: "Escape" });
    view.rerender(
      <RunsListSearchParamsRerenderHost>
        <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />
      </RunsListSearchParamsRerenderHost>,
    );

    expect(screen.queryByTestId("run-inspector-preview")).toBeNull();
  });

  it("does not rewrite inspectorRunId when compare is toggled after Escape while useSearchParams lags", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      `inspectorRunId=${sampleRun.runId}`,
    );

    fireEvent.keyDown(window, { key: "Escape" });
    expect(runsListSearchParamsHarness.state.committedQuery).not.toContain("inspectorRunId=");

    fireEvent.click(within(screen.getByTestId(`runs-row-${secondRun.runId}`)).getByRole("checkbox"));

    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`compareRuns=${secondRun.runId}`);
    expect(runsListSearchParamsHarness.state.committedQuery).not.toContain("inspectorRunId=");
  });

  it("stays closed after panel close when useSearchParams still lags inspectorRunId until rerender", () => {
    const view = renderRunsList(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
      `inspectorRunId=${sampleRun.runId}`,
    );

    fireEvent.click(screen.getByTestId("inspector-panel-close"));
    view.rerender(
      <RunsListSearchParamsRerenderHost>
        <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />
      </RunsListSearchParamsRerenderHost>,
    );

    expect(screen.queryByTestId("run-inspector-preview")).toBeNull();
    expect(runsListSearchParamsHarness.state.committedQuery).not.toContain("inspectorRunId=");
  });

  it("shows work-queue section for needs-attention runs", () => {
    render(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
    );
    expect(screen.getByRole("heading", { name: /needs attention/i })).toBeInTheDocument();
    expect(within(screen.getByTestId(`runs-row-${sampleRun.runId}`)).getByTestId("run-provenance-inline")).toBeInTheDocument();
  });

  it("renders primary title when description is whitespace-only", () => {
    const untitled: RunSummary = {
      ...sampleRun,
      description: "   ",
    };
    render(<RunsListClient runs={[untitled]} projectId="default" page={1} pageSize={20} totalCount={1} />);
    expect(
      within(screen.getByTestId(`runs-row-${untitled.runId}`)).getByText("Review description was not stored."),
    ).toBeInTheDocument();
  });

  it("partitions multiple runs into ordered queue sections", () => {
    const committed: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-000000000001",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };
    const inProgress: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-000000000002",
      hasFindingsSnapshot: false,
      hasGoldenManifest: false,
      hasGraphSnapshot: true,
    };

    render(
      <RunsListClient runs={[committed, sampleRun, inProgress]} projectId="default" page={1} pageSize={20} totalCount={3} />,
    );

    expect(screen.getByRole("heading", { name: /needs attention/i })).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: /^in progress$/i })).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: /^finalized$/i })).toBeInTheDocument();
  });

  it("shows Set as baseline menu only for committed runs", () => {
    const committed: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000aa",
      hasGoldenManifest: true,
    };

    render(<RunsListClient runs={[sampleRun, committed]} projectId="default" page={1} pageSize={20} totalCount={2} />);

    expect(screen.queryByTestId(`runs-row-baseline-menu-${sampleRun.runId}`)).toBeNull();
    expect(screen.getByTestId(`runs-row-baseline-menu-${committed.runId}`)).toBeInTheDocument();
  });

  it("does not open inspector when Space activates a compare checkbox", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    const checkbox = within(screen.getByTestId(`runs-row-${sampleRun.runId}`)).getByRole("checkbox");

    fireEvent.keyDown(checkbox, { key: " ", code: "Space" });

    expect(screen.queryByTestId("run-inspector-preview")).toBeNull();
    expect(screen.getByTestId("run-inspector-empty")).toBeInTheDocument();
  });

  it("buyer-polished: clears stale compareRuns from the URL when buyer package cards hide compare UI", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    const committed: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cc",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };
    const committed2: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cf",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };

    renderRunsList(
      <RunsListClient runs={[committed, committed2]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      `compareRuns=${committed.runId},${committed2.runId}`,
    );

    expect(screen.queryByTestId("runs-list-compare-selection-bar")).toBeNull();
    expect(runsListSearchParamsHarness.state.committedQuery).not.toContain("compareRuns=");
  });

  it("buyer-polished: preserves inspectorRunId when compareRuns is cleared for hidden compare UI", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    const committed: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cc",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };
    const committed2: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cf",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };

    renderRunsList(
      <RunsListClient runs={[committed, committed2]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      `compareRuns=${committed.runId},${committed2.runId}&inspectorRunId=${committed.runId}`,
    );

    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();
    expect(runsListSearchParamsHarness.state.committedQuery).not.toContain("compareRuns=");
    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`inspectorRunId=${committed.runId}`);
  });

  it("buyer-polished: uses finalized section heading and scope chips", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    const committed: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cc",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };
    const committed2: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cf",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };

    renderRunsList(
      <RunsListClient runs={[committed, committed2]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    expect(screen.getByRole("heading", { name: /finalized architecture reviews/i })).toBeInTheDocument();
    expect(screen.getByRole("link", { name: /show:\s*finalized packages/i })).toBeInTheDocument();
    expect(screen.getByLabelText(/Search reviews by title or description/i)).toBeInTheDocument();
  });

  it("buyer-polished: hides list filters when exactly one review exists", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    const committed: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cc",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };

    render(<RunsListClient runs={[committed]} projectId="default" page={1} pageSize={20} totalCount={1} />);

    expect(screen.queryByLabelText(/Search reviews by title or description/i)).toBeNull();
  });

  it.each([
    ["a search", "q=unmatched"],
    ["a package scope", "scope=finalized"],
  ])("buyer-polished: keeps the filters accessible when %s hides the only review", (_label, search) => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    renderRunsList(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
      search,
    );

    expect(screen.queryByTestId(`runs-row-${sampleRun.runId}`)).toBeNull();
    const filterDisclosure = screen.getByText("Filter reviews", { selector: "summary" });
    expect(filterDisclosure).toBeVisible();
    expect(filterDisclosure.closest("details")).toContainElement(
      screen.getByLabelText(/Search reviews by title or description/i),
    );
    expect(screen.getByLabelText("Show: All")).toHaveAttribute("href", expect.not.stringContaining("scope="));
  });

  it("narrows text filter closes inspector when selected run is filtered out", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    fireEvent.click(screen.getByTestId(`runs-row-${sampleRun.runId}`));
    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();

    const filterInput = screen.getByLabelText(/Filter reviews by name or description/i);
    fireEvent.change(filterInput, { target: { value: "Second" } });

    expect(screen.queryByTestId(`runs-row-${sampleRun.runId}`)).toBeNull();
    expect(screen.getByTestId("run-inspector-empty")).toBeInTheDocument();
    expect(screen.queryByTestId("run-inspector-preview")).toBeNull();
  });

  it("buyer-polished: finalized scope hides in-flight runs", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    const inFlight: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000dd",
    };
    const committed: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000ee",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };

    renderRunsList(
      <RunsListClient runs={[inFlight, committed]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      "scope=finalized",
    );

    expect(screen.queryByTestId(`runs-row-${inFlight.runId}`)).toBeNull();
    expect(screen.getByTestId(`runs-row-${committed.runId}`)).toBeInTheDocument();
  });

  it("buyer-polished: card layout opens inspector preview when the card shell is activated", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    const committed: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cc",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };

    render(<RunsListClient runs={[committed]} projectId="default" page={1} pageSize={20} totalCount={1} />);

    fireEvent.click(screen.getByTestId(`runs-row-${committed.runId}`));

    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();
  });

  it("does not open inspector when Space activates the baseline menu summary", () => {
    const committed: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000aa",
      hasGoldenManifest: true,
    };

    render(<RunsListClient runs={[committed]} projectId="default" page={1} pageSize={20} totalCount={1} />);

    const menu = screen.getByTestId(`runs-row-baseline-menu-${committed.runId}`);
    const summary = within(menu).getByText("More");

    fireEvent.keyDown(summary, { key: " ", code: "Space" });

    expect(screen.queryByTestId("run-inspector-preview")).toBeNull();
    expect(screen.getByTestId("run-inspector-empty")).toBeInTheDocument();
  });

  it("buyer-polished: Space on the featured card CTA does not open the inspector", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    const committed: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cc",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };
    const committed2: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cf",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };

    renderRunsList(
      <RunsListClient runs={[committed, committed2]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    const cta = screen.getByTestId(`runs-row-primary-explore-${committed.runId}`);

    fireEvent.keyDown(cta, { key: " ", code: "Space" });

    expect(screen.queryByTestId("run-inspector-preview")).toBeNull();
    expect(screen.getByTestId("run-inspector-empty")).toBeInTheDocument();
  });

  it("filters reviews by displayName when the visible title differs from description", () => {
    const displayTitledRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000aa",
      displayName: "Q3 Platform Architecture",
      description: "",
    };
    const otherRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Other review",
    };

    render(
      <RunsListClient
        runs={[displayTitledRun, otherRun]}
        projectId="default"
        page={1}
        pageSize={20}
        totalCount={2}
      />,
    );

    const filterInput = screen.getByLabelText(/Filter reviews by name or description/i);
    fireEvent.change(filterInput, { target: { value: "Platform Architecture" } });

    expect(screen.getByTestId(`runs-row-${displayTitledRun.runId}`)).toBeInTheDocument();
    expect(screen.queryByTestId(`runs-row-${otherRun.runId}`)).toBeNull();
  });

  it("clears inspectorRunId from the URL when text filter closes the inspector", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      `inspectorRunId=${sampleRun.runId}`,
    );

    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();

    const filterInput = screen.getByLabelText(/Filter reviews by name or description/i);
    fireEvent.change(filterInput, { target: { value: "Second" } });

    expect(screen.getByTestId("run-inspector-empty")).toBeInTheDocument();
    expect(runsListSearchParamsHarness.state.committedQuery).not.toContain("inspectorRunId=");
  });

  it("buyer-polished: scope filter closes inspector when the selected run is hidden", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    const inFlight: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000dd",
    };
    const committed: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000ee",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };

    renderRunsList(
      <RunsListClient runs={[inFlight, committed]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      `inspectorRunId=${inFlight.runId}&scope=finalized`,
    );

    expect(screen.getByTestId("run-inspector-empty")).toBeInTheDocument();
    expect(runsListSearchParamsHarness.state.committedQuery).not.toContain("inspectorRunId=");
  });

  it("keeps compareRuns selection when text filter hides one selected row", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      `compareRuns=${sampleRun.runId},${secondRun.runId}`,
    );

    expect(screen.getByTestId("runs-list-compare-selection-bar")).toBeInTheDocument();

    const filterInput = screen.getByLabelText(/Filter reviews by name or description/i);
    fireEvent.change(filterInput, { target: { value: "Second" } });

    expect(screen.queryByTestId(`runs-row-${sampleRun.runId}`)).toBeNull();
    expect(screen.getByTestId("runs-list-compare-selection-bar")).toBeInTheDocument();
    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`compareRuns=${sampleRun.runId}`);
  });

  it("buyer-polished: inspectorRunId deep link opens inspector on card layout", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    const committed: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cc",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };
    const committed2: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cf",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };

    renderRunsList(
      <RunsListClient runs={[committed, committed2]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      `inspectorRunId=${committed.runId}`,
    );

    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();
  });

  it("shows orphan-candidates context banner when filter=orphan-candidates is in the URL", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      "filter=orphan-candidates",
    );

    expect(screen.getByTestId("runs-list-orphan-candidates-filter-banner")).toBeInTheDocument();
    expect(screen.getByText(/orphan-candidates\.json/i)).toBeInTheDocument();
  });

  it("hides orphan-candidates banner when filter= is cleared without a popstate event", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    const view = renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      "filter=orphan-candidates",
    );

    expect(screen.getByTestId("runs-list-orphan-candidates-filter-banner")).toBeInTheDocument();

    runsListSearchParamsHarness.applyHref("/architecture/reviews");
    view.rerender(
      <RunsListSearchParamsRerenderHost>
        <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />
      </RunsListSearchParamsRerenderHost>,
    );

    expect(screen.queryByTestId("runs-list-orphan-candidates-filter-banner")).toBeNull();
  });

  it.each([
    ["q=unmatched", "search"],
    ["q=unmatched&scope=finalized", "search-and-package-scope"],
    ["q=unmatched&filter=recent-failures", "list-context-and-search"],
    ["q=unmatched&scope=finalized&filter=orphan-candidates", "orphan-candidates-and-search"],
  ])("shows only the applicable search recovery notice for %s", (search, expectedNotice) => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    renderRunsList(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
      search,
    );

    const searchNotices = screen.queryAllByTestId(
      /^reviews-hub-(search|search-and-package-scope|list-context-and-search|orphan-candidates-and-search)-filter-empty$/,
    );

    expect(searchNotices).toHaveLength(1);
    expect(searchNotices[0]).toHaveAttribute("data-testid", `reviews-hub-${expectedNotice}-filter-empty`);
  });

  it("shows an empty-table message when the text filter matches no reviews", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    fireEvent.change(screen.getByLabelText(/Filter reviews by name or description/i), {
      target: { value: "nomatch-xyz-123" },
    });

    expect(screen.getByText("No reviews match this filter.")).toBeInTheDocument();
  });

  it("re-sorts rows when sort= URL changes without a popstate event", () => {
    const olderRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000aa",
      description: "Older review",
      createdUtc: "2026-01-10T12:00:00.000Z",
    };
    const newerRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Newer review",
      createdUtc: "2026-01-20T12:00:00.000Z",
    };

    const rowOrder = (): string[] =>
      Array.from(document.querySelectorAll('[data-testid^="runs-row-"]')).map((row) =>
        row.getAttribute("data-testid") ?? "",
      );

    const view = renderRunsList(
      <RunsListClient runs={[olderRun, newerRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    expect(rowOrder()[0]).toBe(`runs-row-${newerRun.runId}`);

    runsListSearchParamsHarness.applyHref("/architecture/reviews?sort=created-asc");
    view.rerender(
      <RunsListSearchParamsRerenderHost>
        <RunsListClient runs={[olderRun, newerRun]} projectId="default" page={1} pageSize={20} totalCount={2} />
      </RunsListSearchParamsRerenderHost>,
    );

    expect(screen.getByTestId("runs-list-sort-created-asc")).toHaveAttribute("aria-current", "page");
    expect(rowOrder()[0]).toBe(`runs-row-${olderRun.runId}`);
  });

  it("omits a review row whose createdUtc is not a valid timestamp", () => {
    const malformedRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cc",
      description: "Malformed timestamp review",
      createdUtc: "not-a-timestamp",
    };

    renderRunsList(
      <RunsListClient
        runs={[malformedRun, sampleRun]}
        projectId="default"
        page={1}
        pageSize={20}
        totalCount={2}
      />,
    );

    expect(screen.queryByTestId(`runs-row-${malformedRun.runId}`)).toBeNull();
    expect(screen.getByTestId(`runs-row-${sampleRun.runId}`)).toBeInTheDocument();
  });
  it("keeps a review whose createdUtc has surrounding whitespace", () => {
    const paddedRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000dd",
      description: "Padded timestamp review",
      createdUtc: " 2026-01-20T12:00:00.000Z",
    };

    const rowOrder = (): string[] =>
      Array.from(document.querySelectorAll('[data-testid^="runs-row-"]')).map((row) =>
        row.getAttribute("data-testid") ?? "",
      );

    renderRunsList(
      <RunsListClient
        runs={[sampleRun, paddedRun]}
        projectId="default"
        page={1}
        pageSize={20}
        totalCount={2}
      />,
    );

    expect(screen.getByTestId(`runs-row-${paddedRun.runId}`)).toBeInTheDocument();
    expect(rowOrder()[0]).toBe(`runs-row-${paddedRun.runId}`);
  });

  it("re-sorts rows when sort= changes via popstate before useSearchParams catches up", () => {
    const olderRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000aa",
      description: "Older review",
      createdUtc: "2026-01-10T12:00:00.000Z",
    };
    const newerRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Newer review",
      createdUtc: "2026-01-20T12:00:00.000Z",
    };

    const rowOrder = (): string[] =>
      Array.from(document.querySelectorAll('[data-testid^="runs-row-"]')).map((row) =>
        row.getAttribute("data-testid") ?? "",
      );

    renderRunsList(
      <RunsListClient runs={[olderRun, newerRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    expect(rowOrder()[0]).toBe(`runs-row-${newerRun.runId}`);

    runsListSearchParamsHarness.state.committedQuery = "sort=created-asc";
    fireEvent.popState(window);

    expect(rowOrder()[0]).toBe(`runs-row-${olderRun.runId}`);
    expect(screen.getByTestId("runs-list-sort-created-asc")).toHaveAttribute("aria-current", "page");
  });

  it("re-applies buyer scope when scope= changes via popstate before useSearchParams catches up", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    const inFlight: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000aa",
      hasGoldenManifest: false,
    };
    const committed: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      hasGoldenManifest: true,
    };

    renderRunsList(
      <RunsListClient runs={[inFlight, committed]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    expect(screen.getByTestId(`runs-row-${inFlight.runId}`)).toBeInTheDocument();
    expect(screen.getByTestId(`runs-row-${committed.runId}`)).toBeInTheDocument();

    runsListSearchParamsHarness.state.committedQuery = "scope=finalized";
    fireEvent.popState(window);

    expect(screen.queryByTestId(`runs-row-${inFlight.runId}`)).toBeNull();
    expect(screen.getByTestId(`runs-row-${committed.runId}`)).toBeInTheDocument();
    expect(screen.getByRole("link", { name: /show:\s*finalized packages/i })).toHaveAttribute("aria-current", "page");
  });

  it("hides orphan-candidates banner when filter= clears via popstate before useSearchParams catches up", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      "filter=orphan-candidates",
    );

    expect(screen.getByTestId("runs-list-orphan-candidates-filter-banner")).toBeInTheDocument();

    runsListSearchParamsHarness.state.committedQuery = "";
    fireEvent.popState(window);

    expect(screen.queryByTestId("runs-list-orphan-candidates-filter-banner")).toBeNull();
  });

  it("closes stale inspector preview when inspectorRunId changes to an unknown run without popstate", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    const view = renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      `inspectorRunId=${sampleRun.runId}`,
    );

    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();

    runsListSearchParamsHarness.applyHref(
      "/architecture/reviews?inspectorRunId=00000000-0000-0000-0000-00000000009999",
    );
    view.rerender(
      <RunsListSearchParamsRerenderHost>
        <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />
      </RunsListSearchParamsRerenderHost>,
    );

    expect(screen.getByTestId("run-inspector-empty")).toBeInTheDocument();
    expect(screen.queryByTestId("run-inspector-preview")).toBeNull();
  });

  it("keeps the inspector open when runs props refresh before useSearchParams catches committed inspectorRunId", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    const view = renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    fireEvent.click(screen.getByTestId(`runs-row-${sampleRun.runId}`));
    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();
    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`inspectorRunId=${sampleRun.runId}`);
    expect(runsListSearchParamsHarness.state.routerQuery).not.toContain("inspectorRunId=");

    const refreshedRuns = [sampleRun, secondRun].map((run) => ({ ...run }));
    view.rerender(
      <RunsListSearchParamsRerenderHost>
        <RunsListClient runs={refreshedRuns} projectId="default" page={1} pageSize={20} totalCount={2} />
      </RunsListSearchParamsRerenderHost>,
    );

    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();
  });

  it("closes the inspector when inspectorRunId URL changes without a popstate event", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    const view = renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      `inspectorRunId=${sampleRun.runId}`,
    );

    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();

    runsListSearchParamsHarness.applyHref("/architecture/reviews");
    view.rerender(
      <RunsListSearchParamsRerenderHost>
        <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />
      </RunsListSearchParamsRerenderHost>,
    );

    expect(screen.getByTestId("run-inspector-empty")).toBeInTheDocument();
    expect(screen.queryByTestId("run-inspector-preview")).toBeNull();
  });

  it("closes the inspector when inspectorRunId is cleared via popstate before useSearchParams catches up", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      `inspectorRunId=${sampleRun.runId}`,
    );

    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();

    runsListSearchParamsHarness.state.committedQuery = "";
    fireEvent.popState(window);

    expect(screen.getByTestId("run-inspector-empty")).toBeInTheDocument();
    expect(screen.queryByTestId("run-inspector-preview")).toBeNull();
  });

  it("switches inspector preview when inspectorRunId changes via popstate before useSearchParams catches up", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    const view = renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      `inspectorRunId=${sampleRun.runId}`,
    );

    const preview = screen.getByTestId("run-inspector-preview");
    expect(preview).toBeInTheDocument();
    expect(within(preview).getByText(sampleRun.description!)).toBeInTheDocument();

    runsListSearchParamsHarness.state.committedQuery = `inspectorRunId=${secondRun.runId}`;
    fireEvent.popState(window);

    const refreshedRuns = [sampleRun, secondRun].map((run) => ({ ...run }));
    view.rerender(
      <RunsListSearchParamsRerenderHost>
        <RunsListClient runs={refreshedRuns} projectId="default" page={1} pageSize={20} totalCount={2} />
      </RunsListSearchParamsRerenderHost>,
    );

    const previewAfterPopstate = screen.getByTestId("run-inspector-preview");
    expect(previewAfterPopstate).toBeInTheDocument();
    expect(within(previewAfterPopstate).getByText(secondRun.description!)).toBeInTheDocument();
    expect(within(previewAfterPopstate).queryByText(sampleRun.description!)).toBeNull();
  });

  it("re-applies compare selection when compareRuns URL changes without a popstate event", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    const view = renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      `compareRuns=${sampleRun.runId},${secondRun.runId}`,
    );

    expect(screen.getByTestId("runs-list-compare-selection-bar")).toBeInTheDocument();
    expect(screen.getByText(/2 reviews selected/i)).toBeInTheDocument();

    runsListSearchParamsHarness.applyHref("/architecture/reviews");
    view.rerender(
      <RunsListSearchParamsRerenderHost>
        <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />
      </RunsListSearchParamsRerenderHost>,
    );

    expect(screen.queryByTestId("runs-list-compare-selection-bar")).toBeNull();
  });

  it("re-applies text filter when q= URL changes without a popstate event", () => {
    const olderRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000aa",
      description: "Older review",
    };
    const newerRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Newer review",
    };

    const view = renderRunsList(
      <RunsListClient runs={[olderRun, newerRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      "q=Older",
    );

    const filterInput = screen.getByLabelText(/Filter reviews by name or description/i);

    expect(filterInput).toHaveValue("Older");
    expect(screen.getByTestId(`runs-row-${olderRun.runId}`)).toBeInTheDocument();
    expect(screen.queryByTestId(`runs-row-${newerRun.runId}`)).toBeNull();

    runsListSearchParamsHarness.applyHref("/architecture/reviews");
    view.rerender(
      <RunsListSearchParamsRerenderHost>
        <RunsListClient runs={[olderRun, newerRun]} projectId="default" page={1} pageSize={20} totalCount={2} />
      </RunsListSearchParamsRerenderHost>,
    );

    expect(filterInput).toHaveValue("");
    expect(screen.getByTestId(`runs-row-${olderRun.runId}`)).toBeInTheDocument();
    expect(screen.getByTestId(`runs-row-${newerRun.runId}`)).toBeInTheDocument();
  });

  it("exposes oldest-first sort as a link with created-asc in the href", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    const oldestFirst = screen.getByTestId("runs-list-sort-created-asc");

    expect(oldestFirst).toHaveAttribute("href", expect.stringContaining("sort=created-asc"));
  });

  it("renders a Next pagination link when more pages exist", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient
        runs={[sampleRun, secondRun]}
        projectId="default"
        page={1}
        pageSize={20}
        totalCount={40}
        nextCursor="cursor-page-2"
      />,
    );

    const nextLink = screen.getByRole("link", { name: "Next" });

    expect(nextLink).toHaveAttribute("href", expect.stringContaining("page=2"));
    expect(nextLink).toHaveAttribute("href", expect.stringContaining("cursor=cursor-page-2"));
  });

  it("updates the filter status line when the text filter narrows the page", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    expect(screen.getByText("2 reviews on this page.")).toBeInTheDocument();

    fireEvent.change(screen.getByLabelText(/Filter reviews by name or description/i), {
      target: { value: "Demo" },
    });

    expect(screen.getByText("Showing 1 of 2 on this page (matches filter)")).toBeInTheDocument();
  });

  it("Escape in the filter field clears the query without closing an open inspector", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    fireEvent.click(screen.getByTestId(`runs-row-${sampleRun.runId}`));
    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();

    const filterInput = screen.getByLabelText(/Filter reviews by name or description/i);
    fireEvent.change(filterInput, { target: { value: "Demo" } });
    fireEvent.keyDown(filterInput, { key: "Escape", code: "Escape" });

    expect(filterInput).toHaveValue("");
    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();
  });

  it("follows scope= URL changes without a popstate event on buyer scope chips", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    const inFlight: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000aa",
      hasGoldenManifest: false,
      description: "In flight review",
    };
    const committed: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      hasGoldenManifest: true,
      description: "Finalized review",
    };

    const view = renderRunsList(
      <RunsListClient runs={[inFlight, committed]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    expect(screen.getByTestId(`runs-row-${inFlight.runId}`)).toBeInTheDocument();
    expect(screen.getByTestId(`runs-row-${committed.runId}`)).toBeInTheDocument();

    runsListSearchParamsHarness.applyHref("/architecture/reviews?scope=finalized");
    view.rerender(
      <RunsListSearchParamsRerenderHost>
        <RunsListClient runs={[inFlight, committed]} projectId="default" page={1} pageSize={20} totalCount={2} />
      </RunsListSearchParamsRerenderHost>,
    );

    expect(screen.queryByTestId(`runs-row-${inFlight.runId}`)).toBeNull();
    expect(screen.getByTestId(`runs-row-${committed.runId}`)).toBeInTheDocument();
    expect(screen.getByRole("link", { name: /show:\s*finalized packages/i })).toHaveAttribute("aria-current", "page");
  });

  it("buyer-polished: in_flight scope hides finalized package rows", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    const inFlight: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000dd",
    };
    const committed: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000ee",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
    };

    renderRunsList(
      <RunsListClient runs={[inFlight, committed]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      "scope=in_flight",
    );

    expect(screen.getByTestId(`runs-row-${inFlight.runId}`)).toBeInTheDocument();
    expect(screen.queryByTestId(`runs-row-${committed.runId}`)).toBeNull();
  });

  it("debounces text filter into the q= URL search param", async () => {
    vi.useFakeTimers();

    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    fireEvent.change(screen.getByLabelText(/Filter reviews by name or description/i), {
      target: { value: "Demo" },
    });

    expect(runsListSearchParamsHarness.state.committedQuery).not.toContain("q=Demo");

    await vi.advanceTimersByTimeAsync(300);

    expect(runsListSearchParamsHarness.state.committedQuery).toContain("q=Demo");

    vi.useRealTimers();
  });

  it("preserves inspectorRunId in debounced q= sync when filter text is typed", async () => {
    vi.useFakeTimers();

    renderRunsList(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
      `inspectorRunId=${sampleRun.runId}`,
    );

    fireEvent.change(screen.getByLabelText(/Filter reviews by name or description/i), {
      target: { value: "Demo" },
    });

    await vi.advanceTimersByTimeAsync(300);

    expect(runsListSearchParamsHarness.state.committedQuery).toContain("q=Demo");
    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`inspectorRunId=${sampleRun.runId}`);

    vi.useRealTimers();
  });

  it("debounced q= sync keeps pending filter text after unrelated sort= URL navigation", async () => {
    vi.useFakeTimers();

    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    const view = renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      "sort=created-asc",
    );

    fireEvent.change(screen.getByLabelText(/Filter reviews by name or description/i), {
      target: { value: "Demo" },
    });

    runsListSearchParamsHarness.applyRouterHref("/architecture/reviews");
    view.rerender(
      <RunsListSearchParamsRerenderHost>
        <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />
      </RunsListSearchParamsRerenderHost>,
    );

    await vi.advanceTimersByTimeAsync(300);

    expect(runsListSearchParamsHarness.state.committedQuery).toContain("q=Demo");
    expect(runsListSearchParamsHarness.state.committedQuery).toContain("sort=created-asc");

    vi.useRealTimers();
  });

  it("does not restore q= after Escape clears the filter before the debounce completes", async () => {
    vi.useFakeTimers();

    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    const filterInput = screen.getByLabelText(/Filter reviews by name or description/i);
    fireEvent.change(filterInput, { target: { value: "Demo" } });
    fireEvent.keyDown(filterInput, { key: "Escape", code: "Escape" });

    await vi.advanceTimersByTimeAsync(300);

    expect(filterInput).toHaveValue("");
    expect(runsListSearchParamsHarness.state.committedQuery).not.toContain("q=Demo");

    vi.useRealTimers();
  });

  it("preserves compareRuns when Escape clears the filter before useSearchParams catches up", async () => {
    vi.useFakeTimers();

    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    fireEvent.click(within(screen.getByTestId(`runs-row-${sampleRun.runId}`)).getByRole("checkbox"));
    fireEvent.click(within(screen.getByTestId(`runs-row-${secondRun.runId}`)).getByRole("checkbox"));

    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`compareRuns=${sampleRun.runId}`);
    expect(runsListSearchParamsHarness.state.routerQuery).not.toContain("compareRuns=");

    const filterInput = screen.getByLabelText(/Filter reviews by name or description/i);
    fireEvent.change(filterInput, { target: { value: "Demo" } });
    fireEvent.keyDown(filterInput, { key: "Escape", code: "Escape" });

    await vi.advanceTimersByTimeAsync(300);

    expect(filterInput).toHaveValue("");
    expect(runsListSearchParamsHarness.state.committedQuery).not.toContain("q=Demo");
    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`compareRuns=${sampleRun.runId}`);
    expect(runsListSearchParamsHarness.state.committedQuery).toContain(secondRun.runId);

    vi.useRealTimers();
  });

  it("clears q= after backspacing the filter empty once the debounce completes", async () => {
    vi.useFakeTimers();

    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    const filterInput = screen.getByLabelText(/Filter reviews by name or description/i);
    fireEvent.change(filterInput, { target: { value: "Demo" } });

    await vi.advanceTimersByTimeAsync(300);

    expect(runsListSearchParamsHarness.state.committedQuery).toContain("q=Demo");

    fireEvent.change(filterInput, { target: { value: "" } });

    await vi.advanceTimersByTimeAsync(300);

    expect(filterInput).toHaveValue("");
    expect(runsListSearchParamsHarness.state.committedQuery).not.toContain("q=Demo");

    vi.useRealTimers();
  });

  it("clears compare replacement notice when compareRuns URL changes without a popstate event", () => {
    const runB: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };
    const runC: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cc",
      description: "Third review",
    };

    const view = renderRunsList(
      <RunsListClient runs={[sampleRun, runB, runC]} projectId="default" page={1} pageSize={20} totalCount={3} />,
    );

    fireEvent.click(within(screen.getByTestId(`runs-row-${sampleRun.runId}`)).getByRole("checkbox"));
    fireEvent.click(within(screen.getByTestId(`runs-row-${runB.runId}`)).getByRole("checkbox"));
    fireEvent.click(within(screen.getByTestId(`runs-row-${runC.runId}`)).getByRole("checkbox"));

    expect(screen.getByText(/only two reviews can be compared/i)).toBeInTheDocument();

    runsListSearchParamsHarness.syncRouterFromCommitted();
    view.rerender(
      <RunsListSearchParamsRerenderHost>
        <RunsListClient runs={[sampleRun, runB, runC]} projectId="default" page={1} pageSize={20} totalCount={3} />
      </RunsListSearchParamsRerenderHost>,
    );
    runsListSearchParamsHarness.applyHref("/architecture/reviews");
    view.rerender(
      <RunsListSearchParamsRerenderHost>
        <RunsListClient runs={[sampleRun, runB, runC]} projectId="default" page={1} pageSize={20} totalCount={3} />
      </RunsListSearchParamsRerenderHost>,
    );

    expect(screen.queryByText(/only two reviews can be compared/i)).toBeNull();
    expect(screen.queryByTestId("runs-list-compare-selection-bar")).toBeNull();
  });

  it("clears compare replacement notice when compareRuns narrows to one id via popstate before useSearchParams catches up", () => {
    const runB: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };
    const runC: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cc",
      description: "Third review",
    };

    render(
      <RunsListClient runs={[sampleRun, runB, runC]} projectId="default" page={1} pageSize={20} totalCount={3} />,
    );

    fireEvent.click(within(screen.getByTestId(`runs-row-${sampleRun.runId}`)).getByRole("checkbox"));
    fireEvent.click(within(screen.getByTestId(`runs-row-${runB.runId}`)).getByRole("checkbox"));
    fireEvent.click(within(screen.getByTestId(`runs-row-${runC.runId}`)).getByRole("checkbox"));

    expect(screen.getByText(/only two reviews can be compared/i)).toBeInTheDocument();

    runsListSearchParamsHarness.state.committedQuery = `compareRuns=${sampleRun.runId}`;
    fireEvent.popState(window);

    expect(screen.queryByText(/only two reviews can be compared/i)).toBeNull();
  });

  it("keeps compareRuns narrowed via popstate when useSearchParams still lists two ids", () => {
    const runB: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    const view = renderRunsList(
      <RunsListClient runs={[sampleRun, runB]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      `compareRuns=${sampleRun.runId},${runB.runId}&inspectorRunId=${sampleRun.runId}`,
    );

    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();
    expect(screen.getByTestId("runs-list-compare-selection-bar")).toBeInTheDocument();

    runsListSearchParamsHarness.state.committedQuery = `compareRuns=${sampleRun.runId}&inspectorRunId=${sampleRun.runId}`;
    runsListSearchParamsHarness.state.routerQuery = `compareRuns=${sampleRun.runId},${runB.runId}&inspectorRunId=${sampleRun.runId}`;

    fireEvent.popState(window);
    view.rerender(
      <RunsListSearchParamsRerenderHost>
        <RunsListClient runs={[sampleRun, runB]} projectId="default" page={1} pageSize={20} totalCount={2} />
      </RunsListSearchParamsRerenderHost>,
    );

    expect(screen.getByTestId("run-inspector-preview")).toBeInTheDocument();
    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`inspectorRunId=${sampleRun.runId}`);
    expect(screen.getByText(/1 review selected/i)).toBeInTheDocument();
    expect(within(screen.getByTestId(`runs-row-${sampleRun.runId}`)).getByRole("checkbox")).toBeChecked();
    expect(within(screen.getByTestId(`runs-row-${runB.runId}`)).getByRole("checkbox")).not.toBeChecked();
  });

  it("shows a replacement notice when a third compare checkbox is selected", () => {
    const runB: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };
    const runC: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cc",
      description: "Third review",
    };

    render(
      <RunsListClient runs={[sampleRun, runB, runC]} projectId="default" page={1} pageSize={20} totalCount={3} />,
    );

    fireEvent.click(within(screen.getByTestId(`runs-row-${sampleRun.runId}`)).getByRole("checkbox"));
    fireEvent.click(within(screen.getByTestId(`runs-row-${runB.runId}`)).getByRole("checkbox"));
    fireEvent.click(within(screen.getByTestId(`runs-row-${runC.runId}`)).getByRole("checkbox"));

    expect(
      screen.getByText(/only two reviews can be compared/i),
    ).toBeInTheDocument();
    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`compareRuns=${runB.runId}`);
    expect(runsListSearchParamsHarness.state.committedQuery).toContain(runC.runId);
    expect(runsListSearchParamsHarness.state.committedQuery).not.toContain(sampleRun.runId);
  });

  it("buyer-polished: active text filter switches from card layout to the work-queue table", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    const committed: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cc",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
      description: "Alpha package",
    };
    const committed2: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000cf",
      hasFindingsSnapshot: true,
      hasGoldenManifest: true,
      description: "Beta package",
    };

    render(<RunsListClient runs={[committed, committed2]} projectId="default" page={1} pageSize={20} totalCount={2} />);

    expect(screen.getByRole("heading", { name: /finalized architecture reviews/i })).toBeInTheDocument();
    expect(screen.queryByTestId("runs-queue-committed")).toBeNull();

    fireEvent.change(screen.getByLabelText(/Search reviews by title or description/i), {
      target: { value: "Alpha" },
    });

    expect(screen.queryByRole("heading", { name: /finalized architecture reviews/i })).toBeNull();
    expect(screen.getByTestId("runs-queue-committed")).toBeInTheDocument();
  });

  it("keeps the inspector empty when inspectorRunId does not match a row on the page", () => {
    renderRunsList(
      <RunsListClient runs={[sampleRun]} projectId="default" page={1} pageSize={20} totalCount={1} />,
      "inspectorRunId=00000000-0000-0000-0000-00000000009999",
    );

    expect(screen.getByTestId("run-inspector-empty")).toBeInTheDocument();
    expect(screen.queryByTestId("run-inspector-preview")).toBeNull();
  });

  it("preserves q= and sort= in the Previous pagination link on page 2", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient
        runs={[sampleRun, secondRun]}
        projectId="default"
        page={2}
        pageSize={20}
        totalCount={40}
      />,
      "q=Demo&sort=created-asc",
    );

    const previousLink = screen.getByRole("link", { name: /previous/i });

    expect(previousLink).toHaveAttribute("href", expect.stringContaining("q=Demo"));
    expect(previousLink).toHaveAttribute("href", expect.stringContaining("sort=created-asc"));
    expect(previousLink).toHaveAttribute("href", expect.stringContaining("page=1"));
    expect(previousLink.getAttribute("href")).not.toContain("cursor=");
  });

  it("preserves pending text filter in the Previous pagination link on page 2 before q= debounce completes", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient
        runs={[sampleRun, secondRun]}
        projectId="default"
        page={2}
        pageSize={20}
        totalCount={40}
      />,
      "sort=created-asc",
    );

    fireEvent.change(screen.getByLabelText(/Filter reviews by name or description/i), {
      target: { value: "Demo" },
    });

    const previousLink = screen.getByRole("link", { name: /previous/i });

    expect(previousLink).toHaveAttribute("href", expect.stringContaining("q=Demo"));
    expect(previousLink).toHaveAttribute("href", expect.stringContaining("sort=created-asc"));
  });

  it("preserves compareRuns in the Next pagination link when useSearchParams lags committed compareRuns", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient
        runs={[sampleRun, secondRun]}
        projectId="default"
        page={1}
        pageSize={20}
        totalCount={40}
        nextCursor="cursor-page-2"
      />,
    );

    fireEvent.click(within(screen.getByTestId(`runs-row-${sampleRun.runId}`)).getByRole("checkbox"));
    fireEvent.click(within(screen.getByTestId(`runs-row-${secondRun.runId}`)).getByRole("checkbox"));

    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`compareRuns=${sampleRun.runId}`);
    expect(runsListSearchParamsHarness.state.committedQuery).toContain(secondRun.runId);
    expect(runsListSearchParamsHarness.state.routerQuery).not.toContain("compareRuns=");

    const nextLink = screen.getByRole("link", { name: "Next" });

    expect(nextLink.getAttribute("href")).toContain(`compareRuns=${sampleRun.runId}`);
    expect(nextLink.getAttribute("href")).toContain(secondRun.runId);
  });

  it("preserves pending text filter in the Next pagination link before q= debounce completes", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient
        runs={[sampleRun, secondRun]}
        projectId="default"
        page={1}
        pageSize={20}
        totalCount={40}
        nextCursor="cursor-page-2"
      />,
    );

    fireEvent.change(screen.getByLabelText(/Filter reviews by name or description/i), {
      target: { value: "Demo" },
    });

    const nextLink = screen.getByRole("link", { name: "Next" });

    expect(nextLink).toHaveAttribute("href", expect.stringContaining("q=Demo"));
  });

  it("preserves pending text filter in sort href before q= debounce completes", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    fireEvent.change(screen.getByLabelText(/Filter reviews by name or description/i), {
      target: { value: "Demo" },
    });

    const oldestFirst = screen.getByTestId("runs-list-sort-created-asc");

    expect(oldestFirst).toHaveAttribute("href", expect.stringContaining("q=Demo"));
  });

  it("writes inspectorRunId from useSearchParams when window.location.search lags after soft navigation", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    const view = renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      "q=Demo&staleToolbar=q-old",
    );

    runsListSearchParamsHarness.applyRouterHref("/architecture/reviews?q=Demo");
    runsListSearchParamsHarness.state.committedQuery = "q=Demo&staleToolbar=q-old";

    view.rerender(
      <RunsListSearchParamsRerenderHost>
        <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />
      </RunsListSearchParamsRerenderHost>,
    );

    fireEvent.click(screen.getByTestId(`runs-row-${sampleRun.runId}`));

    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`inspectorRunId=${sampleRun.runId}`);
    expect(runsListSearchParamsHarness.state.committedQuery).toContain("q=Demo");
    expect(runsListSearchParamsHarness.state.committedQuery).not.toContain("staleToolbar");
    expect(runsListSearchParamsHarness.state.committedQuery).not.toContain("q-old");
  });

  it("preserves pending text filter in inspectorRunId URL sync before q= debounce completes", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    fireEvent.change(screen.getByLabelText(/Filter reviews by name or description/i), {
      target: { value: "Demo" },
    });
    fireEvent.click(screen.getByTestId(`runs-row-${sampleRun.runId}`));

    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`inspectorRunId=${sampleRun.runId}`);
    expect(runsListSearchParamsHarness.state.committedQuery).toContain("q=Demo");
  });

  it("preserves pending text filter in compareRuns URL sync before q= debounce completes", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    fireEvent.change(screen.getByLabelText(/Filter reviews by name or description/i), {
      target: { value: "Demo" },
    });
    fireEvent.click(within(screen.getByTestId(`runs-row-${sampleRun.runId}`)).getByRole("checkbox"));

    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`compareRuns=${sampleRun.runId}`);
    expect(runsListSearchParamsHarness.state.committedQuery).toContain("q=Demo");
  });

  it("preserves q= and sort= in the Next pagination link", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient
        runs={[sampleRun, secondRun]}
        projectId="default"
        page={1}
        pageSize={20}
        totalCount={40}
        nextCursor="cursor-page-2"
      />,
      "q=Demo&sort=created-asc",
    );

    const nextLink = screen.getByRole("link", { name: "Next" });

    expect(nextLink).toHaveAttribute("href", expect.stringContaining("q=Demo"));
    expect(nextLink).toHaveAttribute("href", expect.stringContaining("sort=created-asc"));
    expect(nextLink).toHaveAttribute("href", expect.stringContaining("page=2"));
    expect(nextLink).toHaveAttribute("href", expect.stringContaining("cursor=cursor-page-2"));
  });

  it("keeps cursor and pending q= on the Next link when the text filter matches no rows on this page", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient
        runs={[sampleRun, secondRun]}
        projectId="default"
        page={1}
        pageSize={20}
        totalCount={40}
        nextCursor="cursor-page-2"
      />,
    );

    fireEvent.change(screen.getByLabelText(/Filter reviews by name or description/i), {
      target: { value: "nomatch" },
    });

    expect(screen.getByText("No reviews match this filter.")).toBeInTheDocument();

    const nextLink = screen.getByRole("link", { name: "Next" });

    expect(nextLink).toHaveAttribute("href", expect.stringContaining("q=nomatch"));
    expect(nextLink).toHaveAttribute("href", expect.stringContaining("cursor=cursor-page-2"));
    expect(nextLink).toHaveAttribute("href", expect.stringContaining("page=2"));
  });

          it("preserves committed filter= when compareRuns is toggled while useSearchParams lags orphan context", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      "filter=orphan-candidates",
    );

    runsListSearchParamsHarness.applyRouterHref("/architecture/reviews");
    runsListSearchParamsHarness.state.committedQuery = "filter=orphan-candidates";

    fireEvent.click(within(screen.getByTestId(`runs-row-${sampleRun.runId}`)).getByRole("checkbox"));

    expect(runsListSearchParamsHarness.state.committedQuery).toContain("filter=orphan-candidates");
    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`compareRuns=${sampleRun.runId}`);
  });

  it("preserves filter=orphan-candidates when Escape clears q= before useSearchParams catches up", async () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      "filter=orphan-candidates&q=Demo",
    );

    runsListSearchParamsHarness.applyRouterHref("/architecture/reviews?filter=orphan-candidates");

    const filterInput = screen.getByLabelText(/Filter reviews by name or description/i);
    fireEvent.keyDown(filterInput, { key: "Escape", code: "Escape" });

    expect(runsListSearchParamsHarness.state.committedQuery).toContain("filter=orphan-candidates");
    expect(runsListSearchParamsHarness.state.committedQuery).not.toContain("q=Demo");
  });

  it("preserves committed page= in sort chip href when useSearchParams lags on page 2", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient
        runs={[sampleRun, secondRun]}
        projectId="default"
        page={2}
        pageSize={20}
        totalCount={40}
      />,
      "page=2&cursor=cursor-page-2",
    );

    runsListSearchParamsHarness.applyRouterHref("/architecture/reviews?page=1");
    runsListSearchParamsHarness.state.committedQuery = "page=2&cursor=cursor-page-2&sort=created-asc";
    fireEvent.popState(window);

    const oldestFirst = screen.getByTestId("runs-list-sort-created-asc");

    expect(oldestFirst).toHaveAttribute("href", expect.stringContaining("sort=created-asc"));
    expect(oldestFirst).toHaveAttribute("href", expect.stringContaining("page=2"));
    expect(oldestFirst).toHaveAttribute("href", expect.stringContaining("cursor=cursor-page-2"));
  });

it("preserves committed filter= in buyer scope chip href when useSearchParams lags after scope navigation", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
      "filter=orphan-candidates",
    );

    runsListSearchParamsHarness.applyRouterHref("/architecture/reviews");
    runsListSearchParamsHarness.state.committedQuery = "filter=orphan-candidates&scope=finalized";
    fireEvent.popState(window);

    const finalizedScope = screen.getByRole("link", { name: /show:\s*finalized packages/i });

    expect(finalizedScope).toHaveAttribute("href", expect.stringContaining("filter=orphan-candidates"));
    expect(finalizedScope).toHaveAttribute("href", expect.stringContaining("scope=finalized"));
  });

it("preserves committed scope= in the Previous pagination link when useSearchParams lags after scope navigation", () => {
    buyerPolishedShellVitestOverride.value = true;
    runsListWorkspaceModeHarness.mode = "guided";

    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient
        runs={[sampleRun, secondRun]}
        projectId="default"
        page={2}
        pageSize={20}
        totalCount={40}
      />,
      "page=2",
    );

    runsListSearchParamsHarness.state.committedQuery = "page=2&scope=finalized";
    fireEvent.popState(window);

    const previousLink = screen.getByRole("link", { name: /previous/i });

    expect(previousLink).toHaveAttribute("href", expect.stringContaining("scope=finalized"));
    expect(previousLink).toHaveAttribute("href", expect.stringContaining("page=1"));
  });

  it("preserves committed sort= in the Next pagination link when useSearchParams lags after sort navigation", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    renderRunsList(
      <RunsListClient
        runs={[sampleRun, secondRun]}
        projectId="default"
        page={1}
        pageSize={20}
        totalCount={40}
        nextCursor="cursor-page-2"
      />,
    );

    runsListSearchParamsHarness.state.committedQuery = "sort=created-asc";
    fireEvent.popState(window);

    const nextLink = screen.getByRole("link", { name: "Next" });

    expect(nextLink).toHaveAttribute("href", expect.stringContaining("sort=created-asc"));
    expect(nextLink).toHaveAttribute("href", expect.stringContaining("page=2"));
    expect(nextLink).toHaveAttribute("href", expect.stringContaining("cursor=cursor-page-2"));
  });

  it("preserves committed cursor when compareRuns is toggled while useSearchParams lags pagination", () => {
    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    runsListSearchParamsHarness.state.routerQuery = "page=1";
    runsListSearchParamsHarness.state.committedQuery = "page=2&cursor=cursor-page-2";

    render(
      <RunsListClient
        runs={[sampleRun, secondRun]}
        projectId="default"
        page={2}
        pageSize={20}
        totalCount={40}
        nextCursor="cursor-page-2"
      />,
    );

    fireEvent.click(within(screen.getByTestId(`runs-row-${sampleRun.runId}`)).getByRole("checkbox"));
    fireEvent.click(within(screen.getByTestId(`runs-row-${secondRun.runId}`)).getByRole("checkbox"));

    expect(runsListSearchParamsHarness.state.committedQuery).toContain("cursor=cursor-page-2");
    expect(runsListSearchParamsHarness.state.committedQuery).toContain("page=2");
    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`compareRuns=${sampleRun.runId}`);
    expect(runsListSearchParamsHarness.state.committedQuery).toContain(secondRun.runId);
  });

  it("preserves compareRuns in debounced q= sync when compare was toggled before useSearchParams catches up", async () => {
    vi.useFakeTimers();

    const secondRun: RunSummary = {
      ...sampleRun,
      runId: "00000000-0000-0000-0000-0000000000bb",
      description: "Second review",
    };

    render(
      <RunsListClient runs={[sampleRun, secondRun]} projectId="default" page={1} pageSize={20} totalCount={2} />,
    );

    fireEvent.click(within(screen.getByTestId(`runs-row-${sampleRun.runId}`)).getByRole("checkbox"));
    fireEvent.click(within(screen.getByTestId(`runs-row-${secondRun.runId}`)).getByRole("checkbox"));

    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`compareRuns=${sampleRun.runId}`);
    expect(runsListSearchParamsHarness.state.routerQuery).not.toContain("compareRuns=");

    fireEvent.change(screen.getByLabelText(/Filter reviews by name or description/i), {
      target: { value: "Demo" },
    });

    await vi.advanceTimersByTimeAsync(300);

    expect(runsListSearchParamsHarness.state.committedQuery).toContain(`compareRuns=${sampleRun.runId}`);
    expect(runsListSearchParamsHarness.state.committedQuery).toContain(secondRun.runId);
    expect(runsListSearchParamsHarness.state.committedQuery).toContain("q=Demo");

    vi.useRealTimers();
  });
});
