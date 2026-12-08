/**
 * Requires a running ArchLucid.Api (Sql + DevelopmentBypass by default in CI).
 * Run: npx playwright test
 */
import { expect, test } from "@playwright/test";

import {
  commitRun,
  createApprovalRequest,
  createRun,
  executeRun,
  freshIsolatedTenantScope,
  liveApiBase,
  liveE2eArchitectureDescription,
  liveE2eArchitectureRunCyclePlaywrightTimeoutMs,
  liveE2eRejectorActorName,
  resolveLiveRejectorGovernanceOptions,
  postGovernanceApproveRaw,
  postGovernanceRejectRaw,
  rejectGovernanceRequest,
  resolveLiveAuthMode,
  searchAudit,
  waitForAuthorityRunSummaryReady,
  waitForReadyForCommit,
  waitForRunDetailCommitted,
} from "./helpers/live-api-client";
import { injectDemoWorkspaceOperatorScope } from "./helpers/demo-workspace-live-scope";
import {
  REJECTION_AUDIT_EVENT,
  rejectionAuditReceipts,
} from "./helpers/approval-audit-receipt";
import { expectGovernanceRunWorkflowVisible, governancePageMainHeading } from "./helpers/operator-journey";

const liveRejectionForensics: { runId?: string; approvalRequestId?: string } = {};

test.describe("live-api-governance-rejection", () => {
  test.afterAll(() => {
    if (liveRejectionForensics.runId) {
      console.log(
        `[live-api-governance-rejection] runId=${liveRejectionForensics.runId} approvalRequestId=${liveRejectionForensics.approvalRequestId ?? ""}`,
      );
    }
  });

  test.beforeAll(async ({ request }) => {
    const health = await request.get(`${liveApiBase}/health/ready`, { timeout: 60_000 });

    if (!health.ok()) {
      throw new Error(
        `Live API not ready at ${liveApiBase}/health/ready (status ${health.status()}). Start ArchLucid.Api with Sql + DevelopmentBypass.`,
      );
    }
  });

  test("governance rejection: submit → reject → audit → UI; invalid transitions return 409 conflict", async ({
    page,
    request,
  }) => {
    test.setTimeout(liveE2eArchitectureRunCyclePlaywrightTimeoutMs());

    const createBody = {
      requestId: `E2E-LIVE-REJECT-${Date.now()}`,
      description: liveE2eArchitectureDescription(
        "Live E2E governance rejection path: committed run with approval request rejected by a different actor.",
      ),
      systemName: "RejectTest",
      environment: "prod",
      cloudProvider: 1,
      constraints: [] as string[],
      requiredCapabilities: ["SQL"],
      assumptions: [] as string[],
      priorManifestVersion: null as string | null,
    };

    const tenantScope = freshIsolatedTenantScope();

    const { runId } = await createRun(request, createBody, tenantScope);

    liveRejectionForensics.runId = runId;
    test.info().annotations.push({ type: "e2e-run-id", description: runId });

    await executeRun(request, runId, tenantScope);
    await waitForReadyForCommit(request, runId, 90_000, tenantScope);

    const commitJson = await commitRun(request, runId, tenantScope);
    const manifestVersion = commitJson.manifest?.metadata?.manifestVersion;

    if (!manifestVersion) {
      throw new Error("Commit response missing manifest.metadata.manifestVersion");
    }

    await waitForRunDetailCommitted(request, runId, 60_000, tenantScope);
    await waitForAuthorityRunSummaryReady(request, runId, 60_000, tenantScope);

    const submitted = await createApprovalRequest(
      request,
      {
        runId,
        manifestVersion,
        sourceEnvironment: "dev",
        targetEnvironment: "test",
        requestComment: "E2E live rejection path",
      },
      tenantScope,
    );

    const approvalRequestId = submitted.approvalRequestId;

    if (!approvalRequestId) {
      throw new Error("Governance submit response missing approvalRequestId");
    }

    liveRejectionForensics.approvalRequestId = approvalRequestId;
    test.info().annotations.push({ type: "e2e-approval-request-id", description: approvalRequestId });

    const rejected = await rejectGovernanceRequest(
      request,
      approvalRequestId,
      {
        reviewedBy: liveE2eRejectorActorName,
        reviewComment: "E2E rejection test",
      },
      resolveLiveRejectorGovernanceOptions(),
      tenantScope,
    );

    expect(rejected.status).toBe("Rejected");

    const approveAfterReject = await postGovernanceApproveRaw(
      request,
      approvalRequestId,
      {
        reviewedBy: liveE2eRejectorActorName,
        reviewComment: "should fail — already rejected",
      },
      resolveLiveRejectorGovernanceOptions(),
      tenantScope,
    );

    expect.soft(approveAfterReject.ok(), `approve after reject should fail, got ${approveAfterReject.status()}`).toBe(
      false,
    );
    expect.soft(approveAfterReject.status()).toBe(409);

    const duplicateReject = await postGovernanceRejectRaw(
      request,
      approvalRequestId,
      {
        reviewedBy: liveE2eRejectorActorName,
        reviewComment: "second reject should fail",
      },
      resolveLiveRejectorGovernanceOptions(),
      tenantScope,
    );

    expect.soft(duplicateReject.ok(), `duplicate reject should fail, got ${duplicateReject.status()}`).toBe(false);
    expect.soft(duplicateReject.status()).toBe(409);

    const auditEvents = await searchAudit(request, {
      runId,
      take: "200",
      includeDataJson: true,
      tenantId: tenantScope.tenantId,
      workspaceId: tenantScope.workspaceId,
      projectId: tenantScope.projectId,
    });

    const types = new Set(auditEvents.map((e) => e.eventType).filter(Boolean) as string[]);

    expect(types.has("GovernanceApprovalSubmitted"), "audit should include GovernanceApprovalSubmitted").toBe(true);
    expect(types.has(REJECTION_AUDIT_EVENT), "audit should include GovernanceApprovalRejected").toBe(true);

    const rejectedReceipts = rejectionAuditReceipts(
      auditEvents.filter((event) => event.eventType === REJECTION_AUDIT_EVENT),
      approvalRequestId,
    );

    expect(rejectedReceipts).toHaveLength(1);
    expect(rejectedReceipts[0]).toMatchObject({
      payloadRunId: runId,
      manifestVersion,
      actorName: liveE2eRejectorActorName,
      payloadActorId: rejected.reviewedByActorKey,
      reviewComment: "E2E rejection test",
      hasCorrelation: true,
    });
    expect(rejectedReceipts[0]?.actorId).toBe(rejected.reviewedByActorKey);

    if (resolveLiveAuthMode() === "bypass") {
      await injectDemoWorkspaceOperatorScope(page, tenantScope);
    }

    await page.goto(`/governance/approval-queue?runId=${encodeURIComponent(runId)}`);

    await expect(governancePageMainHeading(page)).toBeVisible({
      timeout: 60_000,
    });

    await expectGovernanceRunWorkflowVisible(page, approvalRequestId, "Rejected");
  });
});
