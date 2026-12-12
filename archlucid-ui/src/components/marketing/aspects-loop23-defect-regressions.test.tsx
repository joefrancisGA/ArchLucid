import { fireEvent, render, screen, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { HeroEarlyAccessCta } from "@/components/marketing/HeroEarlyAccessCta";
import { MarketingEarlyAccessThanks } from "@/components/marketing/MarketingEarlyAccessForm";
import { MarketingFaqPageClient } from "@/components/marketing/MarketingFaqPageClient";
import { WelcomeMarketingProofAtGlanceSection } from "@/components/marketing/WelcomeMarketingProofAtGlanceSection";
import { PrivacyPolicyPageClient } from "@/components/marketing/privacy-policy/PrivacyPolicyPageClient";
import { OperatorHomeGate } from "@/components/operator-home/OperatorHomeGate";
import { readPrivacyPolicyMarkdown } from "@/lib/privacy-policy-marketing";
import {
  parsePrivacyPolicyMetadata,
  preparePrivacyPolicyBodyMarkdown,
  resolvePrivacyPolicyQuickNavLinks,
  resolvePrivacyPolicyRelatedDocuments,
} from "@/lib/privacy-policy-content";
import { extractHelpMarkdownHeadings } from "@/lib/help/help-markdown-headings";

vi.mock("@/components/marketing/MarketingAccessibilityMarkdownFragment", () => ({
  MarketingAccessibilityMarkdownFragment: () => <div data-testid="privacy-policy-markdown-mock" />,
}));

const { signedInState } = vi.hoisted(() => ({
  signedInState: { value: false },
}));

vi.mock("@/lib/auth-config", () => ({
  AUTH_MODE: "entra-jwt",
}));

vi.mock("@/lib/oidc/config", () => ({
  isJwtAuthMode: () => true,
}));

vi.mock("@/lib/oidc/session", () => ({
  isLikelySignedIn: () => signedInState.value,
}));

vi.mock("@/components/operator/OperatorNavAuthorityProvider", () => ({
  useOperatorNavAuthority: () => ({
    retryAuthorityLoad: vi.fn(),
    currentPrincipal: { syntheticReason: null },
  }),
}));

describe("ASPECTS-FE-D-46500 hero-intro-copy-corruption", () => {
  it("shows readable default hero early-access intro copy", () => {
    render(<HeroEarlyAccessCta defaultOpen />);

    expect(
      screen.getByText(
        /Request a conversation — this is not instant product access, checkout, or the same as a walkthrough-led pilot\./i,
      ),
    ).toBeInTheDocument();
    expect(screen.queryByText(/conversatio — his/i)).not.toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-46508 hero-thanks-missing-status-live-region", () => {
  it("announces hero-variant thanks with role=status", () => {
    render(<MarketingEarlyAccessThanks variant="hero" thanksCopy="Thanks — we will follow up." />);

    const thanks = screen.getByTestId("welcome-early-access-thanks");

    expect(thanks).toHaveAttribute("role", "status");
    expect(thanks.id.length).toBeGreaterThan(0);
  });
});

describe("ASPECTS-FE-D-46511 faq-security-section-heading-order", () => {
  it("renders the security-trust category heading before diligence CTAs inside the labeled section", () => {
    render(<MarketingFaqPageClient />);

    const securitySection = document.getElementById("security-trust");
    expect(securitySection).not.toBeNull();

    const diligence = within(securitySection as HTMLElement).getByTestId("marketing-faq-diligence-ctas");
    const categoryHeading = within(securitySection as HTMLElement).getByRole("heading", {
      level: 2,
      name: "Security & assurance",
    });

    expect(
      categoryHeading.compareDocumentPosition(diligence) & Node.DOCUMENT_POSITION_FOLLOWING,
    ).toBeTruthy();
  });
});

describe("ASPECTS-FE-D-46550 proof-card-copy-typo", () => {
  it("uses full 'not an ephemeral chat transcript' wording in proof cards", () => {
    render(<WelcomeMarketingProofAtGlanceSection />);

    expect(screen.getByText(/not an ephemeral chat transcript/i)).toBeInTheDocument();
    expect(document.body.textContent ?? "").not.toMatch(/milestone — ot an ephemeral/i);
  });
});

describe("ASPECTS-FE-D-46569 privacy-copy-link-static-aria-label", () => {
  it("updates the copy-link aria-label when copy state changes", async () => {
    const markdown = readPrivacyPolicyMarkdown();
    const metadata = parsePrivacyPolicyMetadata(markdown);
    const bodyMarkdown = preparePrivacyPolicyBodyMarkdown(markdown);
    const headings = extractHelpMarkdownHeadings(bodyMarkdown);

    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.defineProperty(navigator, "clipboard", {
      configurable: true,
      value: { writeText },
    });

    render(
      <PrivacyPolicyPageClient
        metadata={metadata}
        bodyMarkdown={bodyMarkdown}
        headings={headings}
        quickNavLinks={resolvePrivacyPolicyQuickNavLinks(headings)}
        relatedDocuments={resolvePrivacyPolicyRelatedDocuments(headings)}
      />,
    );

    const copyButton = screen.getByRole("button", { name: "Copy link to privacy policy" });

    fireEvent.click(copyButton);

    expect(await screen.findByRole("button", { name: "Link copied" })).toBeInTheDocument();
  });
});

describe("ASPECTS-FE-D-46605 operator-home-gate-jwt-unconditionally-opens", () => {
  it("keeps unsigned JWT visitors on the access gate loading shell", () => {
    signedInState.value = false;

    render(
      <OperatorHomeGate>
        <div data-testid="operator-home-children" />
      </OperatorHomeGate>,
    );

    expect(screen.getByTestId("operator-shell-access-gate-loading")).toBeInTheDocument();
    expect(screen.queryByTestId("operator-home-children")).not.toBeInTheDocument();
  });
});