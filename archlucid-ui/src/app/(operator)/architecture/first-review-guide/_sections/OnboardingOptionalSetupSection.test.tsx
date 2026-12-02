import { render, screen } from "@testing-library/react";
import type { ReactNode } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import {
  FIRST_REVIEW_GUIDE_OPTIONAL_SETUP_PROGRESS_LEAD,
  FIRST_REVIEW_GUIDE_OPTIONAL_SETUP_TITLE,
  formatOptionalWorkspaceSetupCollapsedSummary,
  ONBOARDING_WORKSPACE_SETUP_ADMIN_DELEGATION,
} from "@/lib/buyer/buyer-polish-copy";
import { OPERATOR_HOME_DISCLOSURE_EXPANDED_VALUE } from "@/lib/operator/operator-home-disclosure-storage";
import { ONBOARDING_OPTIONAL_SETUP_HEADING_ID } from "@/lib/first-review-guide-route";
import * as scrollDeepLink from "@/lib/scroll-deep-link-target-into-view";

import { OnboardingOptionalSetupSection } from "./OnboardingOptionalSetupSection";

const useFinishSetupReadinessContext = vi.fn();

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: vi.fn() }),
  usePathname: () => "/architecture/first-review-guide",
  useSearchParams: () => new URLSearchParams(window.location.search),
}));

vi.mock("@/lib/scroll-deep-link-target-into-view", () => ({
  scrollDeepLinkTargetIntoView: vi.fn(() => false),
  scheduleScrollDeepLinkTargetIntoView: vi.fn(),
}));

vi.mock("next/link", () => ({
  default: ({ href, children }: { href: string; children: ReactNode }) => <a href={href}>{children}</a>,
}));

vi.mock("@/hooks/use-finish-setup-readiness-context", () => ({
  useFinishSetupReadinessContext: () => useFinishSetupReadinessContext(),
}));

vi.mock("./OptionalWorkspaceSetupList", () => ({
  OptionalWorkspaceSetupList: () => <div data-testid="optional-workspace-setup-list-stub" />,
  OptionalWorkspaceSetupDismissButton: ({ onDismiss }: { onDismiss: () => void }) => (
    <button type="button" data-testid="optional-workspace-setup-dismiss" onClick={onDismiss}>
      Dismiss optional setup
    </button>
  ),
}));

vi.mock("@/components/operator-home/OperatorHomeDisclosureSection", () => ({
  OperatorHomeDisclosureSection: ({
    title,
    children,
    sectionTestId,
    collapsedSummary,
    headerAside,
    expanded,
  }: {
    title: string;
    children: ReactNode;
    sectionTestId?: string;
    collapsedSummary?: string;
    headerAside?: ReactNode;
    expanded?: boolean;
  }) => (
    <section data-testid={sectionTestId ?? title} data-expanded={String(expanded)}>
      <h2>{title}</h2>
      {headerAside}
      {collapsedSummary ? <p data-testid="optional-setup-collapsed-summary">{collapsedSummary}</p> : null}
      {children}
    </section>
  ),
}));

