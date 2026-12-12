import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

const useNavCallerAuthorityRank = vi.hoisted(() => vi.fn(() => 3));
const operatorScopeFixture = vi.hoisted(() => ({
  workspaceId: "ws-1",
  workspaceLabel: "Pilot workspace",
}));
const supportBundleDownloadMock = vi.hoisted(() => ({
  downloading: false,
  bundleStatus: "idle" as const,
  error: null,
  lastGeneratedAt: null,
  onDownload: vi.fn(async () => undefined),
}));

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

vi.mock("@/components/operator/OperatorNavAuthorityProvider", () => ({
  useNavCommittedArchitectureReview: () => false,
  useNavCallerAuthorityRank: () => useNavCallerAuthorityRank(),
}));

vi.mock("@/app/(operator)/help/HelpTopicHashScroll", () => ({
  HelpTopicHashScroll: () => null,
}));

vi.mock("@/lib/use-support-bundle-download", () => ({
  useSupportBundleDownload: () => supportBundleDownloadMock,
}));

vi.mock("next/navigation", async (importOriginal) => {
  const { extendNextNavigationVitestMock } = await import("@/testing/next-navigation-vitest-mock");

  return extendNextNavigationVitestMock(importOriginal as () => Promise<typeof import("next/navigation")>, {
    usePathname: () => "/help/contact-support",
  });
});

vi.mock("@/lib/operator/operator-scope-storage", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/operator/operator-scope-storage")>();

  return {
    ...actual,
    readOperatorScopeFromStorage: () => operatorScopeFixture,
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



vi.mock("@/components/help/HelpTopicPrintButton", () => ({
  HelpTopicPrintButton: () => <div data-testid="help-topic-print-button" />,
}));

vi.mock("@/components/usability/PageContextualHelpButton", () => ({
  PageContextualHelpButton: () => <div data-testid="page-contextual-help-button" />,
}));

import { HelpContactSupportGuideView } from "@/app/(operator)/help/_sections/HelpContactSupportGuideView";
import {
  CONTACT_SUPPORT_HELP_CLAIM_DISCIPLINE,
} from "@/lib/contact-support-help-evidence-copy";
import {
  CONTACT_SUPPORT_PRIMARY_ACTIONS,
} from "@/lib/contact-support-help-guide-content";
import {
  CONTACT_SUPPORT_HELP_PRIMARY_CONTENT_ID,
  CONTACT_SUPPORT_HELP_SKIP_LINK_LABEL,
} from "@/lib/contact-support-help-page-copy";
import { getProductDocumentationEntry } from "@/lib/product-documentation-registry";

describe("HelpContactSupportGuideView buyer-polished shell", () => {
  const entry = getProductDocumentationEntry("contact-support");

  it("renders skip link, breadcrumb, and claim orientation above body", () => {
    if (entry === undefined) {
      throw new Error("Expected contact-support documentation entry.");
    }

    render(<HelpContactSupportGuideView entry={entry} />);

    const skipLink = screen.getByRole("link", { name: CONTACT_SUPPORT_HELP_SKIP_LINK_LABEL });
    expect(skipLink).toHaveAttribute("href", `#${CONTACT_SUPPORT_HELP_PRIMARY_CONTENT_ID}`);

    expect(screen.getByTestId("contact-support-help-claim-discipline").textContent).toContain(
      CONTACT_SUPPORT_HELP_CLAIM_DISCIPLINE.slice(0, 40),
    );
    expect(screen.getByTestId("contact-support-help-sources")).toBeInTheDocument();

    expect(screen.queryByTestId("page-contextual-help-button")).toBeNull();
    expect(screen.queryByTestId("help-topic-print-button")).toBeNull();
    expect(screen.getByTestId("help-contact-support-email-action")).toBeInTheDocument();

    const primaryContent = screen.getByTestId("help-contact-support-primary-content");
    expect(primaryContent).toHaveAttribute("id", CONTACT_SUPPORT_HELP_PRIMARY_CONTENT_ID);
    expect(primaryContent).toBeVisible();
    const body = screen.getByTestId("help-contact-support-primary");
    const orientation = screen.getByTestId("contact-support-help-orientation");

    expect(primaryContent).toContainElement(orientation);
    expect(orientation.compareDocumentPosition(body) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();

    expect(screen.getByTestId("help-contact-support-email-action")).toHaveAttribute(
      "href",
      CONTACT_SUPPORT_PRIMARY_ACTIONS.emailSupport.href,
    );
  });
});
