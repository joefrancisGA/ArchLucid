import { screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

const DEV_TENANT = "11111111-1111-1111-1111-111111111111";
const DEV_WORKSPACE = "22222222-2222-2222-2222-222222222222";
const DEV_PROJECT = "33333333-3333-3333-3333-333333333333";

vi.mock("@/hooks/use-operator-scope-query-key", () => ({
  useOperatorScopeQueryKey: () => ({
    tenantId: DEV_TENANT,
    workspaceId: DEV_WORKSPACE,
    projectId: DEV_PROJECT,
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

import { ScopeHelpCurrentScopePanel } from "@/components/help/ScopeHelpCurrentScopePanel";
import { renderWithOperatorQuery, useOperatorQueryTestLifecycle } from "@/testing/operator-query-test-helpers";
import {
  formatScopeSwitcherTriggerLabel,
  isEffectiveDevDefaultScope,
} from "@/lib/scope-switcher-display";
import { SCOPE_HELP_CURRENT_SCOPE_SWITCHING_LOADING } from "@/lib/scope-help-evidence-copy";

describe("ScopeHelpCurrentScopePanel", () => {
  useOperatorQueryTestLifecycle();

  beforeEach(() => {
    vi.stubGlobal(
      "fetch",
      vi.fn(async () => new Response(JSON.stringify({ workspaces: [] }), { status: 200 })),
    );
  });

  it("shows loading honesty while tenant workspaces are still pending (ASPECTS-FE-D-46278)", () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(() => new Promise(() => undefined)),
    );

    renderWithOperatorQuery(<ScopeHelpCurrentScopePanel />);

    expect(screen.getByTestId("scope-help-switching-state")).toHaveTextContent(
      SCOPE_HELP_CURRENT_SCOPE_SWITCHING_LOADING,
    );
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    vi.clearAllMocks();
  });

  it("shows the local default as a connected workspace scope", async () => {
    renderWithOperatorQuery(<ScopeHelpCurrentScopePanel />);

    expect(isEffectiveDevDefaultScope(DEV_WORKSPACE, DEV_PROJECT)).toBe(true);

    await waitFor(() => {
      expect(screen.getByTestId("scope-help-current-scope-status")).toHaveTextContent("Connected");
    });

    expect(screen.getByTestId("scope-help-current-workspace")).toHaveTextContent("Development workspace");
    expect(screen.getByTestId("scope-help-current-project")).toHaveTextContent("Primary project");
    expect(screen.getByTestId("scope-help-current-switcher-label")).toHaveTextContent(
      formatScopeSwitcherTriggerLabel({
        workspaceLabel: "Development workspace",
        projectLabel: "Primary project",
        isSampleWorkspaceSession: false,
        includeProject: true,
      }),
    );
    await waitFor(() => {
      expect(screen.getByTestId("scope-help-switching-state")).toHaveTextContent(/disabled for this session/i);
    });
  });
});
