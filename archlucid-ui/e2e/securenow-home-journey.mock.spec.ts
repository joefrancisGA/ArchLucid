import { expect, type Page, test } from "@playwright/test";

import { CLOUD_CONNECTIONS_PAGE_TITLE } from "@/lib/cloud-connections-copy";
import { CLOUD_CONNECTIONS_PATH } from "@/lib/integrations-nav-paths";
import { SECURENOW_AUDIT_EVIDENCE_PATH } from "@/lib/audit-evidence-lineage-route";
import {
  SECURENOW_ASSIGNED_TO_ME_FINDINGS_PATH,
  SECURENOW_FINDINGS_PATH,
  SECURENOW_POLICY_PACKS_PATH,
  SECURENOW_REMEDIATION_FACTORY_PATH,
  SECURENOW_REMEDIATION_PATTERNS_PATH,
  SECURENOW_STANDARDS_AND_RULES_PATH,
} from "@/lib/governance/governance-route-paths";
import {
  SECURENOW_INFRASTRUCTURE_ASK_PATH,
  SECURENOW_INFRASTRUCTURE_DECLARED_CONNECTIONS_PATH,
  SECURENOW_INFRASTRUCTURE_DIAGRAM_RECONCILE_PATH,
  SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH,
  SECURENOW_INFRASTRUCTURE_DRIFT_PATH,
  SECURENOW_INFRASTRUCTURE_EXTRACT_UPLOAD_PATH,
  SECURENOW_INFRASTRUCTURE_RESOURCES_PATH,
  SECURENOW_INFRASTRUCTURE_TERRAFORM_PATH,
  SECURENOW_REMEDIATION_INSTANCES_PATH,
} from "@/lib/governance/governance-infrastructure-route-paths";
import { ADMINISTRATION_CONNECTION_STATUS_PATH } from "@/lib/integrations-nav-paths";
import { SECURENOW_COLLECTION_AGENT_PATH } from "@/lib/product-line/securenow-collection-agent-route";

import {
  prepareSecureNowMockOperatorPage,
  prepareSecureNowMockOperatorShellForNavigation,
  waitForSecureNowMockOperatorShellReady,
} from "./helpers/securenow-mock-e2e-harness";
import { createSecureNowHomeJourneyWalkthrough } from "./helpers/securenow-home-journey-walkthrough";

/**
 * Ordering: connection status first; Your work hops before cloud-connections visits; `@cw-collect*` / `@cw-compliance*`
 * before `@cw-remediate*` (single mock API worker).
 */

async function openSecureNowGroupedHome(page: Page, baseURL: string): Promise<void> {
  await prepareSecureNowMockOperatorPage(page, baseURL);
  await prepareSecureNowMockOperatorShellForNavigation(page);
  await page.goto("/", { waitUntil: "domcontentloaded" });
  await waitForSecureNowMockOperatorShellReady(page);
  await expect(page.getByTestId("securenow-grouped-home-sections")).toBeVisible({ timeout: 90_000 });
}

