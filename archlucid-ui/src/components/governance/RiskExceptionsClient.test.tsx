import { act, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { CREATE_ARCHITECTURE_LABEL } from "@/lib/architecture/architecture-workflow-labels";

import RiskExceptionsClient from "@/components/governance/RiskExceptionsClient";
import * as governanceApi from "@/lib/api/governance-stickiness-api";
import { BUYER_RISK_EXCEPTIONS_EMPTY_TERTIARY_ACTION } from "@/lib/buyer/buyer-polish-copy";
import { RISK_EXCEPTIONS_PAGE_SUBTITLE_BUYER } from "@/app/(operator)/governance/exceptions/risk-exceptions-page-copy";
import { routeViewExplanationForPathname } from "@/lib/usability/route-view-explanations";

vi.mock("@/hooks/use-operate-capability", () => ({
  useOperateCapability: () => true,
}));

const navigatorState = vi.hoisted(() => ({ search: "runId=aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa" }));

vi.mock("next/navigation", async (importOriginal) => {
  const actual = await importOriginal<typeof import("next/navigation")>();

  return {
    ...actual,
    usePathname: () => "/governance/exceptions",
    useRouter: () => ({
      back: vi.fn(),
      forward: vi.fn(),
      prefetch: vi.fn(),
      push: vi.fn(),
      refresh: vi.fn(),
      replace: vi.fn(),
    }),
    useSearchParams: () => new URLSearchParams(navigatorState.search),
  };
});

vi.mock("@/lib/api/governance-stickiness-api", () => ({
  defaultRiskExceptionExpiresAtUtc: vi.fn(() => "2099-01-01T00:00:00.000Z"),
  listRiskExceptions: vi.fn(),
  renewRiskException: vi.fn(),
  revokeRiskException: vi.fn(),
}));

const demoUiEnvMock = vi.hoisted(() => ({ buyerPolishedShell: false }));

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: () => demoUiEnvMock.buyerPolishedShell,
    isNextPublicDemoMode: () => false,
  };
});

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
  useProductionEvalChrome: () => true,
}));

vi.mock("@/lib/use-nav-surface", () => ({
  useNavSurface: () => ({
    layerGuidance: {
      layerBadge: "Approval",
      headline: "Track active waivers, expirations, owners, and linked approval decisions.",
      useWhen: "Use this page to track owner, expiration, evidence, and the linked decision.",
      firstPilotNote: null,
      enterpriseFootnote: "Risk exceptions are approved waivers for findings that are not immediately remediated.",
      omitReviewPackageScopeHelp: true,
    },
    contextHints: {
      enterpriseNavGroupHint: "",
      enterpriseExecutePageHint: null,
      layerHeaderEnterpriseRankCue: null,
      governanceResolutionRank: "",
      alertsInboxRank: "",
      auditLogRank: "",
      alertOperatorToolingRank: "",
      governanceDashboardReaderAction: null,
    },
    callerAuthorityRank: 0,
    showExtended: true,
    showAdvanced: true,
    mounted: true,
  }),
}));

const soonExpiry = new Date(Date.now() + 5 * 24 * 60 * 60 * 1000).toISOString();
const laterExpiry = new Date(Date.now() + 60 * 24 * 60 * 60 * 1000).toISOString();