describe("OnboardingOptionalSetupSection", () => {
  beforeEach(() => {
    window.localStorage.clear();
    window.history.replaceState(null, "", "/architecture/first-review-guide");
    vi.mocked(scrollDeepLink.scheduleScrollDeepLinkTargetIntoView).mockClear();
    useFinishSetupReadinessContext.mockReturnValue({
      phase: "ready",
      context: {
        healthReady: true,
        healthLoadFailed: false,
        principalAdmin: true,
      },
      readyCount: 2,
      totalCount: 3,
    });
  });

  it("groups optional workspace setup rows under a collapsed disclosure for workspace admins", () => {
    render(<OnboardingOptionalSetupSection />);

    expect(screen.getByTestId("onboarding-optional-setup")).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: FIRST_REVIEW_GUIDE_OPTIONAL_SETUP_TITLE })).toBeInTheDocument();
    expect(screen.getByTestId("optional-setup-collapsed-summary")).toHaveTextContent(
      formatOptionalWorkspaceSetupCollapsedSummary(2, 3),
    );
    expect(screen.getByTestId("workspace-setup-readiness-progress")).toHaveTextContent("2 of 3 ready");
    expect(screen.getByTestId("optional-workspace-setup-list-stub")).toBeInTheDocument();
    expect(screen.queryByTestId("onboarding-optional-setup-delegation")).not.toBeInTheDocument();
  });

  it("shows progress context copy when workspace setup steps remain incomplete", () => {
    render(<OnboardingOptionalSetupSection />);

    expect(screen.getByText(FIRST_REVIEW_GUIDE_OPTIONAL_SETUP_PROGRESS_LEAD)).toBeInTheDocument();
  });

  it("shows admin-delegation copy instead of setup rows for non-admin principals", () => {
    useFinishSetupReadinessContext.mockReturnValue({
      phase: "ready",
      context: {
        healthReady: true,
        healthLoadFailed: false,
        principalAdmin: false,
      },
      readyCount: 1,
      totalCount: 3,
    });

    render(<OnboardingOptionalSetupSection />);

    expect(screen.getByTestId("onboarding-optional-setup-delegation")).toBeInTheDocument();
    expect(screen.getByTestId("onboarding-optional-setup-delegation")).toHaveAttribute(
      "id",
      ONBOARDING_OPTIONAL_SETUP_HEADING_ID,
    );
    expect(screen.getByText(ONBOARDING_WORKSPACE_SETUP_ADMIN_DELEGATION)).toBeInTheDocument();
    expect(screen.queryByTestId("onboarding-optional-setup")).not.toBeInTheDocument();
    expect(screen.queryByTestId("optional-workspace-setup-list-stub")).not.toBeInTheDocument();
  });

  it("re-shows optional setup when dismissed but the finish-setup deep link hash is active", () => {
    window.localStorage.setItem("archlucid.finishSetupWizard.completed.v1", "1");
    window.location.hash = `#${ONBOARDING_OPTIONAL_SETUP_HEADING_ID}`;

    render(<OnboardingOptionalSetupSection />);

    expect(screen.getByTestId("onboarding-optional-setup")).toBeInTheDocument();
    expect(screen.getByTestId("optional-workspace-setup-list-stub")).toBeInTheDocument();
  });

  it("stays hidden when optional setup was dismissed and no finish-setup deep link is active", () => {
    window.localStorage.setItem("archlucid.finishSetupWizard.completed.v1", "1");

    render(<OnboardingOptionalSetupSection />);

    expect(screen.queryByTestId("onboarding-optional-setup")).not.toBeInTheDocument();
    expect(screen.queryByTestId("onboarding-optional-setup-delegation")).not.toBeInTheDocument();
  });

  it("renders a scroll anchor while loading when the finish-setup deep link hash is active", () => {
    useFinishSetupReadinessContext.mockReturnValue({
      phase: "loading",
      context: null,
      readyCount: 0,
      totalCount: 0,
    });
    window.location.hash = `#${ONBOARDING_OPTIONAL_SETUP_HEADING_ID}`;

    render(<OnboardingOptionalSetupSection />);

    expect(screen.getByTestId("onboarding-optional-setup-deep-link-loading")).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: FIRST_REVIEW_GUIDE_OPTIONAL_SETUP_TITLE })).toHaveAttribute(
      "id",
      ONBOARDING_OPTIONAL_SETUP_HEADING_ID,
    );
    expect(scrollDeepLink.scheduleScrollDeepLinkTargetIntoView).toHaveBeenCalledWith(
      ONBOARDING_OPTIONAL_SETUP_HEADING_ID,
    );
    expect(screen.queryByTestId("onboarding-optional-setup")).not.toBeInTheDocument();
  });

  it("restores the saved expansion without a disclosure query", () => {
    window.history.replaceState(null, "", "/architecture/first-review-guide");
    window.localStorage.setItem(
      "archlucid_onboarding_disclosure_optional_setup_v1",
      OPERATOR_HOME_DISCLOSURE_EXPANDED_VALUE,
    );

    render(<OnboardingOptionalSetupSection />);

    expect(screen.getByTestId("onboarding-optional-setup")).toHaveAttribute("data-expanded", "true");
  });

  it("opens the disclosure on a cold finish-setup deep link", () => {
    window.history.replaceState(null, "", `/architecture/first-review-guide#${ONBOARDING_OPTIONAL_SETUP_HEADING_ID}`);

    render(<OnboardingOptionalSetupSection />);

    expect(screen.getByTestId("onboarding-optional-setup")).toHaveAttribute("data-expanded", "true");
  });

  it("honors an explicit collapsed query instead of the saved expansion", () => {
    window.history.replaceState(null, "", "/architecture/first-review-guide?onboardingOptionalSetupOpen=0");
    window.localStorage.setItem(
      "archlucid_onboarding_disclosure_optional_setup_v1",
      OPERATOR_HOME_DISCLOSURE_EXPANDED_VALUE,
    );

    render(<OnboardingOptionalSetupSection />);

    expect(screen.getByTestId("onboarding-optional-setup")).toHaveAttribute("data-expanded", "false");
  });

  it("stays hidden while loading when no finish-setup deep link is active", () => {
    useFinishSetupReadinessContext.mockReturnValue({
      phase: "loading",
      context: null,
      readyCount: 0,
      totalCount: 0,
    });

    render(<OnboardingOptionalSetupSection />);

    expect(screen.queryByTestId("onboarding-optional-setup-deep-link-loading")).not.toBeInTheDocument();
  });

  it("respects dismissed optional setup on the first paint when the finish-setup hash is inactive", () => {
    window.localStorage.setItem("archlucid.finishSetupWizard.completed.v1", "1");

    render(<OnboardingOptionalSetupSection />);

    expect(screen.queryByTestId("onboarding-optional-setup")).not.toBeInTheDocument();
    expect(screen.queryByTestId("onboarding-optional-setup-delegation")).not.toBeInTheDocument();
  });

  it("treats legacy #finish-setup as an optional-setup deep link", () => {
    window.location.hash = "#finish-setup";

    render(<OnboardingOptionalSetupSection />);

    expect(screen.getByTestId("onboarding-optional-setup")).toBeInTheDocument();
    expect(scrollDeepLink.scheduleScrollDeepLinkTargetIntoView).toHaveBeenCalledWith(
      ONBOARDING_OPTIONAL_SETUP_HEADING_ID,
    );
  });
});
