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

vi.mock("@/app/(operator)/help/_sections/HelpAzurePermissionsVerificationPanel", () => ({
  HelpAzurePermissionsVerificationPanel: (props: { readonly returnHref: string }) => (
    <div data-testid="azure-permissions-verify-section" data-return-href={props.returnHref} />
  ),
}));

vi.mock("@/app/(operator)/help/_sections/HelpAzurePermissionsConnectionContext", () => ({
  HelpAzurePermissionsConnectionContext: () => <div data-testid="azure-permissions-connection-context" />,
}));

vi.mock("@/components/help/AzureCloudConnectionRolesTable", () => ({
  AzureCloudConnectionRolesTable: () => <div data-testid="azure-permissions-matrix-table" />,
}));

vi.mock("next/navigation", () => ({
  usePathname: () => "/help/azure-permissions",
  useRouter: () => ({ replace: vi.fn(), push: vi.fn() }),
  useSearchParams: () => new URLSearchParams(),
}));

vi.mock("@/components/WhereToGoNextPreferenceProvider", () => ({
  useWhereToGoNextVisible: () => true,
}));

import { HelpAzurePermissionsGuideView } from "@/app/(operator)/help/_sections/HelpAzurePermissionsGuideView";
import {
  AZURE_PERMISSIONS_PAGE_SUBTITLE,
  AZURE_PERMISSIONS_PAGE_SUBTITLE_BUYER,
} from "@/lib/azure-cloud-connection-permissions-copy";
import {
  AZURE_PERMISSIONS_HELP_CLAIM_DISCIPLINE,
  AZURE_PERMISSIONS_HELP_FIRST_VIEWPORT_TEST_ID,
  AZURE_PERMISSIONS_HELP_FOLLOW_UPS_TITLE,
  AZURE_PERMISSIONS_HELP_ORIENTATION_BOTTOM_TEST_ID,
  AZURE_PERMISSIONS_HELP_ORIENTATION_SOURCES,
  AZURE_PERMISSIONS_HELP_PAGE_LEAD,
  AZURE_PERMISSIONS_HELP_PRIMARY_SETUP_ACTION,
  AZURE_PERMISSIONS_HELP_START_HERE_HELPER,
} from "@/lib/azure-permissions-help-evidence-copy";
import {
  AZURE_PERMISSIONS_HELP_HEADER_CLAIM_DISCIPLINE_TEST_ID,
  AZURE_PERMISSIONS_HELP_PRIMARY_CONTENT_ID,
  AZURE_PERMISSIONS_HELP_SKIP_LINK_LABEL,
  AZURE_PERMISSIONS_HELP_SKIP_TARGET_ID,
} from "@/lib/azure-permissions-help-page-copy";
import { getProductDocumentationEntry } from "@/lib/product-documentation-registry";
import { expectWhereToGoNextFollowUpLinks } from "@/lib/claim-discipline-test-helpers";

describe("HelpAzurePermissionsGuideView buyer-polished shell (HE)", () => {
  const entry = getProductDocumentationEntry("azure-permissions");

  it("renders skip link, buyer subtitle, first-viewport intro, bottom orientation, and hides operator chrome", () => {
    if (entry === undefined) {
      throw new Error("Expected azure-permissions documentation entry.");
    }

    render(<HelpAzurePermissionsGuideView entry={entry} />);

    expect(screen.getByRole("link", { name: AZURE_PERMISSIONS_HELP_SKIP_LINK_LABEL })).toHaveAttribute(
      "href",
      `#${AZURE_PERMISSIONS_HELP_SKIP_TARGET_ID}`,
    );
    expect(screen.getByText(AZURE_PERMISSIONS_PAGE_SUBTITLE_BUYER)).toBeInTheDocument();
    expect(screen.queryByText(AZURE_PERMISSIONS_PAGE_SUBTITLE)).not.toBeInTheDocument();
    expect(screen.queryByTestId("page-heading-eyebrow")).not.toBeInTheDocument();
    expect(screen.getByTestId(AZURE_PERMISSIONS_HELP_HEADER_CLAIM_DISCIPLINE_TEST_ID)).toHaveTextContent(
      AZURE_PERMISSIONS_HELP_CLAIM_DISCIPLINE.slice(0, 40),
    );
    expect(screen.queryByTestId("azure-permissions-help-claim-discipline")).not.toBeInTheDocument();
    expect(screen.queryByTestId("help-azure-permissions-claim-discipline-strip")).not.toBeInTheDocument();
    expect(screen.queryByTestId("page-contextual-help-button")).not.toBeInTheDocument();
    expect(screen.queryByTestId("help-topic-print-button")).not.toBeInTheDocument();
    expect(screen.queryByTestId("help-topic-toc")).not.toBeInTheDocument();
    expect(screen.getByTestId("help-azure-permissions-intro")).toHaveTextContent(AZURE_PERMISSIONS_HELP_PAGE_LEAD);
    expect(screen.getByTestId("help-azure-permissions-start-here-helper")).toHaveTextContent(
      AZURE_PERMISSIONS_HELP_START_HERE_HELPER,
    );
    expect(screen.getByRole("heading", { level: 2, name: AZURE_PERMISSIONS_HELP_FOLLOW_UPS_TITLE })).toBeInTheDocument();
    expect(screen.getByTestId("azure-permissions-help-sources")).toBeInTheDocument();

    const primaryContent = screen.getByTestId(AZURE_PERMISSIONS_HELP_PRIMARY_CONTENT_ID);
    expect(primaryContent).toHaveAttribute("id", AZURE_PERMISSIONS_HELP_PRIMARY_CONTENT_ID);
    expect(primaryContent).toBeVisible();
    const firstViewport = screen.getByTestId(AZURE_PERMISSIONS_HELP_FIRST_VIEWPORT_TEST_ID);
    const trustPanel = screen.getByTestId("azure-permissions-trust-panel");
    const orientationBottom = screen.getByTestId(AZURE_PERMISSIONS_HELP_ORIENTATION_BOTTOM_TEST_ID);
    const sourcesSection = screen.getByTestId("azure-permissions-help-sources");

    expect(primaryContent).toContainElement(firstViewport);
    expect(firstViewport).toContainElement(trustPanel);
    expect(primaryContent).toContainElement(orientationBottom);
    expect(orientationBottom).toContainElement(sourcesSection);
    expect(screen.getByTestId(AZURE_PERMISSIONS_HELP_PRIMARY_SETUP_ACTION.testId)).toHaveAttribute(
      "href",
      AZURE_PERMISSIONS_HELP_PRIMARY_SETUP_ACTION.defaultHref,
    );

    expectWhereToGoNextFollowUpLinks(within(sourcesSection), AZURE_PERMISSIONS_HELP_ORIENTATION_SOURCES, "/");

    expect(firstViewport.compareDocumentPosition(orientationBottom) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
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


