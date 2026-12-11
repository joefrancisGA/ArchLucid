import type { Page, TestInfo } from "@playwright/test";

import { CLOUD_CONNECTIONS_PATH } from "@/lib/integrations-nav-paths";
import { SECURENOW_REMEDIATION_FACTORY_PATH } from "@/lib/governance/governance-route-paths";

import { createCognitiveWalkthroughCapture } from "./cognitive-walkthrough-capture";

const HOME_JOURNEY_EXCLUDED = [
  "Live Azure collection or connector health",
  "Signed-in preview grants (G-QA-08)",
  "Human usability observation",
] as const;

const HOME_JOURNEY_PARTICIPANT =
  "A signed-in SecureNow operator using the synthetic mock shell (ReadAuthority fixture).";

export type SecureNowHomeJourneyWalkthroughScenario = "collect-azure" | "remediate-factory";

type HomeJourneyWalkthroughStep = "home-section" | "destination";

const JOURNEY_BY_SCENARIO: Record<SecureNowHomeJourneyWalkthroughScenario, string> = {
  "collect-azure": "CW-006 pilot — J-collect from Home data sources",
  "remediate-factory": "CW-006 pilot — J-remediate from Home remediation table",
};

const GOAL_BY_SCENARIO: Record<SecureNowHomeJourneyWalkthroughScenario, string> = {
  "collect-azure":
    "From SecureNow Home, follow the recommended Azure connections row into cloud connections setup.",
  "remediate-factory":
    "From SecureNow Home, follow the recommended Priorities & waves row into the remediation factory.",
};

const STEPS_ASSERTED: Record<SecureNowHomeJourneyWalkthroughScenario, readonly string[]> = {
  "collect-azure": [
    "On Home, open the Data sources section with Azure connections recommended first.",
    `Use the visible link to ${CLOUD_CONNECTIONS_PATH}.`,
    "Land on cloud connections with Connection options visible.",
  ],
  "remediate-factory": [
    "On Home, open the Remediation section with Priorities & waves recommended first.",
    `Use the visible link to ${SECURENOW_REMEDIATION_FACTORY_PATH}.`,
    "Land on remediation factory page shell.",
  ],
};

const ENTRY_BY_SCENARIO: Record<SecureNowHomeJourneyWalkthroughScenario, string> = {
  "collect-azure": "SecureNow Home (`/`) grouped sections — Data sources table.",
  "remediate-factory": "SecureNow Home (`/`) grouped sections — Remediation table.",
};

/** J-collect / J-remediate home hops — signed-in mock shell. */
export async function createSecureNowHomeJourneyWalkthrough(
  page: Page,
  testInfo: TestInfo,
  scenario: SecureNowHomeJourneyWalkthroughScenario,
) {
  return createCognitiveWalkthroughCapture<HomeJourneyWalkthroughStep>(page, testInfo, {
    enabled: process.env.SECURENOW_HOME_JOURNEY_WALKTHROUGH_CAPTURE === "1",
    journey: JOURNEY_BY_SCENARIO[scenario],
    goal: GOAL_BY_SCENARIO[scenario],
    entry: ENTRY_BY_SCENARIO[scenario],
    stepsAsserted: STEPS_ASSERTED[scenario],
    participant: HOME_JOURNEY_PARTICIPANT,
    excluded: HOME_JOURNEY_EXCLUDED,
  });
}