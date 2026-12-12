import type { Page, TestInfo } from "@playwright/test";

import {
  CLOUD_CONNECTIONS_PATH,
  INTEGRATIONS_JIRA_PATH,
  INTEGRATIONS_SERVICENOW_PATH,
  INTEGRATIONS_TEAMS_PATH,
} from "@/lib/integrations-nav-paths";
import {
  SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH,
  SECURENOW_INFRASTRUCTURE_RESOURCES_PATH,
} from "@/lib/governance/governance-infrastructure-route-paths";
import { SECURENOW_AUDIT_EVIDENCE_PATH } from "@/lib/audit-evidence-lineage-route";
import {
  SECURENOW_POLICY_PACKS_PATH,
  SECURENOW_REMEDIATION_FACTORY_PATH,
  SECURENOW_REMEDIATION_PATTERNS_PATH,
  SECURENOW_STANDARDS_AND_RULES_PATH,
} from "@/lib/governance/governance-route-paths";
import { SECURENOW_REMEDIATION_INSTANCES_PATH } from "@/lib/governance/governance-infrastructure-route-paths";
import {
  SECURENOW_COMPLIANCE_NAV_GROUP_ID,
  SECURENOW_DATA_SOURCES_NAV_GROUP_ID,
  SECURENOW_ENVIRONMENT_NAV_GROUP_ID,
  SECURENOW_INTEGRATION_NAV_GROUP_ID,
  SECURENOW_REMEDIATION_NAV_GROUP_ID,
} from "@/lib/product-line/securenow-nav-reshape";
import { SECURENOW_NAV_LABELS } from "@/lib/product-line/securenow-nav-labels";

import { createCognitiveWalkthroughCapture } from "./cognitive-walkthrough-capture";

const SIDEBAR_JOURNEY_EXCLUDED = [
  "Live connector OAuth or secret configuration",
  "Signed-in preview grants (G-QA-08)",
  "Human usability observation",
] as const;

const SIDEBAR_JOURNEY_PARTICIPANT =
  "A signed-in SecureNow operator using the synthetic mock shell (ReadAuthority fixture).";

export type SecureNowSidebarJourneyWalkthroughScenario =
  | "sidebar-cloud-connections"
  | "sidebar-compliance-audit"
  | "sidebar-compliance-policy"
  | "sidebar-compliance-standards"
  | "sidebar-environment-diagrams"
  | "sidebar-environment-resources"
  | "sidebar-jira"
  | "sidebar-remediation-factory"
  | "sidebar-remediation-instances"
  | "sidebar-remediation-patterns"
  | "sidebar-servicenow"
  | "sidebar-teams";

type SidebarJourneyWalkthroughStep = "sidebar-group" | "destination";

const JOURNEY_BY_SCENARIO: Record<SecureNowSidebarJourneyWalkthroughScenario, string> = {
  "sidebar-cloud-connections": "CW-006 pilot — J-collect from Data sources sidebar (Azure connections)",
  "sidebar-compliance-audit": "CW-006 pilot — J-remediate from Compliance sidebar (Audit evidence)",
  "sidebar-compliance-policy": "CW-006 pilot — J-remediate from Compliance sidebar (Policy packs)",
  "sidebar-compliance-standards": "CW-006 pilot — J-remediate from Compliance sidebar (Standards and rules)",
  "sidebar-environment-diagrams": "CW-006 pilot — J-collect from Environment sidebar (Diagrams)",
  "sidebar-environment-resources": "CW-006 pilot — J-collect from Environment sidebar (Resources)",
  "sidebar-jira": "CW-006 pilot — J-collect outbound from Integrations sidebar (Jira)",
  "sidebar-remediation-factory": "CW-006 pilot — J-remediate from Remediation sidebar (Priorities & waves)",
  "sidebar-remediation-instances": "CW-006 pilot — J-remediate from Remediation sidebar (Remediation tracker)",
  "sidebar-remediation-patterns": "CW-006 pilot — J-remediate from Remediation sidebar (Remediation patterns)",
  "sidebar-servicenow": "CW-006 pilot — J-collect outbound from Integrations sidebar (ServiceNow)",
  "sidebar-teams": "CW-006 pilot — J-collect outbound from Integrations sidebar (Teams)",
};

const GOAL_BY_SCENARIO: Record<SecureNowSidebarJourneyWalkthroughScenario, string> = {
  "sidebar-cloud-connections":
    "From the Security sidebar Data sources group, open Azure connections setup.",
  "sidebar-compliance-audit":
    "From the Security sidebar Compliance group, open the audit evidence lookup shell.",
  "sidebar-compliance-policy":
    "From the Security sidebar Compliance group, open the policy packs operator surface.",
  "sidebar-compliance-standards":
    "From the Security sidebar Compliance group, open standards and rules governance.",
  "sidebar-environment-diagrams":
    "From the Security sidebar Environment group, open the diagrams workbench.",
  "sidebar-environment-resources":
    "From the Security sidebar Environment group, open the resource explorer.",
  "sidebar-jira": "From the Security sidebar Integrations group, open the Jira integration hub.",
  "sidebar-remediation-factory":
    "From the Security sidebar Remediation group, open priorities and waves (remediation factory).",
  "sidebar-remediation-instances":
    "From the Security sidebar Remediation group, open the remediation tracker board.",
  "sidebar-remediation-patterns":
    "From the Security sidebar Remediation group, open remediation patterns catalog.",
  "sidebar-servicenow": "From the Security sidebar Integrations group, open the ServiceNow integration hub.",
  "sidebar-teams": "From the Security sidebar Integrations group, open the Teams notifications hub.",
};

