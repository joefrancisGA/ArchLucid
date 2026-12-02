import { expect, test } from "@playwright/test";

import {
  commitRun,
  executeRun,
  getAuthorityBuyerSummaryRaw,
  getRunExportZip,
  toRunGuidPathSegment,
  waitForArchitectureRunListIncludesRun,
  waitForAuthorityBuyerSummaryGoldenManifest,
  waitForReadyForCommit,
} from "../helpers/live-api-client";
import {
  fetchAuthMeViaProxy,
  fetchAuthMeWithBearer,
  primePrivateBetaBrowserPage,
  readClaimValue,
  readRoleClaims,
  type LiveAuthMeProxyBody,
} from "../helpers/live-private-beta-access";
import { expectLiveRunDetailPageReady } from "../helpers/operator-journey";
import { submitPrivateBetaSimplifiedPilotWizard } from "../helpers/private-beta-simplified-pilot-wizard";
import { checkBuyerEvidence, explicitStagingOrigin } from "./buyer-evidence";

test("staging buyer creates the edited review and downloads evidence for the same sealed run", async ({ page, request }) => {
  const ui = explicitStagingOrigin(process.env.PLAYWRIGHT_BASE_URL);
  const liveApiOrigin = explicitStagingOrigin(process.env.LIVE_API_URL);
  const token = process.env.LIVE_JWT_TOKEN?.trim();
  if (!token) throw new Error("A scoped staging Operator JwtBearer session is required.");

  const scope = {
    tenantId: process.env.ARCHLUCID_STAGING_SMOKE_TENANT_ID?.trim().toLowerCase() ?? "",
    workspaceId: process.env.ARCHLUCID_STAGING_SMOKE_WORKSPACE_ID?.trim().toLowerCase() ?? "",
    projectId: process.env.ARCHLUCID_STAGING_SMOKE_PROJECT_ID?.trim().toLowerCase() ?? "",
  };
  const claims = [
    ["tenant_id", scope.tenantId],
    ["workspace_id", scope.workspaceId],
    ["project_id", scope.projectId],
  ] as const;
  const guid = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/;
  if (!claims.every(([, value]) => guid.test(value))) throw new Error("Pin the dedicated synthetic tenant, workspace and project.");

  function assertSyntheticOperator(me: LiveAuthMeProxyBody): void {
    const inScope = claims.every(([key, value]) => readClaimValue(me.claims, key)?.toLowerCase() === value);
    expect(inScope, "JwtBearer session is bound to the pinned synthetic scope").toBe(true);
    expect(readRoleClaims(me.claims).some((role) => role.toLowerCase() === "operator"),
      "the staged session carries Operator authorization").toBe(true);
  }

  assertSyntheticOperator(await fetchAuthMeWithBearer(request, token));
  // No test-only invitation provisioning or draft stubs on a deployed host.
  await primePrivateBetaBrowserPage(page, token, { stubDraftList: false });
  expect(new URL(page.url()).origin === ui, "the browser stayed on the pinned UI origin").toBe(true);
  assertSyntheticOperator(await fetchAuthMeViaProxy(page, token));

  // The shared wizard helper verifies the actual posted systemName, not just the textbox.
  const runId = toRunGuidPathSegment(await submitPrivateBetaSimplifiedPilotWizard(page));
  await waitForArchitectureRunListIncludesRun(request, runId, 90_000, scope, token);
  await executeRun(request, runId, scope);
  await waitForReadyForCommit(request, runId, 90_000, scope);
  await commitRun(request, runId, scope);
  await waitForAuthorityBuyerSummaryGoldenManifest(request, runId, 60_000, scope);
  await page.goto(`${ui}/architecture/reviews/${encodeURIComponent(runId)}`, { waitUntil: "domcontentloaded" });
  await expectLiveRunDetailPageReady(page, 90_000);

  const summary = await getAuthorityBuyerSummaryRaw(request, runId, scope);
  expect(summary.ok(), "the same Operator can open the buyer summary").toBe(true);
  const archive = await getRunExportZip(request, runId, scope);
  expect(archive.ok(), "the same Operator can download sealed evidence").toBe(true);
  checkBuyerEvidence(runId, await summary.json(), await archive.body());
});