test("Home data sources row reaches Connection status @cw-collect-connection-status", async ({
  page,
  baseURL,
}, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-connection-status");

  await openSecureNowGroupedHome(page, baseURL!);

  const dataSourcesSection = page.getByTestId("securenow-data-sources-home-section");
  await dataSourcesSection.scrollIntoViewIfNeeded();
  await expect(dataSourcesSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const statusLink = page.getByTestId(
    `securenow-data-sources-home-link-${ADMINISTRATION_CONNECTION_STATUS_PATH}`,
  );
  await expect(statusLink).toBeVisible();
  await statusLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${ADMINISTRATION_CONNECTION_STATUS_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("connection-status-primary-content")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home Your work row reaches Assigned to me @cw-remediate-assigned", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "remediate-assigned");

  await openSecureNowGroupedHome(page, baseURL!);

  const workSummary = page.getByTestId("securenow-home-work-summary");
  await expect(workSummary).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("work-summary");

  const assignedLink = workSummary.getByRole("link", { name: "My Findings", exact: true });
  await expect(assignedLink).toBeVisible();
  await assignedLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${SECURENOW_ASSIGNED_TO_ME_FINDINGS_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("governance-findings-queue-body")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home Your work row reaches Snapshots & drift @cw-collect-drift", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-snapshots-drift");

  await openSecureNowGroupedHome(page, baseURL!);

  const workSummary = page.getByTestId("securenow-home-work-summary");
  await expect(workSummary).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("work-summary");

  const changesLink = workSummary.getByRole("link", { name: "Recent changes", exact: true });
  await expect(changesLink).toBeVisible();
  await changesLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${SECURENOW_INFRASTRUCTURE_DRIFT_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("infra-drift-workbench")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home data sources row reaches Azure connections @cw-collect", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-azure");

  await openSecureNowGroupedHome(page, baseURL!);

  const dataSourcesSection = page.getByTestId("securenow-data-sources-home-section");
  await dataSourcesSection.scrollIntoViewIfNeeded();
  await expect(dataSourcesSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const cloudConnectionsLink = page.getByTestId(
    `securenow-data-sources-home-link-${CLOUD_CONNECTIONS_PATH}`,
  );
  await expect(cloudConnectionsLink).toBeVisible();
  await cloudConnectionsLink.click();

  await expect(page).toHaveURL(new RegExp(`${CLOUD_CONNECTIONS_PATH.replaceAll("/", "\\/")}(?:\\?|$)`));
  await expect(page.getByRole("heading", { name: CLOUD_CONNECTIONS_PAGE_TITLE, level: 1 })).toBeVisible({
    timeout: 90_000,
  });
  await expect(page.getByRole("heading", { name: "Connection options", level: 2 })).toBeVisible({
    timeout: 90_000,
  });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home workspace status primary CTA reaches collection setup @cw-collect-workspace", async ({
  page,
  baseURL,
}, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-workspace-cta");

  await openSecureNowGroupedHome(page, baseURL!);

  const workspaceStatus = page.getByTestId("securenow-home-workspace-status");
  await workspaceStatus.scrollIntoViewIfNeeded();
  await expect(workspaceStatus).toBeVisible({ timeout: 90_000 });

  const primaryCta = page.getByTestId("securenow-home-workspace-status-primary");
  await expect(primaryCta).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("workspace-status");

  await primaryCta.click();
  await expect(page).toHaveURL(new RegExp(`${CLOUD_CONNECTIONS_PATH.replaceAll("/", "\\/")}(?:[?#]|$)`));
  await expect(page.getByRole("heading", { name: CLOUD_CONNECTIONS_PAGE_TITLE, level: 1 })).toBeVisible({
    timeout: 90_000,
  });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home Environment row reaches Resources explorer @cw-collect-resources", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-resources");

  await openSecureNowGroupedHome(page, baseURL!);

  const environmentSection = page.getByTestId("securenow-infrastructure-home-section");
  await environmentSection.scrollIntoViewIfNeeded();
  await expect(environmentSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const resourcesLink = page.getByTestId(
    `securenow-infrastructure-home-link-${SECURENOW_INFRASTRUCTURE_RESOURCES_PATH}`,
  );
  await expect(resourcesLink).toBeVisible();
  await resourcesLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${SECURENOW_INFRASTRUCTURE_RESOURCES_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("infra-resource-explorer-workbench")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home Environment row reaches Diagrams workbench @cw-collect-diagrams", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-diagrams");

  await openSecureNowGroupedHome(page, baseURL!);

  const environmentSection = page.getByTestId("securenow-infrastructure-home-section");
  await environmentSection.scrollIntoViewIfNeeded();
  await expect(environmentSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const diagramsLink = page.getByTestId(
    `securenow-infrastructure-home-link-${SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH}`,
  );
  await expect(diagramsLink).toBeVisible();
  await diagramsLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("infra-diagrams-workbench")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home Environment row reaches Diagram reconciliation @cw-collect-reconcile", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-diagram-reconcile");

  await openSecureNowGroupedHome(page, baseURL!);

  const environmentSection = page.getByTestId("securenow-infrastructure-home-section");
  await environmentSection.scrollIntoViewIfNeeded();
  await expect(environmentSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const reconcileLink = page.getByTestId(
    `securenow-infrastructure-home-link-${SECURENOW_INFRASTRUCTURE_DIAGRAM_RECONCILE_PATH}`,
  );
  await expect(reconcileLink).toBeVisible();
  await reconcileLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${SECURENOW_INFRASTRUCTURE_DIAGRAM_RECONCILE_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("infra-diagram-reconcile-primary-content")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home Environment row reaches Ask about environment @cw-collect-ask", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-ask");

  await openSecureNowGroupedHome(page, baseURL!);

  const environmentSection = page.getByTestId("securenow-infrastructure-home-section");
  await environmentSection.scrollIntoViewIfNeeded();
  await expect(environmentSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const askLink = page.getByTestId(`securenow-infrastructure-home-link-${SECURENOW_INFRASTRUCTURE_ASK_PATH}`);
  await expect(askLink).toBeVisible();
  await askLink.click();

  await expect(page).toHaveURL(new RegExp(`${SECURENOW_INFRASTRUCTURE_ASK_PATH.replaceAll("/", "\\/")}(?:\\?|$)`));
  await expect(page.getByTestId("infra-ask-claim-discipline")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home Environment row reaches Terraform mapping @cw-collect-terraform", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-terraform");

  await openSecureNowGroupedHome(page, baseURL!);

  const environmentSection = page.getByTestId("securenow-infrastructure-home-section");
  await environmentSection.scrollIntoViewIfNeeded();
  await expect(environmentSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const terraformLink = page.getByTestId(
    `securenow-infrastructure-home-link-${SECURENOW_INFRASTRUCTURE_TERRAFORM_PATH}`,
  );
  await expect(terraformLink).toBeVisible();
  await terraformLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${SECURENOW_INFRASTRUCTURE_TERRAFORM_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("infra-terraform-workbench")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home data sources row reaches Declared connections @cw-collect-declared", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-declared-connections");

  await openSecureNowGroupedHome(page, baseURL!);

  const dataSourcesSection = page.getByTestId("securenow-data-sources-home-section");
  await dataSourcesSection.scrollIntoViewIfNeeded();
  await expect(dataSourcesSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const declaredLink = page.getByTestId(
    `securenow-data-sources-home-link-${SECURENOW_INFRASTRUCTURE_DECLARED_CONNECTIONS_PATH}`,
  );
  await expect(declaredLink).toBeVisible();
  await declaredLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${SECURENOW_INFRASTRUCTURE_DECLARED_CONNECTIONS_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("infra-declared-connections-primary-content")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home data sources row reaches Manual upload @cw-collect-manual-upload", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-manual-upload");

  await openSecureNowGroupedHome(page, baseURL!);

  const dataSourcesSection = page.getByTestId("securenow-data-sources-home-section");
  await dataSourcesSection.scrollIntoViewIfNeeded();
  await expect(dataSourcesSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const uploadLink = page.getByTestId(
    `securenow-data-sources-home-link-${SECURENOW_INFRASTRUCTURE_EXTRACT_UPLOAD_PATH}`,
  );
  await expect(uploadLink).toBeVisible();
  await uploadLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${SECURENOW_INFRASTRUCTURE_EXTRACT_UPLOAD_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("extract-upload-settings-primary-content")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home data sources row reaches Collection agent @cw-collect-agent", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-collection-agent");

  await openSecureNowGroupedHome(page, baseURL!);

  const dataSourcesSection = page.getByTestId("securenow-data-sources-home-section");
  await dataSourcesSection.scrollIntoViewIfNeeded();
  await expect(dataSourcesSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const agentLink = page.getByTestId(`securenow-data-sources-home-link-${SECURENOW_COLLECTION_AGENT_PATH}`);
  await expect(agentLink).toBeVisible();
  await agentLink.click();

  await expect(page).toHaveURL(new RegExp(`${SECURENOW_COLLECTION_AGENT_PATH.replaceAll("/", "\\/")}(?:\\?|$)`));
  await expect(page.getByTestId("collection-agent-claim-discipline")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home Compliance row reaches Policy packs @cw-compliance-policy", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "compliance-policy-packs");

  await openSecureNowGroupedHome(page, baseURL!);

  const complianceSection = page.getByTestId("securenow-compliance-home-section");
  await complianceSection.scrollIntoViewIfNeeded();
  await expect(complianceSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const policyLink = page.getByTestId(`securenow-compliance-home-link-${SECURENOW_POLICY_PACKS_PATH}`);
  await expect(policyLink).toBeVisible();
  await policyLink.click();

  await expect(page).toHaveURL(new RegExp(`${SECURENOW_POLICY_PACKS_PATH.replaceAll("/", "\\/")}(?:\\?|$)`));
  await expect(page.getByTestId("policy-packs-surface-tabs")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home Compliance row reaches Standards and rules @cw-compliance-standards", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "compliance-standards");

  await openSecureNowGroupedHome(page, baseURL!);

  const complianceSection = page.getByTestId("securenow-compliance-home-section");
  await complianceSection.scrollIntoViewIfNeeded();
  await expect(complianceSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const standardsLink = page.getByTestId(`securenow-compliance-home-link-${SECURENOW_STANDARDS_AND_RULES_PATH}`);
  await expect(standardsLink).toBeVisible();
  await standardsLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${SECURENOW_STANDARDS_AND_RULES_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("governance-standards-rules-primary-content")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home Compliance row reaches Audit evidence @cw-compliance-audit", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "compliance-audit-evidence");

  await openSecureNowGroupedHome(page, baseURL!);

  const complianceSection = page.getByTestId("securenow-compliance-home-section");
  await complianceSection.scrollIntoViewIfNeeded();
  await expect(complianceSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const auditLink = page.getByTestId(`securenow-compliance-home-link-${SECURENOW_AUDIT_EVIDENCE_PATH}`);
  await expect(auditLink).toBeVisible();
  await auditLink.click();

  await expect(page).toHaveURL(new RegExp(`${SECURENOW_AUDIT_EVIDENCE_PATH.replaceAll("/", "\\/")}(?:\\?|$)`));
  await expect(page.getByTestId("audit-evidence-primary-content")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

// J-remediate hops run after J-collect hops (shared mock API worker; remediation factory poisons Connection status).
test("Home remediation row reaches Priorities & waves @cw-remediate-home", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "remediate-factory");

  await openSecureNowGroupedHome(page, baseURL!);

  const remediationSection = page.getByTestId("securenow-remediation-home-section");
  await remediationSection.scrollIntoViewIfNeeded();
  await expect(remediationSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const factoryLink = page.getByTestId(
    `securenow-remediation-home-link-${SECURENOW_REMEDIATION_FACTORY_PATH}`,
  );
  await expect(factoryLink).toBeVisible();
  await factoryLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${SECURENOW_REMEDIATION_FACTORY_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("remediation-factory-page")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home remediation row reaches Remediation tracker @cw-remediate-instances", async ({
  page,
  baseURL,
}, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "remediate-instances");

  await openSecureNowGroupedHome(page, baseURL!);

  const remediationSection = page.getByTestId("securenow-remediation-home-section");
  await remediationSection.scrollIntoViewIfNeeded();
  await expect(remediationSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const instancesLink = page.getByTestId(
    `securenow-remediation-home-link-${SECURENOW_REMEDIATION_INSTANCES_PATH}`,
  );
  await expect(instancesLink).toBeVisible();
  await instancesLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${SECURENOW_REMEDIATION_INSTANCES_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("infra-remediation-board")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home remediation row reaches Remediation patterns @cw-remediate-patterns", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "remediate-patterns");

  await openSecureNowGroupedHome(page, baseURL!);

  const remediationSection = page.getByTestId("securenow-remediation-home-section");
  await remediationSection.scrollIntoViewIfNeeded();
  await expect(remediationSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const patternsLink = page.getByTestId(`securenow-remediation-home-link-${SECURENOW_REMEDIATION_PATTERNS_PATH}`);
  await expect(patternsLink).toBeVisible();
  await patternsLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${SECURENOW_REMEDIATION_PATTERNS_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("remediation-patterns-page")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home Findings row reaches All findings queue @cw-remediate-findings", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "remediate-findings");

  await openSecureNowGroupedHome(page, baseURL!);

  const findingsSection = page.getByTestId("securenow-findings-home-section");
  await findingsSection.scrollIntoViewIfNeeded();
  await expect(findingsSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const findingsLink = page.getByTestId(`securenow-findings-home-link-${SECURENOW_FINDINGS_PATH}`);
  await expect(findingsLink).toBeVisible();
  await findingsLink.click();

  await expect(page).toHaveURL(new RegExp(`${SECURENOW_FINDINGS_PATH.replaceAll("/", "\\/")}(?:\\?|$)`));
  await expect(page.getByTestId("governance-findings-queue-body")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});