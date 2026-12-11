import type { Page, TestInfo } from "@playwright/test";

import { SECURENOW_REMEDIATION_FACTORY_PATH } from "@/lib/governance/governance-route-paths";
import {
  SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH,
  SECURENOW_INFRASTRUCTURE_RESOURCES_PATH,
  SECURENOW_REMEDIATION_INSTANCES_PATH,
} from "@/lib/governance/governance-infrastructure-route-paths";
import { SECURENOW_FINDINGS_PATH } from "@/lib/governance/governance-route-paths";
import { ADMINISTRATION_CONNECTION_STATUS_PATH, CLOUD_CONNECTIONS_PATH } from "@/lib/integrations-nav-paths";

import { createCognitiveWalkthroughCapture } from "./cognitive-walkthrough-capture";

const HOME_JOURNEY_EXCLUDED = [
  "Live Azure collection or connector health",
  "Signed-in preview grants (G-QA-08)",
  "Human usability observation",
] as const;

const HOME_JOURNEY_PARTICIPANT =
  "A signed-in SecureNow operator using the synthetic mock shell (ReadAuthority fixture).";

export type SecureNowHomeJourneyWalkthroughScenario =
  | "collect-azure"
  | "collect-connection-status"
  | "collect-diagrams"
  | "collect-resources"
  | "collect-workspace-cta"
  | "remediate-factory"
  | "remediate-findings"
  | "remediate-instances";

type HomeJourneyWalkthroughStep = "workspace-status" | "home-section" | "destination";

const JOURNEY_BY_SCENARIO: Record<SecureNowHomeJourneyWalkthroughScenario, string> = {
  "collect-azure": "CW-006 pilot — J-collect from Home data sources",
  "collect-connection-status": "CW-006 pilot — J-collect from Home data sources connection status",
  "collect-diagrams": "CW-006 pilot — J-collect/J-free-preview prep from Home Environment diagrams",
  "collect-resources": "CW-006 pilot — J-collect from Home Environment table",
  "collect-workspace-cta": "CW-006 pilot — J-collect from Home workspace status primary CTA",
  "remediate-factory": "CW-006 pilot — J-remediate from Home remediation table",
  "remediate-findings": "CW-006 pilot — J-remediate from Home findings table",
  "remediate-instances": "CW-006 pilot — J-remediate from Home remediation tracker row",
};

const GOAL_BY_SCENARIO: Record<SecureNowHomeJourneyWalkthroughScenario, string> = {
  "collect-azure":
    "From SecureNow Home, follow the recommended Azure connections row into cloud connections setup.",
  "collect-connection-status":
    "From SecureNow Home, follow the Connection status row in Data sources into integration readiness.",
  "collect-resources":
    "From SecureNow Home, follow the recommended Resources row into the resource explorer.",
  "collect-diagrams":
    "From SecureNow Home, follow the Diagrams row into the diagrams workbench.",
  "collect-workspace-cta":
    "From SecureNow Home workspace status, use the primary CTA to continue collection setup.",
  "remediate-factory":
    "From SecureNow Home, follow the recommended Priorities & waves row into the remediation factory.",
  "remediate-findings":
    "From SecureNow Home, follow the All findings row into the findings queue.",
  "remediate-instances":
    "From SecureNow Home, follow the Remediation tracker row into the instances workbench.",
};

const STEPS_ASSERTED: Record<SecureNowHomeJourneyWalkthroughScenario, readonly string[]> = {
  "collect-azure": [
    "On Home, open the Data sources section with Azure connections recommended first.",
    `Use the visible link to ${CLOUD_CONNECTIONS_PATH}.`,
    "Land on cloud connections with Connection options visible.",
  ],
  "collect-connection-status": [
    "On Home, open the Data sources section and choose Connection status.",
    `Use the visible link to ${ADMINISTRATION_CONNECTION_STATUS_PATH}.`,
    "Land on connection status primary content.",
  ],
  "collect-resources": [
    "On Home, open the Environment section with Resources recommended first.",
    `Use the visible link to ${SECURENOW_INFRASTRUCTURE_RESOURCES_PATH}.`,
    "Land on the infrastructure resource explorer workbench.",
  ],
  "collect-diagrams": [
    "On Home, open the Environment section and choose Diagrams.",
    `Use the visible link to ${SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH}.`,
    "Land on the infrastructure diagrams workbench shell.",
  ],
  "collect-workspace-cta": [
    "On Home, read workspace status and the primary next-step CTA.",
    "Use the workspace status primary button.",
    `Land on ${CLOUD_CONNECTIONS_PATH} or a collection-setup anchor on that page.`,
  ],
  "remediate-factory": [
    "On Home, open the Remediation section with Priorities & waves recommended first.",
    `Use the visible link to ${SECURENOW_REMEDIATION_FACTORY_PATH}.`,
    "Land on remediation factory page shell.",
  ],
  "remediate-findings": [
    "On Home, open the Findings section.",
    `Use the visible link to ${SECURENOW_FINDINGS_PATH}.`,
    "Land on the governance findings queue body.",
  ],
  "remediate-instances": [
    "On Home, open the Remediation section and choose Remediation tracker.",
    `Use the visible link to ${SECURENOW_REMEDIATION_INSTANCES_PATH}.`,
    "Land on the infrastructure remediation board.",
  ],
};

const ENTRY_BY_SCENARIO: Record<SecureNowHomeJourneyWalkthroughScenario, string> = {
  "collect-azure": "SecureNow Home (`/`) grouped sections — Data sources table.",
  "collect-connection-status": "SecureNow Home (`/`) grouped sections — Data sources table (Connection status row).",
  "collect-resources": "SecureNow Home (`/`) grouped sections — Environment table.",
  "collect-diagrams": "SecureNow Home (`/`) grouped sections — Environment table (Diagrams row).",
  "collect-workspace-cta": "SecureNow Home (`/`) workspace status block (first screen).",
  "remediate-factory": "SecureNow Home (`/`) grouped sections — Remediation table.",
  "remediate-findings": "SecureNow Home (`/`) grouped sections — Findings table.",
  "remediate-instances": "SecureNow Home (`/`) grouped sections — Remediation table (tracker row).",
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