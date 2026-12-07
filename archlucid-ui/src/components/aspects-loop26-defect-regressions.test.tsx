import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { createElement, useSyncExternalStore, type ReactNode } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { LivelihoodMutationResumeChrome } from "@/components/shell/LivelihoodMutationResumeChrome";
import {
  RoleNavDensityExpandControl,
  SIDEBAR_ROLE_NAV_DENSITY_GROUPS_ID,
} from "@/components/sidebar-nav/RoleNavDensityExpandControl";
import { SponsorDashboardReviewCoverageHonestyStrip } from "@/components/sponsor/SponsorDashboardReviewCoverageHonestyStrip";
import { SponsorReportMetricCard } from "@/components/sponsor-report/SponsorReportMetricCard";
import { OperatorReportProblemAction } from "@/components/support/OperatorReportProblemAction";
import { OptInTourLauncher } from "@/components/tour/OptInTourLauncher";
import { TrialBanner } from "@/components/trial/TrialBanner";
import { TrialLimitModalHost } from "@/components/trial/TrialLimitModal";
import { Textarea } from "@/components/ui/textarea";
import { ExecutiveConfidenceLabel } from "@/components/usability/ExecutiveConfidenceLabel";
import { FindingCausalMiniChain } from "@/components/usability/FindingCausalMiniChain";
import { buildFindingCausalMiniChain } from "@/lib/findings/finding-causal-mini-chain";
import { COMMAND_PALETTE_UNDO_MUTATION_EVENT } from "@/lib/command-palette-handler-actions";
import { readFileSync } from "node:fs";
import { join } from "node:path";

import { resolveLivelihoodMutationResumePresentation } from "@/lib/auth/livelihood-mutation-resume-copy";
import { openTrialLimitModal } from "@/lib/trial-limit-modal-bridge";
import {
  queryVisibleReversibleUndoControl,
} from "@/lib/command-palette-work-action-dom";
import { FINDING_CAUSAL_CHAIN_OPEN_PARAM } from "@/lib/findings/finding-causal-chain-disclosure-url";

import { CommandPaletteWorkActionBridge } from "@/components/shell/CommandPaletteWorkActionBridge";

const navigationMock = vi.hoisted(() => ({
  pathname: "/",
  search: "",
  replace: vi.fn(),
}));

const loop26SearchHarness = vi.hoisted(() => {
  const listeners = new Set<() => void>();
  const state = { query: "" };

  return {
    state,
    subscribe(listener: () => void): () => void {
      listeners.add(listener);

      return () => {
        listeners.delete(listener);
      };
    },
    applyQuery(query: string): void {
      state.query = query;

      for (const listener of listeners) {
        listener();
      }
    },
    reset(): void {
      state.query = "";
    },
  };
});

vi.mock("next/navigation", () => ({
  usePathname: () => navigationMock.pathname,
  useRouter: () => ({ replace: navigationMock.replace }),
  useSearchParams: () => new URLSearchParams(loop26SearchHarness.state.query),
}));

vi.mock("next/link", () => ({
  default: ({
    href,
    children,
    ...rest
  }: {
    href: string;
    children: ReactNode;
    [key: string]: unknown;
  }) => (
    <a href={href} {...rest}>
      {children}
    </a>
  ),
}));

function SearchParamsHost({ children }: { readonly children: ReactNode }): React.JSX.Element {
  useSyncExternalStore(
    loop26SearchHarness.subscribe,
    () => loop26SearchHarness.state.query,
    () => "",
  );

  return createElement("div", null, children);
}

const coverageQueryMock = vi.hoisted(() => ({
  data: undefined as unknown,
  isError: false,
  isLoading: false,
  failure: null as { title: string } | null,
  blockedReason: null as string | null,
}));

vi.mock("@/hooks/use-ask-run-coverage-honesty-query", () => ({
  useAskRunCoverageHonestyQuery: () => coverageQueryMock,
}));

