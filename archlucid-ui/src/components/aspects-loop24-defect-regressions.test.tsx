import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import type { ReactElement } from "react";
import { describe, expect, it, vi } from "vitest";

import type { OperatorHomeRunsDashboardModel } from "@/app/(operator)/_sections/operator-home-runs-dashboard-model";
import { InviteeFirstOrientationPanel } from "@/components/operator/InviteeFirstOrientationPanel";
import { OperatorLayeredConnectivityError } from "@/components/operator/OperatorLayeredConnectivityError";
import { OperatorShellSignInRequired } from "@/components/operator/OperatorShellSignInRequired";
import { OperatorTaskSuccessTile } from "@/components/operator/OperatorTaskSuccessTile";
import { TenantBrandCssVarsProvider } from "@/components/operator/TenantBrandCssVarsProvider";
import { OperatorHomeWorkspaceMetricsStrip } from "@/components/operator-home/OperatorHomeWorkspaceMetricsStrip";
import { RunsDashboardPanelTable } from "@/components/operator-home/RunsDashboardPanelTable";
import { CloudPlatformScopePanel } from "@/components/preferences/CloudPlatformScopePanel";
import { ProductLinePlaygroundClient } from "@/components/product-line/ProductLinePlaygroundClient";
import {
  BUYER_RUNS_DASHBOARD_NO_APPROVED_PACKAGES,
  BUYER_RUNS_DASHBOARD_NO_UNDER_MONITORING_PACKAGES,
} from "@/lib/buyer/buyer-polish-copy";
import { DEFAULT_CLOUD_PLATFORM_SCOPE } from "@/lib/cloud-platform-scope-storage";
import { wouldLeaveNoVisibleCloudProviders } from "@/lib/cloud-platform-scope-validation";
import {
  applyTenantBrandCssVars,
  clearTenantBrandCssVars,
} from "@/lib/design-tokens-brand";
import { SECURENOW_SUPPORTED_CLOUD_PROVIDERS } from "@/lib/product-line/securenow-cloud-platform-policy";
import { readProductLineCookie } from "@/lib/product-line/product-line-storage";

const navigationHoisted = vi.hoisted(() => ({
  pathname: "/architecture/reviews",
  searchParams: new URLSearchParams("tab=attention"),
}));

vi.mock("next/navigation", () => ({
  usePathname: () => navigationHoisted.pathname,
  useRouter: () => ({ replace: vi.fn(), push: vi.fn(), refresh: vi.fn() }),
  useSearchParams: () => navigationHoisted.searchParams,
}));

vi.mock("next/link", () => ({
  default: ({
    href,
    children,
    ...rest
  }: {
    href: string;
    children: React.ReactNode;
    [key: string]: unknown;
  }) => (
    <a href={href} {...rest}>
      {children}
    </a>
  ),
}));

vi.mock("@/hooks/use-finish-setup-readiness-context", () => ({
  useFinishSetupReadinessContext: () => ({
    phase: "ready",
    readyCount: 1,
    totalCount: 1,
  }),
}));

vi.mock("@/hooks/use-operator-attention-summary", () => ({
  useOperatorAttentionSummary: () => ({
    summaries: [{ partition: "awaiting-approval", totalCount: 1 }],
    surfaceCounts: {},
  }),
}));

vi.mock("@/hooks/use-operator-task-success-rates-query", () => ({
  useOperatorTaskSuccessRatesQuery: () => ({
    data: {
      firstSessionCompletedTotal: 3,
      firstRunCommittedTotal: 2,
      firstRunCommittedPerSessionRatio: 0.66,
      windowNote: "Process lifetime counters",
    },
    isPending: false,
    isError: false,
  }),
}));

vi.mock("@/components/operator/InviteeFirstScreenSpecimen", () => ({
  InviteeFirstScreenSpecimen: () => <div data-testid="invitee-first-screen-specimen-stub" />,
}));

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: () => true,
  };
});

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
  useProductionEvalChrome: () => true,
}));

vi.mock("@/components/ui/tabs", () => ({
  TabsContent: ({
    children,
    "data-testid": testId,
  }: {
    children: React.ReactNode;
    "data-testid"?: string;
  }) => <div data-testid={testId}>{children}</div>,
}));

const brandingPresentation = vi.hoisted(() => ({
  value: null as {
    isProductBrand: boolean;
    usesTenantVisualBrand: boolean;
    colors: { primary: string };
  } | null,
}));

