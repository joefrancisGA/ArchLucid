import { render } from "@testing-library/react";
import { axe, toHaveNoViolations } from "jest-axe";
import { describe, expect, it } from "vitest";

import { SecureNowAccessibilityPageView } from "@/app/(operator)/administration/securenow-accessibility/SecureNowAccessibilityPageView";
import { SecureNowAcceleratorIndexPageView } from "@/app/(operator)/administration/securenow-accelerator-index/SecureNowAcceleratorIndexPageView";
import { SecureNowComplianceNotesPageView } from "@/app/(operator)/administration/securenow-compliance-notes/SecureNowComplianceNotesPageView";
import { SecureNowFirstHourPageView } from "@/app/(operator)/administration/securenow-first-hour/SecureNowFirstHourPageView";
import { SecureNowInvestigationEffortPageView } from "@/app/(operator)/administration/securenow-investigation-effort/SecureNowInvestigationEffortPageView";
import { SecureNowPilotDecisionPageView } from "@/app/(operator)/administration/securenow-pilot-decision/SecureNowPilotDecisionPageView";
import { SecureNowQuotePacketPageView } from "@/app/(operator)/administration/securenow-quote-packet/SecureNowQuotePacketPageView";
import { SecureNowPilotSpinePageView } from "@/app/(operator)/administration/securenow-pilot-spine/SecureNowPilotSpinePageView";
import { SecureNowReadoutPackPageView } from "@/app/(operator)/administration/securenow-readout-pack/SecureNowReadoutPackPageView";
import { SecureNowReviewerPacketPageView } from "@/app/(operator)/administration/securenow-reviewer-packet/SecureNowReviewerPacketPageView";
import { SecureNowReturnReasonsPageView } from "@/app/(operator)/administration/securenow-return-reasons/SecureNowReturnReasonsPageView";
import { SecureNowScenarioWalksPageView } from "@/app/(operator)/administration/securenow-scenario-walks/SecureNowScenarioWalksPageView";
import { SecureNowSponsorPathPageView } from "@/app/(operator)/administration/securenow-sponsor-path/SecureNowSponsorPathPageView";
import { SecureNowSelfServicePageView } from "@/app/(operator)/administration/securenow-self-service/SecureNowSelfServicePageView";
import { SecureNowSkuCardView } from "@/app/(marketing)/securenow-sku/SecureNowSkuCardView";
import { SecureNowSampleView } from "@/app/(marketing)/securenow-sample/SecureNowSampleView";
import { WhySecureNowDraftView } from "@/app/(marketing)/why-securenow/WhySecureNowDraftView";

expect.extend(toHaveNoViolations);

describe("SecureNow accessibility surfaces — axe", () => {
  it("has no serious axe violations on the operator accessibility page", async () => {
    const { container } = render(<SecureNowAccessibilityPageView />);

    expect(await axe(container)).toHaveNoViolations();
  });

  it("has no serious axe violations on the Why SecureNow draft", async () => {
    const { container } = render(<WhySecureNowDraftView />);

    expect(await axe(container)).toHaveNoViolations();
  });

  it.each([
    ["first hour", <SecureNowFirstHourPageView key="first-hour" />],
    ["compliance notes", <SecureNowComplianceNotesPageView key="compliance-notes" />],
    ["self-service", <SecureNowSelfServicePageView key="self-service" />],
    ["return reasons", <SecureNowReturnReasonsPageView key="return-reasons" />],
    ["pilot decision", <SecureNowPilotDecisionPageView key="pilot-decision" />],
    ["quote packet SN-EVAL", <SecureNowQuotePacketPageView key="quote-packet" />],
    ["pilot spine", <SecureNowPilotSpinePageView key="pilot-spine" />],
    ["reviewer packet", <SecureNowReviewerPacketPageView key="reviewer-packet" />],
    ["readout pack", <SecureNowReadoutPackPageView key="readout-pack" />],
    ["investigation effort", <SecureNowInvestigationEffortPageView key="investigation-effort" />],
    ["public synthetic sample", <SecureNowSampleView key="public-synthetic-sample" />],
    ["public SKU card", <SecureNowSkuCardView key="public-sku-card" />],
  ])("has no serious axe violations on the SecureNow %s page", async (_label, view) => {
    const { container } = render(view);

    expect(await axe(container)).toHaveNoViolations();
  });
});


describe("SecureNow administration in the operator shell", () => {
  it.each([
    ["accessibility", <SecureNowAccessibilityPageView key="accessibility" />],
    ["accelerator index", <SecureNowAcceleratorIndexPageView key="accelerator-index" />],
    ["compliance notes", <SecureNowComplianceNotesPageView key="compliance-notes" />],
    ["first hour", <SecureNowFirstHourPageView key="first-hour" />],
    ["investigation effort", <SecureNowInvestigationEffortPageView key="investigation-effort" />],
    ["pilot decision", <SecureNowPilotDecisionPageView key="pilot-decision" />],
    ["pilot spine", <SecureNowPilotSpinePageView key="pilot-spine" />],
    ["quote packet", <SecureNowQuotePacketPageView key="quote-packet" />],
    ["readout pack", <SecureNowReadoutPackPageView key="readout-pack" />],
    ["reviewer packet", <SecureNowReviewerPacketPageView key="reviewer-packet" />],
    ["return reasons", <SecureNowReturnReasonsPageView key="return-reasons" />],
    ["scenario walks", <SecureNowScenarioWalksPageView key="scenario-walks" />],
    ["self-service", <SecureNowSelfServicePageView key="self-service" />],
    ["sponsor path", <SecureNowSponsorPathPageView key="sponsor-path" />],
  ])("keeps one main landmark and one skip target on %s", (_label, view) => {
    // AppShellClient owns the skip target in both full and minimal operator chrome.
    const { container, getByRole, getAllByRole } = render(
      <>
        <a href="#main-content">Skip to main content</a>
        <main id="main-content" tabIndex={-1}>
          {view}
        </main>
      </>,
    );

    const skipLink = getByRole("link", { name: "Skip to main content" });
    expect(skipLink).toHaveAttribute("href", "#main-content");
    const targets = container.querySelectorAll("#main-content");
    expect(targets).toHaveLength(1);
    expect(targets[0]).toBe(getByRole("main"));
    expect(targets[0]).toContainElement(getAllByRole("heading")[0]);
  });
});
