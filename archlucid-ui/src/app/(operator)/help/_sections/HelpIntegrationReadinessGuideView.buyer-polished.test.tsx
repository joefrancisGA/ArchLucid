import { render, screen, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: (): boolean => true,
  };
});

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
  useProductionEvalChrome: () => true,
}));

vi.mock("@/app/(operator)/help/HelpTopicHashScroll", () => ({
  HelpTopicHashScroll: () => null,
}));

vi.mock("@/components/help/HelpTopicPrintButton", () => ({
  HelpTopicPrintButton: () => <div data-testid="help-topic-print-button" />,
}));

vi.mock("@/components/usability/PageContextualHelpButton", () => ({
  PageContextualHelpButton: () => <div data-testid="page-contextual-help-button" />,
}));

vi.mock("next/navigation", () => ({
  usePathname: () => "/help/integration-readiness",
  useRouter: () => ({ replace: vi.fn(), push: vi.fn() }),
  useSearchParams: () => new URLSearchParams(),
}));

import { HelpIntegrationReadinessGuideView } from "@/app/(operator)/help/_sections/HelpIntegrationReadinessGuideView";
import {
  INTEGRATION_READINESS_HELP_CLAIM_DISCIPLINE,
  INTEGRATION_READINESS_HELP_FOLLOW_UPS_TITLE,
  INTEGRATION_READINESS_HELP_PRIMARY_ACTION,
  INTEGRATION_READINESS_HELP_SOURCES,
} from "@/lib/integration-readiness-help-evidence-copy";
import { INTEGRATION_READINESS_HELP_FIRST_VIEWPORT_TEST_ID } from "@/lib/integration-readiness-help-guide-content";
import { INTEGRATION_READINESS_HELP_PRIMARY_CONTENT_ID } from "@/lib/integration-readiness-help-page-copy";
import { tryLoadProductDocumentation } from "@/lib/load-product-documentation";
import { expectWhereToGoNextFollowUpLinks } from "@/lib/claim-discipline-test-helpers";

describe("HelpIntegrationReadinessGuideView buyer-polished shell (HEI)", () => {
  const loaded = tryLoadProductDocumentation("integration-readiness");

  it("renders claim discipline strip, workspace CTA, and evidence orientation sources", () => {
    if (loaded === null) {
      throw new Error("Expected integration-readiness documentation to load.");
    }

    render(<HelpIntegrationReadinessGuideView entry={loaded.entry} markdown={loaded.markdown} />);

    expect(screen.getByTestId("help-integration-readiness-claim-discipline-strip")).toHaveTextContent(
      INTEGRATION_READINESS_HELP_CLAIM_DISCIPLINE.slice(0, 40),
    );
    const primaryContent = screen.getByTestId(INTEGRATION_READINESS_HELP_PRIMARY_CONTENT_ID);
    const firstViewport = screen.getByTestId(INTEGRATION_READINESS_HELP_FIRST_VIEWPORT_TEST_ID);

    expect(primaryContent).toHaveAttribute("id", INTEGRATION_READINESS_HELP_PRIMARY_CONTENT_ID);
    expect(primaryContent).toBeVisible();
    expect(primaryContent).toContainElement(firstViewport);
    expect(
      within(screen.getByTestId("help-integration-readiness-action-panel")).getByRole("link", {
        name: INTEGRATION_READINESS_HELP_PRIMARY_ACTION.label,
      }),
    ).toHaveAttribute("href", INTEGRATION_READINESS_HELP_PRIMARY_ACTION.href);
    expect(screen.getByRole("heading", { level: 2, name: INTEGRATION_READINESS_HELP_FOLLOW_UPS_TITLE })).toBeInTheDocument();

    const sourcesSection = screen.getByTestId("integration-readiness-help-sources");

    expectWhereToGoNextFollowUpLinks(within(sourcesSection), INTEGRATION_READINESS_HELP_SOURCES, "/help/integration-readiness");
  });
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