vi.mock("@/hooks/use-tenant-branding-presentation-query", () => ({
  useTenantBrandingPresentationQuery: () => ({ data: brandingPresentation.value }),
}));

const productLinePlaygroundState = vi.hoisted(() => ({
  productLine: "security" as "architecture" | "security",
  assignmentOverrides: {} as Readonly<Record<string, "architecture" | "security" | "both">>,
  setProductLine: vi.fn(),
  setHrefAssignment: vi.fn(),
  resetHrefAssignment: vi.fn(),
  resetAllAssignments: vi.fn(),
}));

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => productLinePlaygroundState,
}));

vi.mock("@/lib/product-line/resolve-product-line-id", () => ({
  resolveProductLineIdFromEnv: () => "security" as const,
}));

vi.mock("@/lib/product-line/product-line-storage", () => ({
  readProductLineCookie: vi.fn(() => null),
}));

vi.mock("@/lib/nav-config", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/nav-config")>();

  return {
    ...actual,
    flattenNavLinks: () => [],
  };
});

function buildRunsDashboard(): OperatorHomeRunsDashboardModel {
  return {
    projectId: "proj-1",
    totalCount: 1,
    items: [
      {
        runId: "run-1",
        displayTitle: "Enterprise platform",
        customerStatus: "in_progress",
        hasFindingsSnapshot: true,
        updatedAtUtc: "2026-01-15T12:00:00.000Z",
      },
    ],
  } as OperatorHomeRunsDashboardModel;
}

function renderWithQuery(ui: ReactElement) {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });

  return render(<QueryClientProvider client={client}>{ui}</QueryClientProvider>);
}

function buildRunsDashboardTableProps() {
  return {
    buyerPolishedShell: true,
    hideHeading: false,
    phase: "ready" as const,
    showInitialLoadingSkeleton: false,
    failure: null,
    runListError: false,
    filteredItems: [],
    displayItems: [
      {
        runId: "run-approved",
        displayTitle: "Approved platform",
        customerStatus: "approved",
        updatedAtUtc: "2026-01-15T12:00:00.000Z",
      },
    ] as const,
    approvedTabItems: [],
    awaitingApprovalTabItems: [],
    attentionTabItems: [],
    monitoringTabItems: [],
    homeAttentionPreviewItems: [],
    homeAttentionPartitionLabel: undefined,
    governanceWarningsOnly: false,
    showArchived: false,
    onGovernanceWarningsOnlyChange: vi.fn(),
    onShowArchivedChange: vi.fn(),
    allTabShowcase: undefined,
    approvedTabShowcase: undefined,
    attentionTabShowcase: undefined,
    monitoringTabShowcase: undefined,
    showcaseDemoRun: undefined,
    showcasePrimaryCta: null,
    buyerSafeHighlight: false,
    archivedFieldSupported: false,
    restoreBusyRequestId: null,
    onRestoreArchivedRequest: vi.fn(),
    onClearGovernanceWarningsFilter: vi.fn(),
  };
}

describe("ASPECTS-FE-D-46742-metrics-strip-section-labelling", () => {
  it("names the workspace summary section with aria-labelledby on the visible heading", () => {
    render(<OperatorHomeWorkspaceMetricsStrip runsDashboard={buildRunsDashboard()} />);

    const strip = screen.getByTestId("operator-home-workspace-metrics-strip");
    const heading = screen.getByRole("heading", { level: 2, name: "Workspace summary" });

    expect(strip).toHaveAttribute("aria-labelledby", heading.id);
    expect(strip.getAttribute("aria-label")).toBeNull();
  });
});

describe("ASPECTS-FE-D-46752-monitoring-tab-generic-empty-copy", () => {
  it("uses monitoring-specific empty copy on the outcomes tab", () => {
    render(<RunsDashboardPanelTable {...buildRunsDashboardTableProps()} />);

    const outcomesTab = screen.getByTestId("runs-dashboard-tab-outcomes");

    expect(within(outcomesTab).getByText(BUYER_RUNS_DASHBOARD_NO_UNDER_MONITORING_PACKAGES)).toBeInTheDocument();
    expect(within(outcomesTab).queryByText(BUYER_RUNS_DASHBOARD_NO_APPROVED_PACKAGES)).toBeNull();
  });
});

describe("ASPECTS-FE-D-46769-invitee-orientation-missing-heading", () => {
  it("exposes the job framing with a heading level for navigation", () => {
    render(
      <InviteeFirstOrientationPanel
        copy={{
          jobSentence: "Read findings and record your disposition.",
          findingsCtaHref: "/architecture/reviews/run-1/findings",
          findingsCtaLabel: "Open findings",
        }}
      />,
    );

    expect(screen.getByRole("heading", { level: 2, name: "Read findings and record your disposition." })).toHaveAttribute(
      "id",
      "invitee-first-orientation-job",
    );
  });
});

