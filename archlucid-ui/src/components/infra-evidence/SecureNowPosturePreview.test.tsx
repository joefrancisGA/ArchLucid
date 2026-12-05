import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { SecureNowPosturePreview } from "./SecureNowPosturePreview";

const mocks = vi.hoisted(() => ({
  scope: { tenantId: "tenant", workspaceId: "workspace", projectId: "project" },
  snapshots: vi.fn(),
  get: vi.fn(),
}));

vi.mock("@/hooks/use-operator-scope-query-key", () => ({ useOperatorScopeQueryKey: () => mocks.scope }));
vi.mock("@/hooks/use-infra-evidence-snapshots-query", () => ({ useInfraEvidenceSnapshotsQuery: mocks.snapshots }));
vi.mock("@/lib/proxy-json-client", () => ({ proxyJsonGet: mocks.get }));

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
    mocks.snapshots.mockReset();
    mocks.scope = { tenantId: "tenant", workspaceId: "workspace", projectId: "project" };
    mocks.snapshots.mockReturnValue({
      data: { items: [{ subscriptionId: SUBSCRIPTION, subscriptionName: "Primary estate" }] },
      isPending: false, isError: false,
    });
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
});
