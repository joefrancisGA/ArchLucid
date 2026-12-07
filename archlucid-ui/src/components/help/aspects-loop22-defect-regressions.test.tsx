import { render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { ReportProblemSurfaceCoverageTable } from "@/components/help/ReportProblemSurfaceCoverageTable";
import { ScopeHelpCurrentScopePanel } from "@/components/help/ScopeHelpCurrentScopePanel";
import { InfraEvidenceWorkbenchHeaderActions } from "@/components/infra-evidence/InfraEvidenceWorkbenchHeaderActions";
import { ItsmNativeCreateReadinessProvider } from "@/components/itsm/ItsmNativeCreateReadinessProvider";
import { useItsmNativeCreateReadiness } from "@/lib/use-itsm-native-create-enabled";

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: vi.fn() }),
  usePathname: () => "/help/report-a-problem",
  useSearchParams: () => new URLSearchParams("reportProblemSurfaceTechKey=not-a-real-surface"),
}));

vi.mock("@/components/usability/PageContextualHelpButton", () => ({
  PageContextualHelpButton: () => <div data-testid="page-contextual-help-button" />,
  PAGE_HELP_SHORT_TRIGGER_TEXT: "Help",
}));

const resolveItsmNativeCreateReadiness = vi.hoisted(() => vi.fn());

vi.mock("@/lib/itsm/itsm-native-integration", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/itsm/itsm-native-integration")>();

  return {
    ...actual,
    resolveItsmNativeCreateReadiness,
  };
});

vi.mock("@/hooks/use-operator-scope-query-key", () => ({
  useOperatorScopeQueryKey: () => ({
    tenantId: "11111111-1111-1111-1111-111111111111",
    workspaceId: "22222222-2222-2222-2222-222222222222",
    projectId: "33333333-3333-3333-3333-333333333333",
  }),
}));

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: () => false,
  };
});

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
  useProductionEvalChrome: () => true,
}));

vi.mock("@/lib/operator/operator-scope-storage", async (importOriginal) => {
  const mod = await importOriginal<typeof import("@/lib/operator/operator-scope-storage")>();

  return {
    ...mod,
    readOperatorScopeFromStorage: vi.fn(() => null),
  };
});

describe("ASPECTS-FE-D-46270 report-problem-surface-tech-invalid-url-silent", () => {
  it("surfaces rejected deep-link keys instead of silently ignoring them", () => {
    render(<ReportProblemSurfaceCoverageTable />);

    expect(screen.getByTestId("report-problem-surface-tech-invalid-key")).toHaveTextContent(
      /does not match a registered surface id/i,
    );
  });
});

describe("ASPECTS-FE-D-46326 workbench-header-ignores-page-shortcuts", () => {
  it("renders page-scoped shortcut hints passed from the workbench client", () => {
    render(
      <InfraEvidenceWorkbenchHeaderActions
        shortcutsTestId="infra-resource-explorer-page-shortcuts"
        shortcuts={[
          {
            key: "enter",
            label: "Apply filters",
            description: "Submit the resource explorer filter form",
          },
        ]}
      />,
    );

    expect(screen.getByText(/Apply filters/)).toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-46358 itsm-native-readiness-no-load-honesty", () => {
  function ReadinessProbe(): React.JSX.Element {
    const readiness = useItsmNativeCreateReadiness();

    return (
      <div data-testid="itsm-readiness-probe" data-resolved={readiness.resolved ? "true" : "false"}>
        {readiness.defaultPathReady ? "ready" : "not-ready"}
      </div>
    );
  }

  it("starts unresolved and flips to resolved after the probe completes", async () => {
    let resolveProbe: ((value: Awaited<ReturnType<typeof resolveItsmNativeCreateReadiness>>) => void) | undefined;
    resolveItsmNativeCreateReadiness.mockImplementation(
      () =>
        new Promise((resolve) => {
          resolveProbe = resolve;
        }),
    );

    render(
      <ItsmNativeCreateReadinessProvider>
        <ReadinessProbe />
      </ItsmNativeCreateReadinessProvider>,
    );

    expect(screen.getByTestId("itsm-readiness-probe")).toHaveAttribute("data-resolved", "false");

    resolveProbe?.({
      deploymentEnabled: true,
      defaultPathReady: true,
      health: null,
      azureBoardsReady: false,
      resolved: true,
    });

    await waitFor(() => {
      expect(screen.getByTestId("itsm-readiness-probe")).toHaveAttribute("data-resolved", "true");
    });
  });
});
