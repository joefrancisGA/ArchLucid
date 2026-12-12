import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { SecureNowPosturePreview } from "./SecureNowPosturePreview";
import { AUTHORITY_RANK } from "@/lib/nav-authority";

const mocks = vi.hoisted(() => ({
  scope: { tenantId: "tenant", workspaceId: "workspace", projectId: "project" },
  snapshots: vi.fn(),
  get: vi.fn(),
  post: vi.fn(),
  rank: 0,
}));

vi.mock("@/components/operator/OperatorNavAuthorityProvider", () => ({
  useOperatorNavAuthority: () => ({ callerAuthorityRank: mocks.rank, isAuthorityLoading: false }),
}));
vi.mock("@/hooks/use-operator-scope-query-key", () => ({ useOperatorScopeQueryKey: () => mocks.scope }));
vi.mock("@/lib/operator/operator-scope-query-key", () => ({
  getOperatorScopeQueryKeySnapshot: () => `${mocks.scope.tenantId}:${mocks.scope.workspaceId}:${mocks.scope.projectId}`,
}));
vi.mock("@/hooks/use-infra-evidence-snapshots-query", () => ({ useInfraEvidenceSnapshotsQuery: mocks.snapshots }));
vi.mock("@/lib/proxy-json-client", () => ({ proxyJsonGet: mocks.get, proxyJsonPost: mocks.post }));

const SUBSCRIPTION = "d23eb860-1dbd-4a31-94ed-0b8cfde2d071";
const BASELINE = { acceptedUtc: "2026-12-01T10:00:00Z", observedUtc: "2026-11-30T10:00:00Z", intendedExposureCount: 4 };
const SAMPLE = {
  reason: "comparable", acceptedBaseline: BASELINE, latestIntendedExposureCount: 4,
  recentSampleLimited: true, completeObservations: [{
    captureId: "eec9963b-bd97-41e7-b4f6-01e19b5184ef", observedUtc: "2026-12-02T10:00:00Z",
    projectionSha256: "A".repeat(64), intendedExposureCount: 4,
  }],
};

function mount() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  const panel = () => <QueryClientProvider client={client}><SecureNowPosturePreview /></QueryClientProvider>;
  const result = render(panel());
  return () => result.rerender(panel());
}

function openAndSelect() {
  fireEvent.click(screen.getByRole("button", { name: "Show exposure history" }));
  fireEvent.change(screen.getByRole("combobox", { name: "Subscription" }), { target: { value: SUBSCRIPTION } });
}

