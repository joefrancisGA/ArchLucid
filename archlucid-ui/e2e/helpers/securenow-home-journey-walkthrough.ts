import type { Page, TestInfo } from "@playwright/test";

import {
  SECURENOW_FINDINGS_PATH,
  SECURENOW_REMEDIATION_FACTORY_PATH,
  SECURENOW_REMEDIATION_PATTERNS_PATH,
} from "@/lib/governance/governance-route-paths";
import {
  SECURENOW_INFRASTRUCTURE_DECLARED_CONNECTIONS_PATH,
  SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH,
  SECURENOW_INFRASTRUCTURE_EXTRACT_UPLOAD_PATH,
  SECURENOW_INFRASTRUCTURE_RESOURCES_PATH,
  SECURENOW_REMEDIATION_INSTANCES_PATH,
} from "@/lib/governance/governance-infrastructure-route-paths";
import { ADMINISTRATION_CONNECTION_STATUS_PATH, CLOUD_CONNECTIONS_PATH } from "@/lib/integrations-nav-paths";
import { SECURENOW_COLLECTION_AGENT_PATH } from "@/lib/product-line/securenow-collection-agent-route";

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
  | "collect-collection-agent"
  | "collect-connection-status"
  | "collect-declared-connections"
  | "collect-diagrams"
  | "collect-manual-upload"
  | "collect-resources"
  | "collect-workspace-cta"
  | "remediate-factory"
  | "remediate-findings"
  | "remediate-instances"
  | "remediate-patterns";

type HomeJourneyWalkthroughStep = "workspace-status" | "home-section" | "destination";

const JOURNEY_BY_SCENARIO: Record<SecureNowHomeJourneyWalkthroughScenario, string> = {
  "collect-azure": "CW-006 pilot — J-collect from Home data sources",
  "collect-collection-agent": "CW-006 pilot — J-collect from Home collection agent row",
  "collect-connection-status": "CW-006 pilot — J-collect from Home data sources connection status",
  "collect-declared-connections": "CW-006 pilot — J-collect from Home declared connections row",
  "collect-manual-upload": "CW-006 pilot — J-collect from Home manual upload row",
  "collect-diagrams": "CW-006 pilot — J-collect/J-free-preview prep from Home Environment diagrams",
  "collect-resources": "CW-006 pilot — J-collect from Home Environment table",
  "collect-workspace-cta": "CW-006 pilot — J-collect from Home workspace status primary CTA",
  "remediate-factory": "CW-006 pilot — J-remediate from Home remediation table",
  "remediate-findings": "CW-006 pilot — J-remediate from Home findings table",
  "remediate-instances": "CW-006 pilot — J-remediate from Home remediation tracker row",
  "remediate-patterns": "CW-006 pilot — J-remediate from Home remediation patterns row",
};

const GOAL_BY_SCENARIO: Record<SecureNowHomeJourneyWalkthroughScenario, string> = {
  "collect-azure":
    "From SecureNow Home, follow the recommended Azure connections row into cloud connections setup.",
  "collect-collection-agent":
    "From SecureNow Home, follow the Collection agent row into run status.",
  "collect-connection-status":
    "From SecureNow Home, follow the Connection status row in Data sources into integration readiness.",
  "collect-declared-connections":
    "From SecureNow Home, follow Declared connections into the declarations workbench.",
  "collect-manual-upload":
    "From SecureNow Home, follow Manual upload into extract upload settings.",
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
  "remediate-patterns":
    "From SecureNow Home, follow Remediation patterns into the pattern catalog.",
};

const STEPS_ASSERTED: Record<SecureNowHomeJourneyWalkthroughScenario, readonly string[]> = {
  "collect-azure": [
    "On Home, open the Data sources section with Azure connections recommended first.",
    `Use the visible link to ${CLOUD_CONNECTIONS_PATH}.`,
    "Land on cloud connections with Connection options visible.",
  ],
  "collect-collection-agent": [
    "On Home, open the Data sources section and choose Collection agent.",
    `Use the visible link to ${SECURENOW_COLLECTION_AGENT_PATH}.`,
    "Land on collection agent with claim discipline visible.",
  ],
  "collect-connection-status": [
    "On Home, open the Data sources section and choose Connection status.",
    `Use the visible link to ${ADMINISTRATION_CONNECTION_STATUS_PATH}.`,
    "Land on connection status primary content.",
  ],
  "collect-declared-connections": [
    "On Home, open the Data sources section and choose Declared connections.",
    `Use the visible link to ${SECURENOW_INFRASTRUCTURE_DECLARED_CONNECTIONS_PATH}.`,
    "Land on declared connections workbench primary content.",
  ],
  "collect-manual-upload": [
    "On Home, open the Data sources section and choose Manual upload.",
    `Use the visible link to ${SECURENOW_INFRASTRUCTURE_EXTRACT_UPLOAD_PATH}.`,
    "Land on extract upload settings primary content.",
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
  "remediate-patterns": [
    "On Home, open the Remediation section and choose Remediation patterns.",
    `Use the visible link to ${SECURENOW_REMEDIATION_PATTERNS_PATH}.`,
    "Land on remediation patterns page shell.",
  ],
};

const ENTRY_BY_SCENARIO: Record<SecureNowHomeJourneyWalkthroughScenario, string> = {
  "collect-azure": "SecureNow Home (`/`) grouped sections — Data sources table.",
  "collect-collection-agent": "SecureNow Home (`/`) grouped sections — Data sources table (Collection agent row).",
  "collect-connection-status": "SecureNow Home (`/`) grouped sections — Data sources table (Connection status row).",
  "collect-declared-connections": "SecureNow Home (`/`) grouped sections — Data sources table (Declared connections row).",
  "collect-manual-upload": "SecureNow Home (`/`) grouped sections — Data sources table (Manual upload row).",
  "collect-resources": "SecureNow Home (`/`) grouped sections — Environment table.",
  "collect-diagrams": "SecureNow Home (`/`) grouped sections — Environment table (Diagrams row).",
  "collect-workspace-cta": "SecureNow Home (`/`) workspace status block (first screen).",
  "remediate-factory": "SecureNow Home (`/`) grouped sections — Remediation table.",
  "remediate-findings": "SecureNow Home (`/`) grouped sections — Findings table.",
  "remediate-instances": "SecureNow Home (`/`) grouped sections — Remediation table (tracker row).",
  "remediate-patterns": "SecureNow Home (`/`) grouped sections — Remediation table (patterns row).",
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