describe("RiskExceptionsClient", () => {
  it.each(["Renew", "Revoke"])("closes an open %s action at waiver expiry and preserves history", async (action) => {
    vi.useFakeTimers({ toFake: ["Date", "setTimeout", "clearTimeout"] });
    vi.setSystemTime(new Date("2026-12-04T15:00:00Z"));
    try {
      vi.mocked(governanceApi.listRiskExceptions).mockResolvedValueOnce([{
        riskExceptionId: "11111111-1111-1111-1111-111111111111",
        findingId: "finding-expiring", ownerUserId: "waiver-owner", rationale: "Remember this decision.",
        expiresAtUtc: "2026-12-04T15:00:01Z", status: "Active",
        runId: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
      }]);
      await act(async () => { render(<RiskExceptionsClient />); });
      const row = screen.getByRole("row", { name: /finding-expiring/ });
      fireEvent.click(within(row).getByRole("button", { name: action }));
      if (action === "Renew") {
        expect(within(row).getByRole("button", { name: "Cancel" })).toBeInTheDocument();
      } else {
        expect(screen.getByRole("heading", { name: /Revoke risk exception/ })).toBeInTheDocument();
      }

      await act(async () => { await vi.advanceTimersByTimeAsync(1000); });
      expect(row).toHaveTextContent("Expired");
      expect(row).toHaveTextContent("Remember this decision.");
      expect(within(row).queryByRole("button", { name: /renew|revoke/i })).toBeNull();
      expect(screen.queryByRole("heading", { name: /Revoke risk exception/ })).not.toBeInTheDocument();
      expect(governanceApi.renewRiskException).not.toHaveBeenCalled();
      expect(governanceApi.revokeRiskException).not.toHaveBeenCalled();
    } finally {
      vi.useRealTimers();
    }
  });

  beforeEach(() => {
    demoUiEnvMock.buyerPolishedShell = false;
    navigatorState.search = "runId=aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
    vi.clearAllMocks();

    vi.mocked(governanceApi.listRiskExceptions).mockResolvedValue([
      {
        riskExceptionId: "11111111-1111-1111-1111-111111111111",
        findingId: "finding-a",
        ownerUserId: "owner@contoso.com",
        rationale: "Accepted residual risk for legacy subnet.",
        expiresAtUtc: laterExpiry,
        status: "Active",
        runId: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
      },
      {
        riskExceptionId: "22222222-2222-2222-2222-222222222222",
        findingId: "finding-b",
        ownerUserId: "owner2@contoso.com",
        rationale: "Short-term waiver while patch ships.",
        expiresAtUtc: soonExpiry,
        status: "Active",
        runId: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
      },
      {
        riskExceptionId: "33333333-3333-3333-3333-333333333333",
        findingId: "finding-c",
        ownerUserId: "owner3@contoso.com",
        rationale: "Third waiver.",
        expiresAtUtc: laterExpiry,
        status: "Active",
        runId: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
      },
    ]);
    vi.mocked(governanceApi.revokeRiskException).mockResolvedValue(undefined);
  });

  it("shows expiring-soon warning when waivers expire within 30 days", async () => {
    render(<RiskExceptionsClient />);

    expect(await screen.findByTestId("risk-exceptions-expiring-warning")).toBeInTheDocument();
    expect(screen.getByTestId("risk-exceptions-expires-header-helper")).toHaveTextContent(
      "After this time the exception no longer covers the finding.",
    );
    expect(screen.getByText("An exception is temporary. A disposition is the decision.")).toBeInTheDocument();
    expect(screen.queryByText("The exception stops covering the finding after this time.")).not.toBeInTheDocument();
  });

  it("renders empty state with create architecture CTA", async () => {
    vi.mocked(governanceApi.listRiskExceptions).mockResolvedValue([]);

    render(<RiskExceptionsClient />);

    expect(await screen.findByTestId("risk-exceptions-empty-state")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: CREATE_ARCHITECTURE_LABEL })).toBeInTheDocument();
  });

  it("renders an empty state when the selected review has no matching exceptions", async () => {
    vi.mocked(governanceApi.listRiskExceptions).mockResolvedValue([
      {
        riskExceptionId: "11111111-1111-1111-1111-111111111111",
        findingId: "finding-other-review",
        ownerUserId: "owner@contoso.com",
        rationale: "Exception belongs to a different review.",
        expiresAtUtc: laterExpiry,
        status: "Active",
        runId: "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
      },
    ]);

    render(<RiskExceptionsClient />);

    expect(await screen.findByTestId("risk-exceptions-empty-state")).toBeInTheDocument();
    expect(screen.queryByRole("table", { name: "Risk exceptions" })).not.toBeInTheDocument();
  });

  it("renders layer guidance outside buyer shell", async () => {
    vi.mocked(governanceApi.listRiskExceptions).mockResolvedValue([]);

    render(<RiskExceptionsClient />);

    expect(
      await screen.findByText("Track active waivers, expirations, owners, and linked approval decisions."),
    ).toBeInTheDocument();
    expect(
      screen.queryByText("Submit finalized architecture outputs for approval review and promotion."),
    ).not.toBeInTheDocument();
  });

  it("renders buyer chrome instead of layer guidance in buyer shell", async () => {
    demoUiEnvMock.buyerPolishedShell = true;
    vi.mocked(governanceApi.listRiskExceptions).mockResolvedValue([]);

    render(<RiskExceptionsClient />);

    expect(await screen.findByTestId("risk-exceptions-empty-state")).toBeInTheDocument();
    expect(await screen.findByTestId("risk-exceptions-claim-discipline")).toBeInTheDocument();
    expect(screen.getByText(RISK_EXCEPTIONS_PAGE_SUBTITLE_BUYER)).toBeInTheDocument();
    expect(
      screen.queryByText("Track active waivers, expirations, owners, and linked approval decisions."),
    ).not.toBeInTheDocument();
    expect(screen.queryByTestId("risk-exceptions-findings-vocabulary")).not.toBeInTheDocument();
    expect(screen.getByRole("link", { name: BUYER_RISK_EXCEPTIONS_EMPTY_TERTIARY_ACTION })).toHaveAttribute(
      "href",
      "/architecture/reviews/new",
    );
  });

  it("does not duplicate explain-this-view guidance for risk exceptions", () => {
    expect(routeViewExplanationForPathname("/governance/exceptions")).toBeNull();
  });

  it("leaves a cleared renewal expiry blank and requires an explicit date before saving", async () => {
    render(<RiskExceptionsClient />);
    const row = await screen.findByRole("row", { name: /finding-a/ });
    fireEvent.click(within(row).getByRole("button", { name: "Renew" }));
    const expiry = within(row).getByLabelText(/New expiry/);

    fireEvent.change(expiry, { target: { value: "" } });

    expect(expiry).toHaveValue("");
    expect(within(row).getByRole("button", { name: "Save renewal" })).toBeDisabled();
    expect(governanceApi.renewRiskException).not.toHaveBeenCalled();
  });

  it("keeps a new expiry and rationale when the router acknowledges the same renewal", async () => {
    const { rerender } = render(<RiskExceptionsClient />);
    const row = await screen.findByRole("row", { name: /finding-a/ });
    fireEvent.click(within(row).getByRole("button", { name: "Renew" }));
    const expiry = within(row).getByLabelText(/New expiry/);
    const rationale = within(row).getByLabelText(/Rationale \(optional\)/);
    fireEvent.change(expiry, { target: { value: "2099-02-03T05:50" } });
    fireEvent.change(rationale, { target: { value: "Still preparing this renewal." } });

    navigatorState.search += "&renewId=11111111-1111-1111-1111-111111111111";
    rerender(<RiskExceptionsClient />);

    expect(expiry).toHaveValue("2099-02-03T05:50");
    expect(rationale).toHaveValue("Still preparing this renewal.");
  });

  it("revokes after confirmation", async () => {
    render(<RiskExceptionsClient />);

    fireEvent.click(await screen.findByTestId("risk-exception-revoke-11111111-1111-1111-1111-111111111111"));

    expect(screen.getByRole("heading", { name: /Revoke risk exception/i })).toBeInTheDocument();
    expect(governanceApi.revokeRiskException).not.toHaveBeenCalled();

    fireEvent.click(screen.getByRole("button", { name: "Revoke exception" }));

    await waitFor(() => {
      expect(governanceApi.revokeRiskException).toHaveBeenCalledWith("11111111-1111-1111-1111-111111111111");
    });
  });
});