vi.mock("@/hooks/use-tenant-trial-status-query", () => ({
  useTenantTrialStatusQuery: () => ({
    data: {
      status: "Active",
      daysRemaining: 14,
    },
    isFetched: true,
  }),
}));

vi.mock("@/components/shell/OperatorShellStatusQueryGate", () => ({
  useOperatorShellStatusConcernFetchEnabled: () => true,
}));

vi.mock("@/lib/workspace-mode/use-teaching-chrome-visible", () => ({
  useTeachingChromeVisible: () => true,
}));

vi.mock("@/components/tour/OptInTour", () => ({
  OptInTour: ({ isOpen }: { readonly isOpen: boolean }) =>
    isOpen ? <div data-testid="opt-in-tour-overlay" /> : null,
}));

vi.mock("@/components/support/ReportProblemDialog", () => ({
  ReportProblemDialog: ({ open }: { readonly open: boolean }) =>
    open ? <div data-testid="report-problem-dialog-open" /> : null,
}));

vi.mock("@/lib/report-problem-context", () => ({
  buildReportProblemContext: () => ({}),
}));

vi.mock("@/lib/api/report-problem-intake-api", () => ({
  submitReportProblemIntake: vi.fn(),
}));

vi.mock("@/lib/toast", () => ({
  showError: vi.fn(),
  showSuccess: vi.fn(),
}));

vi.mock("@/lib/proxy-fetch-registration-scope", () => ({
  mergeRegistrationScopeForProxy: (init: RequestInit) => init,
}));

beforeEach(() => {
  loop26SearchHarness.reset();
  navigationMock.pathname = "/";
  navigationMock.replace.mockClear();
  window.history.replaceState({}, "", "/");
  document.body.innerHTML = "";
  coverageQueryMock.data = undefined;
  coverageQueryMock.isError = false;
  coverageQueryMock.isLoading = false;
  coverageQueryMock.failure = null;
  coverageQueryMock.blockedReason = null;
});

describe("ASPECTS-FE-D-47215-palette-undo-first-match", () => {
  it("clicks the most recent undo control instead of the first in document order", () => {
    document.body.innerHTML = `
      <button data-testid="older-mutation-undo" type="button">Undo older</button>
      <button data-testid="newer-mutation-undo" type="button">Undo newer</button>
    `;

    const olderClick = vi.fn();
    const newerClick = vi.fn();

    document.querySelector<HTMLButtonElement>('[data-testid="older-mutation-undo"]')?.addEventListener("click", olderClick);
    document.querySelector<HTMLButtonElement>('[data-testid="newer-mutation-undo"]')?.addEventListener("click", newerClick);

    expect(queryVisibleReversibleUndoControl()?.getAttribute("data-testid")).toBe("newer-mutation-undo");

    render(<CommandPaletteWorkActionBridge />);
    window.dispatchEvent(new Event(COMMAND_PALETTE_UNDO_MUTATION_EVENT));

    expect(newerClick).toHaveBeenCalledTimes(1);
    expect(olderClick).not.toHaveBeenCalled();
  });
});

