import type { Page, TestInfo } from "@playwright/test";

import {
  INTEGRATIONS_JIRA_PATH,
  INTEGRATIONS_SERVICENOW_PATH,
  INTEGRATIONS_TEAMS_PATH,
} from "@/lib/integrations-nav-paths";
import { SECURENOW_INTEGRATION_NAV_GROUP_ID } from "@/lib/product-line/securenow-nav-reshape";
import { SECURENOW_NAV_LABELS } from "@/lib/product-line/securenow-nav-labels";

import { createCognitiveWalkthroughCapture } from "./cognitive-walkthrough-capture";

const SIDEBAR_JOURNEY_EXCLUDED = [
  "Live connector OAuth or secret configuration",
  "Signed-in preview grants (G-QA-08)",
  "Human usability observation",
] as const;

const SIDEBAR_JOURNEY_PARTICIPANT =
  "A signed-in SecureNow operator using the synthetic mock shell (ReadAuthority fixture).";

export type SecureNowSidebarJourneyWalkthroughScenario = "sidebar-jira" | "sidebar-servicenow" | "sidebar-teams";

type SidebarJourneyWalkthroughStep = "sidebar-group" | "destination";

const JOURNEY_BY_SCENARIO: Record<SecureNowSidebarJourneyWalkthroughScenario, string> = {
  "sidebar-jira": "CW-006 pilot — J-collect outbound from Integrations sidebar (Jira)",
  "sidebar-servicenow": "CW-006 pilot — J-collect outbound from Integrations sidebar (ServiceNow)",
  "sidebar-teams": "CW-006 pilot — J-collect outbound from Integrations sidebar (Teams)",
};

const GOAL_BY_SCENARIO: Record<SecureNowSidebarJourneyWalkthroughScenario, string> = {
  "sidebar-jira": "From the Security sidebar Integrations group, open the Jira integration hub.",
  "sidebar-servicenow": "From the Security sidebar Integrations group, open the ServiceNow integration hub.",
  "sidebar-teams": "From the Security sidebar Integrations group, open the Teams notifications hub.",
};

const STEPS_ASSERTED: Record<SecureNowSidebarJourneyWalkthroughScenario, readonly string[]> = {
  "sidebar-jira": [
    "Expand the Integrations sidebar group if collapsed.",
    `Choose ${SECURENOW_NAV_LABELS[INTEGRATIONS_JIRA_PATH]} in the sidebar.`,
    "Land on Jira connection status primary content.",
  ],
  "sidebar-servicenow": [
    "Expand the Integrations sidebar group if collapsed.",
    `Choose ${SECURENOW_NAV_LABELS[INTEGRATIONS_SERVICENOW_PATH]} in the sidebar.`,
    "Land on the ServiceNow integration page shell.",
  ],
  "sidebar-teams": [
    "Expand the Integrations sidebar group if collapsed.",
    `Choose ${SECURENOW_NAV_LABELS[INTEGRATIONS_TEAMS_PATH]} in the sidebar.`,
    "Land on the Teams integration page with connection status.",
  ],
};

const ENTRY_BY_SCENARIO: Record<SecureNowSidebarJourneyWalkthroughScenario, string> = {
  "sidebar-jira": "SecureNow operator shell — primary sidebar Integrations group.",
  "sidebar-servicenow": "SecureNow operator shell — primary sidebar Integrations group.",
  "sidebar-teams": "SecureNow operator shell — primary sidebar Integrations group.",
};

/** Integrations sidebar hops — signed-in mock shell. */
export async function createSecureNowSidebarJourneyWalkthrough(
  page: Page,
  testInfo: TestInfo,
  scenario: SecureNowSidebarJourneyWalkthroughScenario,
) {
  return createCognitiveWalkthroughCapture<SidebarJourneyWalkthroughStep>(page, testInfo, {
    enabled: process.env.SECURENOW_SIDEBAR_JOURNEY_WALKTHROUGH_CAPTURE === "1",
    journey: JOURNEY_BY_SCENARIO[scenario],
    goal: GOAL_BY_SCENARIO[scenario],
    entry: ENTRY_BY_SCENARIO[scenario],
    stepsAsserted: STEPS_ASSERTED[scenario],
    participant: SIDEBAR_JOURNEY_PARTICIPANT,
    excluded: SIDEBAR_JOURNEY_EXCLUDED,
  });
}

export async function expandSecureNowIntegrationsSidebarGroup(page: Page): Promise<void> {
  const toggle = page.getByTestId(`sidebar-group-toggle-${SECURENOW_INTEGRATION_NAV_GROUP_ID}`);
  await toggle.scrollIntoViewIfNeeded();

  if ((await toggle.getAttribute("aria-expanded")) !== "true") {
    await toggle.click();
  }
}

/** Jira and ServiceNow nav links require Admin; mock cognitive host defaults to Operator. */
export async function prepareMockAdminPrincipalForSidebarJourneys(page: Page): Promise<void> {
  const adminMeBody = JSON.stringify({
    name: "CW sidebar mock admin",
    claims: [{ type: "roles", value: "Admin" }],
    hasCommittedArchitectureReview: true,
  });

  await page.route("**/api/proxy/**/me", async (route) => {
    if (route.request().method() !== "GET") {
      await route.continue();

      return;
    }

    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: adminMeBody,
    });
  });
}