const STEPS_ASSERTED: Record<SecureNowSidebarJourneyWalkthroughScenario, readonly string[]> = {
  "sidebar-cloud-connections": [
    "Expand the Data sources sidebar group if collapsed.",
    `Choose ${SECURENOW_NAV_LABELS[CLOUD_CONNECTIONS_PATH]} in the sidebar.`,
    "Land on cloud connections with Connection options visible.",
  ],
  "sidebar-environment-diagrams": [
    "Expand the Environment sidebar group if collapsed.",
    `Choose ${SECURENOW_NAV_LABELS[SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH]} in the sidebar.`,
    "Land on the infrastructure diagrams workbench shell.",
  ],
  "sidebar-environment-resources": [
    "Expand the Environment sidebar group if collapsed.",
    `Choose ${SECURENOW_NAV_LABELS[SECURENOW_INFRASTRUCTURE_RESOURCES_PATH]} in the sidebar.`,
    "Land on the infrastructure resource explorer workbench.",
  ],
  "sidebar-compliance-audit": [
    "Expand the Compliance sidebar group if collapsed.",
    `Choose ${SECURENOW_NAV_LABELS[SECURENOW_AUDIT_EVIDENCE_PATH]} in the sidebar.`,
    "Land on audit evidence primary content.",
  ],
  "sidebar-compliance-policy": [
    "Expand the Compliance sidebar group if collapsed.",
    `Choose ${SECURENOW_NAV_LABELS[SECURENOW_POLICY_PACKS_PATH]} in the sidebar.`,
    "Land on policy packs surface tabs.",
  ],
  "sidebar-compliance-standards": [
    "Expand the Compliance sidebar group if collapsed.",
    `Choose ${SECURENOW_NAV_LABELS[SECURENOW_STANDARDS_AND_RULES_PATH]} in the sidebar.`,
    "Land on governance standards and rules primary content.",
  ],
  "sidebar-remediation-factory": [
    "Expand the Remediation sidebar group if collapsed.",
    `Choose ${SECURENOW_NAV_LABELS[SECURENOW_REMEDIATION_FACTORY_PATH]} in the sidebar.`,
    "Land on remediation factory page shell.",
  ],
  "sidebar-remediation-instances": [
    "Expand the Remediation sidebar group if collapsed.",
    `Choose ${SECURENOW_NAV_LABELS[SECURENOW_REMEDIATION_INSTANCES_PATH]} in the sidebar.`,
    "Land on infrastructure remediation board.",
  ],
  "sidebar-remediation-patterns": [
    "Expand the Remediation sidebar group if collapsed.",
    `Choose ${SECURENOW_NAV_LABELS[SECURENOW_REMEDIATION_PATTERNS_PATH]} in the sidebar.`,
    "Land on remediation patterns page shell.",
  ],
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
  "sidebar-cloud-connections": "SecureNow operator shell — primary sidebar Data sources group.",
  "sidebar-compliance-audit": "SecureNow operator shell — primary sidebar Compliance group.",
  "sidebar-compliance-policy": "SecureNow operator shell — primary sidebar Compliance group.",
  "sidebar-compliance-standards": "SecureNow operator shell — primary sidebar Compliance group.",
  "sidebar-environment-diagrams": "SecureNow operator shell — primary sidebar Environment group.",
  "sidebar-environment-resources": "SecureNow operator shell — primary sidebar Environment group.",
  "sidebar-remediation-factory": "SecureNow operator shell — primary sidebar Remediation group.",
  "sidebar-remediation-instances": "SecureNow operator shell — primary sidebar Remediation group.",
  "sidebar-remediation-patterns": "SecureNow operator shell — primary sidebar Remediation group.",
  "sidebar-jira": "SecureNow operator shell — primary sidebar Integrations group.",
  "sidebar-servicenow": "SecureNow operator shell — primary sidebar Integrations group.",
  "sidebar-teams": "SecureNow operator shell — primary sidebar Integrations group.",
};

export const SECURENOW_SIDEBAR_NAV_GROUP_BY_SCENARIO: Record<
  SecureNowSidebarJourneyWalkthroughScenario,
  typeof SECURENOW_ENVIRONMENT_NAV_GROUP_ID
> = {
  "sidebar-cloud-connections": SECURENOW_DATA_SOURCES_NAV_GROUP_ID,
  "sidebar-environment-diagrams": SECURENOW_ENVIRONMENT_NAV_GROUP_ID,
  "sidebar-environment-resources": SECURENOW_ENVIRONMENT_NAV_GROUP_ID,
  "sidebar-compliance-audit": SECURENOW_COMPLIANCE_NAV_GROUP_ID,
  "sidebar-compliance-policy": SECURENOW_COMPLIANCE_NAV_GROUP_ID,
  "sidebar-compliance-standards": SECURENOW_COMPLIANCE_NAV_GROUP_ID,
  "sidebar-remediation-factory": SECURENOW_REMEDIATION_NAV_GROUP_ID,
  "sidebar-remediation-instances": SECURENOW_REMEDIATION_NAV_GROUP_ID,
  "sidebar-remediation-patterns": SECURENOW_REMEDIATION_NAV_GROUP_ID,
  "sidebar-jira": SECURENOW_INTEGRATION_NAV_GROUP_ID,
  "sidebar-servicenow": SECURENOW_INTEGRATION_NAV_GROUP_ID,
  "sidebar-teams": SECURENOW_INTEGRATION_NAV_GROUP_ID,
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

export { expandSecureNowSidebarGroup } from "./securenow-sidebar-nav";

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