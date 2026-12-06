import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { PolicyPackComplianceRuleKeyDiffView } from "@/components/policy/PolicyPackComplianceRuleKeyDiffView";
import { PolicyPackImpactPreviewPanel } from "@/components/policy/PolicyPackImpactPreviewPanel";

vi.mock("@/lib/api/policy-governance-api", () => ({
  simulatePolicyPackAgainstRun: vi.fn(),
}));

const replaceMock = vi.fn();

vi.mock("@/lib/navigation/replace-if-href-changed", () => ({
  commitHrefIfChanged: (href: string, options?: { notify?: boolean }) => {
    replaceMock(href, options);
  },
}));

const productLine = vi.hoisted(() => ({ value: "architecture" as "architecture" | "security" }));
const pathname = vi.hoisted(() => ({ value: "/governance/policy-packs" }));

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: replaceMock }),
  usePathname: () => pathname.value,
  useSearchParams: () => new URLSearchParams(),
}));

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: productLine.value }),
}));

vi.mock("@/hooks/use-policy-pack-versions-query", () => ({
  usePolicyPackVersionsQuery: vi.fn((packId: string) => ({
    data:
      packId === "00000000-0000-0000-0000-000000000001"
        ? [
            {
              policyPackVersionId: "v1",
              version: "1.0.0",
              isPublished: true,
              contentJson: JSON.stringify({ complianceRuleKeys: ["beta"] }),
            },
          ]
        : packId === "00000000-0000-0000-0000-000000000002"
          ? [
              {
                policyPackVersionId: "v2",
                version: "2.0.0",
                isPublished: true,
                contentJson: JSON.stringify({ complianceRuleKeys: ["gamma"] }),
              },
            ]
          : [],
  })),
}));

import { simulatePolicyPackAgainstRun } from "@/lib/api/policy-governance-api";

const samplePacks = [
  {
    policyPackId: "00000000-0000-0000-0000-000000000001",
    tenantId: "tenant",
    workspaceId: "workspace",
    projectId: "project",
    name: "Pack Alpha",
    description: "",
    packType: "Custom",
    distributionScope: "Tenant",
    status: "Active",
    createdUtc: "2026-01-01T00:00:00Z",
    currentVersion: "1.0.0",
  },
  {
    policyPackId: "00000000-0000-0000-0000-000000000002",
    tenantId: "tenant",
    workspaceId: "workspace",
    projectId: "project",
    name: "Pack Beta",
    description: "",
    packType: "Custom",
    distributionScope: "Tenant",
    status: "Active",
    createdUtc: "2026-01-01T00:00:00Z",
    currentVersion: "2.0.0",
  },
] as const;

describe("PolicyPackComplianceRuleKeyDiffView", () => {
  it("renders added and removed compliance rule keys", () => {
    render(
      <PolicyPackComplianceRuleKeyDiffView
        beforeKeys={["alpha"]}
        afterKeys={["alpha", "beta"]}
      />,
    );

    expect(screen.getByTestId("policy-pack-rule-key-diff-added")).toHaveTextContent("beta");
    expect(screen.queryByTestId("policy-pack-rule-key-diff-removed")).toBeNull();
  });
});