describe("ASPECTS-FE-D-46787-connectivity-warning-callout-status-role", () => {
  it("wraps connectivity failure copy in an assertive alert region", () => {
    render(
      <OperatorLayeredConnectivityError
        message="Upstream API unreachable: fetch failed"
        httpStatus={502}
        problem={{ title: "Upstream API unreachable", detail: "fetch failed" }}
        correlationId="req-connectivity-loop24"
      />,
    );

    const alert = screen.getByRole("alert");

    expect(alert).toHaveAttribute("aria-live", "assertive");
    expect(within(alert).getByTestId("operator-connectivity-primary")).toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-46809-task-success-tile-dl-order", () => {
  it("renders description-list labels before values in each metric cell", () => {
    const { container } = render(<OperatorTaskSuccessTile />);

    const groups = container.querySelectorAll("dl > div");

    expect(groups.length).toBe(3);

    for (const group of groups) {
      const term = group.querySelector("dt");
      const definition = group.querySelector("dd");

      expect(term).not.toBeNull();
      expect(definition).not.toBeNull();
      expect(term!.compareDocumentPosition(definition!) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    }
  });
});

describe("ASPECTS-FE-D-46815-tenant-brand-css-unmount-leak", () => {
  it("clears tenant brand css variables when the provider unmounts", () => {
    brandingPresentation.value = {
      isProductBrand: false,
      usesTenantVisualBrand: true,
      colors: { primary: "#112233" },
    };

    applyTenantBrandCssVars({ primary: "#999999" });

    const { unmount } = renderWithQuery(
      <TenantBrandCssVarsProvider>
        <div data-testid="tenant-brand-child" />
      </TenantBrandCssVarsProvider>,
    );

    expect(document.documentElement.style.getPropertyValue("--brand-primary").trim().length).toBeGreaterThan(0);

    unmount();

    expect(document.documentElement.style.getPropertyValue("--brand-primary")).toBe("");
    clearTenantBrandCssVars();
    brandingPresentation.value = null;
  });
});

describe("ASPECTS-FE-D-46807-sign-in-return-path-hydration", () => {
  it("builds the sign-in return path from router search params instead of window during render", () => {
    navigationHoisted.pathname = "/architecture/reviews/run-1";
    navigationHoisted.searchParams = new URLSearchParams("tab=findings");

    render(<OperatorShellSignInRequired />);

    const signInLink = screen.getByTestId("operator-shell-sign-in-link");

    expect(signInLink.getAttribute("href") ?? "").toContain(
      encodeURIComponent("/architecture/reviews/run-1?tab=findings"),
    );
  });
});

describe("ASPECTS-FE-D-46830-cloud-scope-hidden-provider-empty-visible", () => {
  it("blocks hiding the last product-line-visible provider even when hidden providers stay enabled in scope", () => {
    const secureNowOnlyAzure = { ...DEFAULT_CLOUD_PLATFORM_SCOPE, aws: true, gcp: true };

    expect(wouldLeaveNoVisibleCloudProviders(secureNowOnlyAzure, "azure", SECURENOW_SUPPORTED_CLOUD_PROVIDERS)).toBe(
      true,
    );

    const onScopeChange = vi.fn();

    render(
      <CloudPlatformScopePanel
        scope={secureNowOnlyAzure}
        onScopeChange={onScopeChange}
        labelledById="preferences-cloud-platforms-heading"
      />,
    );

    fireEvent.click(screen.getByTestId("cloud-platform-scope-azure"));
    expect(onScopeChange).not.toHaveBeenCalled();
  });
});

describe("ASPECTS-FE-D-46839-product-line-playground-cookie-hydration", () => {
  it("reads the cookie after mount for the env summary label", async () => {
    const readCookie = vi.mocked(readProductLineCookie);
    readCookie.mockReturnValue("architecture");

    productLinePlaygroundState.productLine = "security";
    productLinePlaygroundState.assignmentOverrides = {};

    render(<ProductLinePlaygroundClient />);

    const summary = screen.getByTestId("product-line-playground-env-summary");

    await waitFor(() => {
      expect(summary).toHaveTextContent("Cookie override: Architecture");
    });
    expect(readCookie).toHaveBeenCalledTimes(1);
  });
});