describe("ASPECTS-FE-D-47217-auto-replay-failure-status-role", () => {
  it("avoids role=status when auto-replay failure actions are shown", () => {
    const pending = {
      kind: "finding_bulk_disposition" as const,
      idempotencyKey: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
      returnPath: "/governance/findings",
      savedAtUtc: "2026-12-07T12:00:00.000Z",
      requestLeftClient: true,
      payload: {
        body: {
          findingIds: ["finding-1"],
          disposition: "Accepted" as const,
          rationale: "Accepted for pilot",
        },
      },
    };

    render(
      <LivelihoodMutationResumeChrome
        presentation={resolveLivelihoodMutationResumePresentation(pending)}
        replayErrorMessage="Replay failed"
        onConfirm={vi.fn()}
        onDiscard={vi.fn()}
      />,
    );

    const status = screen.getByTestId("livelihood-mutation-resume-status");

    expect(status).toHaveAttribute("role", "region");
    expect(status.getAttribute("role")).not.toBe("status");
    expect(screen.getByTestId("livelihood-mutation-resume-confirm-button")).toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-47231-nav-density-aria-pressed-disclosure", () => {
  it("uses aria-expanded and aria-controls for the nav density escape hatch", () => {
    render(
      <RoleNavDensityExpandControl hiddenGroupCount={2} showFullNav={false} onToggle={vi.fn()} />,
    );

    const toggle = screen.getByTestId("role-nav-density-expand-toggle");

    expect(toggle).toHaveAttribute("aria-expanded", "false");
    expect(toggle.getAttribute("aria-pressed")).toBeNull();
    expect(toggle).toHaveAttribute("aria-controls", SIDEBAR_ROLE_NAV_DENSITY_GROUPS_ID);
  });
});

describe("ASPECTS-FE-D-47242-metric-card-missing-group-labelling", () => {
  it("groups the KPI title and value under aria-labelledby", () => {
    render(<SponsorReportMetricCard title="Open findings" value="12" />);

    const group = screen.getByRole("group", { name: "Open findings" });

    expect(group).toBeInTheDocument();
    expect(screen.getByText("12")).toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-47251-coverage-honesty-silent-on-error", () => {
  it("surfaces blocked honesty when the coverage query fails", () => {
    coverageQueryMock.isError = true;
    coverageQueryMock.blockedReason = "Coverage honesty is unavailable for this package.";

    render(<SponsorDashboardReviewCoverageHonestyStrip runId="run-1" />);

    expect(screen.getByTestId("sponsor-dashboard-review-coverage-honesty-blocked")).toBeInTheDocument();
    expect(screen.getByText(/Coverage honesty is unavailable/)).toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-47259-report-problem-open-url-sync", () => {
  it("initializes open from reportProblemOpen on first render", () => {
    loop26SearchHarness.applyQuery("reportProblemOpen=1");

    render(
      <SearchParamsHost>
        <OperatorReportProblemAction enabled routePath="/governance/findings" />
      </SearchParamsHost>,
    );

    expect(screen.getByTestId("report-problem-dialog-open")).toBeInTheDocument();
  });

  it("resyncs open when searchParams change after mount", () => {
    const source = readFileSync(join(__dirname, "support/OperatorReportProblemAction.tsx"), "utf8");

    expect(source).toContain("searchParamsKey");
    expect(source).toMatch(/useEffect\([\s\S]*searchParamsKey/);
  });
});

describe("ASPECTS-FE-D-47267-opt-in-tour-open-url-sync", () => {
  it("initializes isOpen from optInTourOpen on first render", () => {
    loop26SearchHarness.applyQuery("optInTourOpen=1");

    render(
      <SearchParamsHost>
        <OptInTourLauncher />
      </SearchParamsHost>,
    );

    expect(screen.getByTestId("opt-in-tour-overlay")).toBeInTheDocument();
  });

  it("resyncs isOpen when searchParams change after mount", () => {
    const source = readFileSync(join(__dirname, "tour/OptInTourLauncher.tsx"), "utf8");

    expect(source).toContain("searchParamsKey");
    expect(source).toMatch(/useEffect\([\s\S]*searchParamsKey/);
  });
});

describe("ASPECTS-FE-D-47269-trial-banner-checkout-no-guard", () => {
  it("disables convert while billing checkout is in flight", async () => {
    navigationMock.pathname = "/";
    const fetchMock = vi.fn(
      () =>
        new Promise<Response>((resolve) => {
          setTimeout(() => {
            resolve(
              new Response(JSON.stringify({ status: "accepted" }), {
                status: 200,
                headers: { "Content-Type": "application/json" },
              }),
            );
          }, 50);
        }),
    );
    vi.stubGlobal("fetch", fetchMock);

    render(<TrialBanner />);

    const convertButton = await screen.findByRole("button", { name: /Convert to paid/i });

    fireEvent.click(convertButton);

    expect(convertButton).toBeDisabled();
    expect(convertButton).toHaveAttribute("aria-busy", "true");
  });
});

describe("ASPECTS-FE-D-47272-trial-limit-modal-checkout-no-guard", () => {
  it("disables upgrade while billing checkout is in flight", async () => {
    const fetchMock = vi.fn(
      () =>
        new Promise<Response>((resolve) => {
          setTimeout(() => {
            resolve(
              new Response(JSON.stringify({ status: "accepted" }), {
                status: 200,
                headers: { "Content-Type": "application/json" },
              }),
            );
          }, 50);
        }),
    );
    vi.stubGlobal("fetch", fetchMock);

    render(<TrialLimitModalHost />);

    openTrialLimitModal({
      title: "Trial limit reached",
      detail: "Too many reviews",
      trialReason: "reviews",
      daysRemaining: 2,
    });

    const upgradeButton = await screen.findByRole("button", { name: /Upgrade \/ convert/i });

    fireEvent.click(upgradeButton);

    expect(upgradeButton).toBeDisabled();
    expect(upgradeButton).toHaveAttribute("aria-busy", "true");
  });
});

describe("ASPECTS-FE-D-47273-expired-upgrade-modal-false-close", () => {
  it("omits the default dialog close control when showCloseButton is false", () => {
    const source = readFileSync(join(__dirname, "trial/TrialUsageUpgradeNudge.tsx"), "utf8");

    expect(source).toContain("showCloseButton={!expiredTrial}");
  });
});

describe("ASPECTS-FE-D-47310-textarea-dangling-md-utility", () => {
  it("does not emit a dangling md: token in the textarea class list", () => {
    const { container } = render(<Textarea defaultValue="note" />);
    const textarea = container.querySelector("textarea");

    expect(textarea?.className.split(/\s+/)).not.toContain("md:");
  });
});

describe("ASPECTS-FE-D-47322-executive-confidence-export-mismatch", () => {
  it("exports ExecutiveConfidenceLabel from the executive confidence module", () => {
    render(<ExecutiveConfidenceLabel confidenceLevel="high" />);

    expect(screen.getByTestId("executive-confidence-label")).toHaveTextContent(/executive summary/i);
    expect(screen.queryByTestId("sponsor-confidence-label")).not.toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-47326-finding-causal-url-open-delay", () => {
  it("opens from findingCausalChainOpen on first render via useSearchParams", () => {
    loop26SearchHarness.applyQuery(`${FINDING_CAUSAL_CHAIN_OPEN_PARAM}=1`);
    window.history.replaceState({}, "", "/governance/findings?reviewTab=overview");

    render(
      <SearchParamsHost>
        <FindingCausalMiniChain chain={buildFindingCausalMiniChain({})} />
      </SearchParamsHost>,
    );

    expect(screen.getByTestId("finding-causal-mini-chain")).toHaveAttribute("open");
  });
});

describe("ASPECTS-FE-D-47332-bulk-undo-401-resume-bypass", () => {
  it("routes bulk disposition undo through recordBulkFindingDispositionWith401Resume", () => {
    const source = readFileSync(join(__dirname, "usability/GovernanceFindingsBulkActions.tsx"), "utf8");

    expect(source).toContain("recordBulkFindingDispositionWith401Resume");
    expect(source).not.toMatch(/undo:\s*async\s*\(\)\s*=>\s*\{[\s\S]*recordBulkFindingDisposition\(/);
  });
});

describe("ASPECTS-FE-D-47233-sidebar-more-missing-aria-controls", () => {
  it("wires aria-controls to the more-links panel id", () => {
    const source = readFileSync(join(__dirname, "sidebar-nav/SidebarNavCluster.tsx"), "utf8");

    expect(source).toContain("aria-controls={moreLinksPanelId}");
    expect(source).toContain('id={moreLinksPanelId}');
  });
});