describe("SecureNow posture preview", () => {
  beforeEach(() => {
    mocks.get.mockReset();
    mocks.post.mockReset();
    mocks.rank = AUTHORITY_RANK.ExecuteAuthority;
    mocks.snapshots.mockReset();
    mocks.scope = { tenantId: "tenant", workspaceId: "workspace", projectId: "project" };
    mocks.snapshots.mockReturnValue({
      data: { items: [{ subscriptionId: SUBSCRIPTION, subscriptionName: "Primary estate" }] },
      isPending: false, isError: false,
    });
  });

  it("shows operator decision follow-up when the API includes it", async () => {
    mocks.get.mockResolvedValue({
      ...SAMPLE,
      comparison: "known",
      baselineDelta: 0,
      operatorDecisionFollowUp: {
        riskVisibility: {
          comparisonShown: true,
          plainLanguageSummary: "Continuing assets gained supported modeled ingress paths.",
          continuingAssetChanges: [{ summary: "Modeled ingress path added.", changeKind: "modeled-exposure-added" }],
        },
        evidenceGapPanels: [{
          presentation: "permission-denied",
          missingEvidence: "Reader permission was denied.",
          readOnlyNextStep: "Grant scoped Reader access.",
          claimsAbsence: false,
        }],
        weeklyShortlist: {
          claimsOptimality: false,
          advisoryBundle: { summary: "Advisory bundle prefers shared-control actions.", actionIds: ["shared"], coveredPathCount: 3 },
          severityBaseline: { summary: "Highest-severity tickets first.", actionIds: ["sev-a"], coveredPathCount: 1 },
        },
      },
    });
    mount();
    openAndSelect();
    expect(await screen.findByTestId("operator-decision-follow-up")).toBeVisible();
    expect(screen.getByText(/Risk versus visibility/u)).toBeVisible();
    expect(screen.getByText(/Weekly remediation shortlist/u)).toBeVisible();
  });

  it("waits for explicit subscription selection and displays a known zero without hiding new exposure", async () => {
    mocks.get.mockResolvedValue({ ...SAMPLE, comparison: "known", baselineDelta: 0, newlyExposedCount: 1 });
    mount();
    expect(mocks.snapshots).not.toHaveBeenCalled();
    expect(mocks.get).not.toHaveBeenCalled();

    fireEvent.click(screen.getByRole("button", { name: "Show exposure history" }));
    expect(mocks.get).not.toHaveBeenCalled();
    fireEvent.change(screen.getByRole("combobox", { name: "Subscription" }), { target: { value: SUBSCRIPTION } });

    expect(await screen.findByText("Comparable")).toBeVisible();
    expect(screen.getByText(/Net change since baseline/u)).toHaveTextContent("Net change since baseline 0");
    expect(screen.getByText(/Newly observed since baseline 1/u)).toBeVisible();
    expect(screen.getByText("Showing a recent sample, not the full history.")).toBeVisible();
    expect(mocks.get).toHaveBeenCalledExactlyOnceWith(
      `/api/proxy/v1/infra-evidence/azure-inventory/posture-preview?subscriptionId=${SUBSCRIPTION}`,
      expect.objectContaining({ cache: "no-store" }),
    );
  });

  it.each([
    { comparison: "unknown", label: "Insufficient evidence" },
    { comparison: "incomparable", label: "Not comparable" },
    { comparison: "known", label: "Insufficient evidence" },
  ])("does not invent a change count for $comparison when no delta is supported", async ({ comparison, label }) => {
    mocks.get.mockResolvedValue({ ...SAMPLE, comparison, baselineDelta: null, newlyExposedCount: null });
    mount();
    openAndSelect();

    expect(await screen.findByText(label)).toBeVisible();
    expect(screen.queryByText(/Net change since baseline/u)).not.toBeInTheDocument();
  });

  it("drops the loaded view and selection when the active project changes", async () => {
    mocks.get.mockResolvedValue({ ...SAMPLE, comparison: "known", baselineDelta: 2, newlyExposedCount: 2 });
    const rerender = mount();
    openAndSelect();
    expect(await screen.findByText("Comparable")).toBeVisible();

    mocks.scope = { ...mocks.scope, projectId: "next-project" };
    rerender();

    await waitFor(() => expect(screen.queryByText("Comparable")).not.toBeInTheDocument());
    expect(screen.getByRole("combobox", { name: "Subscription" })).toHaveValue("");
    expect(mocks.get).toHaveBeenCalledTimes(1);
  });

  it("does not display an inconsistent zero from a response with no accepted baseline", async () => {
    mocks.get.mockResolvedValue({ ...SAMPLE, acceptedBaseline: null, comparison: "known", baselineDelta: 0 });
    mount();
    openAndSelect();

    expect(await screen.findByText("Insufficient evidence")).toBeVisible();
    expect(screen.queryByText(/Net change since baseline/u)).not.toBeInTheDocument();
  });

  it("shows no adoption action to a reader", async () => {
    mocks.rank = AUTHORITY_RANK.ReadAuthority;
    mocks.get.mockResolvedValue({ ...SAMPLE, comparison: "unknown", baselineDelta: null });
    mount();
    openAndSelect();
    expect(await screen.findByText("Recent complete observations")).toBeVisible();
    fireEvent.click(screen.getByText(/assets with intended exposure$/u, { selector: "summary" }));
    expect(screen.queryByRole("button", { name: "Accept as baseline" })).not.toBeInTheDocument();
    expect(mocks.post).not.toHaveBeenCalled();
  });

  async function openAdoptionDialog() {
    await screen.findByText("Recent complete observations");
    fireEvent.click(screen.getByText(/assets with intended exposure$/u, { selector: "summary" }));
    fireEvent.click(screen.getByRole("button", { name: "Accept as baseline" }));
    expect(screen.getByRole("alertdialog")).toBeVisible();
  }

  it("does not write on opening or canceling the confirmation", async () => {
    mocks.get.mockResolvedValue({ ...SAMPLE, comparison: "unknown", baselineDelta: null });
    mount();
    openAndSelect();
    await openAdoptionDialog();
    fireEvent.click(screen.getByRole("button", { name: "Cancel" }));
    expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();
    expect(mocks.post).not.toHaveBeenCalled();
  });

  it("posts only the exact selection after confirmation and refreshes its comparison", async () => {
    mocks.get.mockResolvedValue({ ...SAMPLE, comparison: "unknown", baselineDelta: null });
    let settle: (value: unknown) => void = () => undefined;
    mocks.post.mockImplementation(() => new Promise((resolve) => { settle = resolve; }));
    mount();
    openAndSelect();
    await openAdoptionDialog();
    const confirm = screen.getByRole("button", { name: "Confirm acceptance" });
    fireEvent.click(confirm);
    fireEvent.click(confirm);

    expect(mocks.post).toHaveBeenCalledExactlyOnceWith("/api/proxy/v1/infra-evidence/azure-inventory/baselines", {
      snapshotId: SAMPLE.completeObservations[0].captureId,
      baselineKind: 2,
    }, {
      headers: { "SecureNow-Posture-Projection": SAMPLE.completeObservations[0].projectionSha256 },
      cache: "no-store",
    });
    expect(screen.queryByText(/Baseline acceptance confirmed/u)).not.toBeInTheDocument();
    settle({ succeeded: true, baselineId: "c9f08a2f-6f9a-4b97-b30a-cf9c97cd9ffd" });
    expect(await screen.findByText("Baseline acceptance confirmed. Earlier baselines were kept.")).toBeVisible();
    await waitFor(() => expect(mocks.get).toHaveBeenCalledTimes(2));
  });

  it("does not send a confirmation after the active project changed", async () => {
    mocks.get.mockResolvedValue({ ...SAMPLE, comparison: "unknown", baselineDelta: null });
    mount();
    openAndSelect();
    await openAdoptionDialog();
    mocks.scope = { ...mocks.scope, projectId: "another-project" };
    fireEvent.click(screen.getByRole("button", { name: "Confirm acceptance" }));
    expect(mocks.post).not.toHaveBeenCalled();
  });

  it("never claims success for an unconfirmed response", async () => {
    mocks.get.mockResolvedValue({ ...SAMPLE, comparison: "unknown", baselineDelta: null });
    mocks.post.mockResolvedValue({ succeeded: true });
    mount();
    openAndSelect();
    await openAdoptionDialog();
    fireEvent.click(screen.getByRole("button", { name: "Confirm acceptance" }));
    expect(await screen.findByRole("alert")).toHaveTextContent("Could not confirm acceptance");
    expect(screen.queryByText(/Baseline acceptance confirmed/u)).not.toBeInTheDocument();
  });
});
