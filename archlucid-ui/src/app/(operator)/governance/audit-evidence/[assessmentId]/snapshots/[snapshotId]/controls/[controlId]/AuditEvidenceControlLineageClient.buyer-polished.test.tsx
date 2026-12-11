import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

const useAuditEvidenceLineageQueryMock = vi.hoisted(() => vi.fn());
const refetchMock = vi.fn();

vi.mock("@/hooks/use-audit-evidence-lineage-query", () => ({
  useAuditEvidenceLineageQuery: (...args: unknown[]) => useAuditEvidenceLineageQueryMock(...args),
}));

vi.mock("next/navigation", () => ({
  usePathname: () => "/governance/audit-evidence/a/s/c",
  useSearchParams: () => new URLSearchParams(),
  useRouter: () => ({ replace: vi.fn() }),
}));

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionEvalChrome: (): boolean => true,
  useProductionDeskChrome: (): boolean => false,
}));

vi.mock("@/components/usability/PageContextualHelpButton", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/components/usability/PageContextualHelpButton")>();

  return {
    ...actual,
    PageContextualHelpButton: () => <div data-testid="page-contextual-help-button" />,
  };
});

vi.mock("@/components/WorkspaceModeProvider", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/components/WorkspaceModeProvider")>();
  const guidedWorkspace = {
    mode: "guided" as const,
    mounted: true,
    accountSyncState: "synced" as const,
    isWorkingMode: false,
    setAndPersist: vi.fn(),
  };

  return {
    ...actual,
    useWorkspaceMode: () => guidedWorkspace,
    useWorkspaceModeOrDefault: () => guidedWorkspace,
  };
});



vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: "architecture" }),
}));

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: (): boolean => true,
  };
});

vi.mock("@/components/LayerHeader", () => ({
  LayerHeader: () => <div data-testid="layer-header-stub" />,
}));

import {
  AUDIT_EVIDENCE_CONTROL_LINEAGE_BACK_TO_LOOKUP_ACTION,
  AUDIT_EVIDENCE_CONTROL_LINEAGE_BUYER_START_HERE_HELPER,
  AUDIT_EVIDENCE_CONTROL_LINEAGE_FIRST_VIEWPORT_TEST_ID,
  AUDIT_EVIDENCE_CONTROL_LINEAGE_PRIMARY_CONTENT_ID,
  AUDIT_EVIDENCE_CONTROL_LINEAGE_RETRY_ACTION,
  AUDIT_EVIDENCE_CONTROL_LINEAGE_SKIP_LINK_LABEL,
} from "@/lib/audit-evidence-page-copy";
import { AuditEvidenceControlLineageClient } from "./AuditEvidenceControlLineageClient";

const ids = {
  assessmentId: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  snapshotId: "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
  controlId: "cccccccc-cccc-cccc-cccc-cccccccccccc",
};

describe("AuditEvidenceControlLineageClient buyer-polished chrome", () => {
  it("renders skip link, route identifier disclosure, error retry panel, and sources strip", () => {
    useAuditEvidenceLineageQueryMock.mockReturnValue({
      data: undefined,
      isError: true,
      isPending: false,
      refetch: refetchMock,
    });

    render(<AuditEvidenceControlLineageClient {...ids} />);

    expect(screen.getByRole("link", { name: AUDIT_EVIDENCE_CONTROL_LINEAGE_SKIP_LINK_LABEL })).toHaveAttribute(
      "href",
      `#${AUDIT_EVIDENCE_CONTROL_LINEAGE_PRIMARY_CONTENT_ID}`,
    );
    expect(screen.getByTestId("audit-evidence-control-lineage-claim-discipline")).toBeInTheDocument();
    expect(screen.getByTestId("audit-evidence-lineage-error-panel")).toBeInTheDocument();
    expect(screen.getByTestId("audit-evidence-control-lineage-orientation-bottom")).toBeInTheDocument();
    expect(screen.getByTestId("audit-evidence-control-lineage-sources")).toBeInTheDocument();
    expect(screen.getByTestId("page-contextual-help-button")).toBeInTheDocument();
    expect(screen.getByTestId("audit-evidence-control-lineage-primary-content")).toHaveAttribute(
      "id",
      AUDIT_EVIDENCE_CONTROL_LINEAGE_PRIMARY_CONTENT_ID,
    );

    fireEvent.click(screen.getByTestId("audit-evidence-lineage-retry"));
    expect(refetchMock).toHaveBeenCalledTimes(1);

    expect(screen.getByTestId("audit-evidence-lineage-back-to-lookup")).toHaveAttribute(
      "href",
      "/governance/audit-evidence",
    );
    expect(screen.getByRole("button", { name: AUDIT_EVIDENCE_CONTROL_LINEAGE_RETRY_ACTION })).toBeInTheDocument();
    expect(screen.getByTestId("audit-evidence-lineage-back-to-lookup-header")).toBeInTheDocument();
  });

  it("hides raw route ids from the header and uses Button for chain toggle", () => {
    useAuditEvidenceLineageQueryMock.mockReturnValue({
      data: {
        controlNumber: "AC-1",
        controlTitle: "Access control",
        readyForPositiveCheckbox: true,
        snapshotHashVerified: true,
        brokenLinkReasons: [],
        evaluation: {
          evaluationId: "eval-1",
          outcome: "TechnicallySupported",
          formula: "1/1 pass",
        },
        requirementChains: [
          {
            requirementId: "req-1",
            requirementName: "Network evidence",
            evidenceType: "Network",
            evidence: [
              {
                evidenceRowId: "ev-1",
                cloudResourceId: "11111111-1111-1111-1111-111111111111",
                linkComplete: true,
                itemHashVerified: true,
                missingLinkKinds: [],
              },
            ],
          },
        ],
      },
      isError: false,
      isPending: false,
      refetch: refetchMock,
    });

    render(<AuditEvidenceControlLineageClient {...ids} />);

    expect(screen.queryByText(/assessmentId=/)).not.toBeInTheDocument();
    expect(screen.queryByTestId("audit-evidence-lineage-route-metadata")).not.toBeInTheDocument();
    expect(screen.getByTestId(AUDIT_EVIDENCE_CONTROL_LINEAGE_FIRST_VIEWPORT_TEST_ID)).toBeInTheDocument();
    expect(screen.getByTestId("audit-evidence-control-lineage-buyer-start-here-helper")).toHaveTextContent(
      AUDIT_EVIDENCE_CONTROL_LINEAGE_BUYER_START_HERE_HELPER,
    );
    expect(screen.getByTestId("audit-evidence-positive-checkbox")).toHaveAttribute("aria-expanded", "false");

    fireEvent.click(screen.getByTestId("audit-evidence-positive-checkbox"));

    expect(screen.getByTestId("audit-evidence-positive-checkbox")).toHaveAttribute("aria-expanded", "true");
    expect(screen.getByTestId("audit-evidence-lineage-spine")).toBeInTheDocument();
    expect(screen.getByTestId("audit-evidence-lineage-route-identifiers")).toBeInTheDocument();
    expect(screen.queryAllByTestId("audit-evidence-lineage-status-tag")).toHaveLength(1);
  });
});
