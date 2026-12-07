import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { PolicyPackDeltaDemoHelpClaimDisciplineStrip } from "@/components/help/PolicyPackDeltaDemoHelpClaimDisciplineStrip";
import { PreferencesHelpClaimDisciplineStrip } from "@/components/help/PreferencesHelpClaimDisciplineStrip";
import { PriorManifestRetrievalHelpClaimDisciplineStrip } from "@/components/help/PriorManifestRetrievalHelpClaimDisciplineStrip";
import { ProcurementHelpClaimDisciplineStrip } from "@/components/help/ProcurementHelpClaimDisciplineStrip";
import { RepeatReviewLoopHelpClaimDisciplineStrip } from "@/components/help/RepeatReviewLoopHelpClaimDisciplineStrip";
import { ReviewGuideHelpClaimDisciplineStrip } from "@/components/help/ReviewGuideHelpClaimDisciplineStrip";
import { ReviewPackagesHelpClaimDisciplineStrip } from "@/components/help/ReviewPackagesHelpClaimDisciplineStrip";
import { RoiSummaryHelpClaimDisciplineStrip } from "@/components/help/RoiSummaryHelpClaimDisciplineStrip";
import { ScopeHelpClaimDisciplineStrip } from "@/components/help/ScopeHelpClaimDisciplineStrip";
import { ServiceNowIntegrationHelpClaimDisciplineStrip } from "@/components/help/ServiceNowIntegrationHelpClaimDisciplineStrip";
import { SlackIntegrationHelpClaimDisciplineStrip } from "@/components/help/SlackIntegrationHelpClaimDisciplineStrip";
import { SponsorSummaryHelpClaimDisciplineStrip } from "@/components/help/SponsorSummaryHelpClaimDisciplineStrip";
import { StandardsRulesHelpClaimDisciplineStrip } from "@/components/help/StandardsRulesHelpClaimDisciplineStrip";
import { SystemHealthHelpClaimDisciplineStrip } from "@/components/help/SystemHealthHelpClaimDisciplineStrip";
import { TeamsIntegrationHelpClaimDisciplineStrip } from "@/components/help/TeamsIntegrationHelpClaimDisciplineStrip";
import { TroubleshootingHelpClaimDisciplineStrip } from "@/components/help/TroubleshootingHelpClaimDisciplineStrip";
import { WebhooksIntegrationHelpClaimDisciplineStrip } from "@/components/help/WebhooksIntegrationHelpClaimDisciplineStrip";
import { WorkspaceSettingsHelpClaimDisciplineStrip } from "@/components/help/WorkspaceSettingsHelpClaimDisciplineStrip";

const STRIP_CASES = [
  {
    defectId: "ASPECTS-FE-D-46253",
    Strip: PolicyPackDeltaDemoHelpClaimDisciplineStrip,
    testId: "help-policy-pack-delta-demo-claim-discipline-strip",
    heading: "What this guide is not",
  },
  {
    defectId: "ASPECTS-FE-D-46255",
    Strip: PreferencesHelpClaimDisciplineStrip,
    testId: "help-preferences-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46257",
    Strip: PriorManifestRetrievalHelpClaimDisciplineStrip,
    testId: "help-prior-manifest-retrieval-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46260",
    Strip: ProcurementHelpClaimDisciplineStrip,
    testId: "help-procurement-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46266",
    Strip: RepeatReviewLoopHelpClaimDisciplineStrip,
    testId: "help-repeat-review-loop-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46271",
    Strip: ReviewGuideHelpClaimDisciplineStrip,
    testId: "help-review-guide-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46274",
    Strip: ReviewPackagesHelpClaimDisciplineStrip,
    testId: "help-review-packages-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46275",
    Strip: RoiSummaryHelpClaimDisciplineStrip,
    testId: "help-roi-summary-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46277",
    Strip: ScopeHelpClaimDisciplineStrip,
    testId: "help-scope-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46287",
    Strip: ServiceNowIntegrationHelpClaimDisciplineStrip,
    testId: "help-servicenow-integration-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46289",
    Strip: SlackIntegrationHelpClaimDisciplineStrip,
    testId: "help-slack-integration-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46298",
    Strip: SponsorSummaryHelpClaimDisciplineStrip,
    testId: "help-sponsor-report-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46300",
    Strip: StandardsRulesHelpClaimDisciplineStrip,
    testId: "help-standards-rules-claim-discipline-strip",
    heading: "What standards & rules is not",
  },
  {
    defectId: "ASPECTS-FE-D-46306",
    Strip: SystemHealthHelpClaimDisciplineStrip,
    testId: "help-system-health-claim-discipline-strip",
    heading: "What system health is not",
  },
  {
    defectId: "ASPECTS-FE-D-46308",
    Strip: TeamsIntegrationHelpClaimDisciplineStrip,
    testId: "help-teams-integration-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46310",
    Strip: TroubleshootingHelpClaimDisciplineStrip,
    testId: "help-troubleshooting-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46313",
    Strip: WebhooksIntegrationHelpClaimDisciplineStrip,
    testId: "help-webhooks-integration-claim-discipline-strip",
    heading: "What this guide does not cover",
  },
  {
    defectId: "ASPECTS-FE-D-46315",
    Strip: WorkspaceSettingsHelpClaimDisciplineStrip,
    testId: "help-workspace-settings-claim-discipline-strip",
    heading: "What this guide is not",
  },
] as const;

describe("loop22 help claim-discipline strips (TB-2092 landmark naming)", () => {
  it.each(STRIP_CASES)("$defectId names the complementary aside with an h2", ({ Strip, testId, heading }) => {
    render(<Strip />);

    const aside = screen.getByTestId(testId);
    expect(aside.tagName).toBe("ASIDE");
    expect(aside).toHaveAttribute("aria-labelledby");
    expect(screen.getByRole("heading", { level: 2, name: heading })).toBeInTheDocument();
  });
});