describe("PolicyPackImpactPreviewPanel", () => {
  it("keeps clear review scope on the SecureNow policy packs hub", () => {
    productLine.value = "security";
    pathname.value = "/compliance/policy-packs";

    render(
      <PolicyPackImpactPreviewPanel
        effectiveContent={{ complianceRuleKeys: ["alpha"] }}
        selectedPackId="00000000-0000-0000-0000-000000000001"
        packVersions={[]}
        packs={samplePacks}
        scopedReviewId="run-abc"
      />,
    );

    expect(screen.getByRole("link", { name: "Clear review scope" })).toHaveAttribute(
      "href",
      "/compliance/policy-packs",
    );
  });

  it("syncs pack comparison ids to the policy packs URL when selects change", () => {
    productLine.value = "architecture";
    pathname.value = "/governance/policy-packs";
    replaceMock.mockClear();

    render(
      <PolicyPackImpactPreviewPanel
        effectiveContent={{ complianceRuleKeys: ["alpha"] }}
        selectedPackId="00000000-0000-0000-0000-000000000001"
        packVersions={[]}
        packs={samplePacks}
        scopedReviewId="run-abc"
        initialPackAId="00000000-0000-0000-0000-000000000001"
        initialPackBId="00000000-0000-0000-0000-000000000002"
      />,
    );

    fireEvent.change(screen.getByTestId("policy-impact-preview-pack-a"), {
      target: { value: "00000000-0000-0000-0000-000000000002" },
    });

    expect(replaceMock).toHaveBeenCalledWith(
      "/governance/policy-packs?reviewId=run-abc&packAId=00000000-0000-0000-0000-000000000002&packBId=00000000-0000-0000-0000-000000000002",
      { notify: false },
    );
  });

  it("runs baseline and stricter simulations and renders gate delta", async () => {
    vi.mocked(simulatePolicyPackAgainstRun)
      .mockResolvedValueOnce({
        gateResult: { blocked: false, warnOnly: false },
        failedChecks: [],
      })
      .mockResolvedValueOnce({
        gateResult: { blocked: true, warnOnly: false },
        failedChecks: ["critical-finding"],
      })
      .mockResolvedValueOnce({
        gateResult: { blocked: false, warnOnly: false },
        failedChecks: [],
      })
      .mockResolvedValueOnce({
        gateResult: { blocked: true, warnOnly: false },
        failedChecks: ["critical-finding"],
      });

    const { rerender } = render(
      <PolicyPackImpactPreviewPanel
        effectiveContent={{ complianceRuleKeys: ["alpha"] }}
        selectedPackId="00000000-0000-0000-0000-000000000001"
        packVersions={[
          {
            policyPackVersionId: "v1",
            version: "1.0.0",
            isPublished: true,
            contentJson: JSON.stringify({ complianceRuleKeys: ["beta"] }),
          },
        ]}
        packs={samplePacks}
        scopedReviewId="run-abc"
      />,
    );

    expect(screen.getByTestId("policy-pack-rule-key-diff-gated")).toBeInTheDocument();

    fireEvent.click(screen.getByTestId("policy-impact-preview-run"));

    await waitFor(() => {
      expect(screen.getByTestId("policy-impact-preview-gate-delta")).toBeInTheDocument();
    });

    expect(simulatePolicyPackAgainstRun).toHaveBeenCalledTimes(4);
    expect(screen.getByTestId("policy-impact-preview-gate-changed")).toBeInTheDocument();
    expect(screen.getAllByTestId("policy-pack-rule-key-diff-added")[0]).toHaveTextContent("beta");
    expect(screen.getByTestId("policy-impact-preview-pack-gate-delta")).toBeInTheDocument();
    expect(screen.getByTestId("policy-impact-preview-pack-gate-changed")).toBeInTheDocument();

    rerender(
      <PolicyPackImpactPreviewPanel
        effectiveContent={{ complianceRuleKeys: ["alpha"] }}
        selectedPackId="00000000-0000-0000-0000-000000000001"
        packVersions={[]}
        packs={samplePacks}
        scopedReviewId="run-def"
      />,
    );

    expect(screen.queryByTestId("policy-impact-preview-gate-delta")).not.toBeInTheDocument();
    expect(screen.queryByTestId("policy-impact-preview-pack-gate-delta")).not.toBeInTheDocument();
  });

  it("ignores a pending preview after the compared packs change on the same review", async () => {
    const result = { gateResult: { blocked: false, warnOnly: false }, failedChecks: [] };
    let complete!: (value: typeof result) => void;
    const pending = new Promise<typeof result>((resolve) => { complete = resolve; });
    vi.mocked(simulatePolicyPackAgainstRun).mockReset().mockReturnValue(pending);
    const alpha = samplePacks[0].policyPackId;
    const beta = samplePacks[1].policyPackId;
    const props = { effectiveContent: {}, selectedPackId: alpha, packVersions: [], packs: samplePacks, scopedReviewId: "run-abc" };
    const { rerender } = render(
      <PolicyPackImpactPreviewPanel {...props} initialPackAId={alpha} initialPackBId={beta} />,
    );
    fireEvent.click(screen.getByTestId("policy-impact-preview-run"));
    expect(simulatePolicyPackAgainstRun).toHaveBeenCalledTimes(4);

    rerender(<PolicyPackImpactPreviewPanel {...props} initialPackAId={beta} initialPackBId={alpha} />);
    expect(screen.getByTestId("policy-impact-preview-pack-a")).toHaveValue(beta);
    await act(async () => { complete(result); });

    expect(screen.queryByTestId("policy-impact-preview-pack-gate-delta")).not.toBeInTheDocument();
    expect(screen.queryByTestId("policy-impact-preview-gate-delta")).not.toBeInTheDocument();
    expect(screen.getByTestId("policy-impact-preview-run")).toBeEnabled();
  });

  it("ignores an earlier preview that completes after a different review is selected", async () => {
    const result = { gateResult: { blocked: false, warnOnly: false }, failedChecks: [] };
    let resolvePreview!: (value: typeof result) => void;
    const pending = new Promise<typeof result>((resolve) => { resolvePreview = resolve; });
    vi.mocked(simulatePolicyPackAgainstRun).mockClear().mockReturnValue(pending);
    const props = { effectiveContent: {}, selectedPackId: "", packVersions: [], packs: [] };
    const { rerender } = render(<PolicyPackImpactPreviewPanel {...props} scopedReviewId="run-abc" />);
    fireEvent.click(screen.getByTestId("policy-impact-preview-run"));
    expect(simulatePolicyPackAgainstRun).toHaveBeenCalled();

    rerender(<PolicyPackImpactPreviewPanel {...props} scopedReviewId="run-def" />);
    await act(async () => { resolvePreview(result); });

    expect(screen.queryByTestId("policy-impact-preview-gate-delta")).not.toBeInTheDocument();
  });
});
