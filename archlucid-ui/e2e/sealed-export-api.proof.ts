import { expect, test, type APIResponse } from "@playwright/test";

import { normalizeApprovalAuditRunId } from "./helpers/approval-audit-receipt";
import { prepareEvidenceBackedSealedReview } from "./helpers/sealed-export-live-fixture";
import { assertSealedExportIdentity, type SealedExportIdentity } from "./helpers/sealed-export-receipt";

const guid = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/;
const conflictCodes = new Set([
  "asserted_trail_empty", "measurement_floor_incomplete", "simulator_rehearsal",
  "pre_commit_gate_disabled", "quality_gate_incomplete", "transparency_trail_incomplete",
  "degraded_finding_coverage", "decision_grade_provenance",
]);

function requiredId(value: string | undefined, label: string): string {
  const id = normalizeApprovalAuditRunId(value);
  if (!guid.test(id) || id === "00000000-0000-0000-0000-000000000000") {
    throw new Error(`Missing or invalid ${label} in the disposable Career ZIP proof.`);
  }
  return id;
}

async function safeRead<T>(label: string, read: () => Promise<T>): Promise<T> {
  try {
    return await read();
  } catch {
    throw new Error(`Career ZIP API proof ${label}: transport or unreadable response.`);
  }
}

test("Career ZIP API returns the exact seal and one audit receipt", { tag: "@sealed-export-api" }, async ({ request }) => {
  const token = process.env.LIVE_JWT_TOKEN?.trim();
  const origin = process.env.LIVE_API_URL?.trim();
  if (process.env.LIVE_E2E_SEALED_EXPORT_API_ONLY !== "1" || !token || !origin) {
    throw new Error("Use the owned sealed-export-api runner with its scoped JWT.");
  }
  // The shared fixture checks the loopback origin before making any request.
  // It submits real asserted intake and does not write findings or modify the gate.
  const runId = requiredId(await prepareEvidenceBackedSealedReview(request, origin, token), "review ID");
  const read = (path: string, label: string, params?: Record<string, string>): Promise<APIResponse> =>
    safeRead(label, () => request.get(origin + path, {
      headers: { Authorization: `Bearer ${token}` }, maxRedirects: 0, timeout: 20_000, params,
    }));
  async function json<T>(path: string, label: string, params?: Record<string, string>): Promise<T> {
    const response = await read(path, label, params);
    expect(response.status(), `${label} response`).toBe(200);
    return safeRead(label, () => response.json() as Promise<T>);
  }

  const summary = await json<{ run?: { goldenManifestId?: string } }>(
    `/v1/authority/reviews/${runId}/buyer-summary`, "review summary",
  );
  const manifestId = requiredId(summary.run?.goldenManifestId, "published manifest ID");
  const seal = await json<SealedExportIdentity>(`/v1/authority/signed-review-records/${manifestId}/summary`, "signed seal");
  expect(requiredId(seal.runId, "sealed review ID")).toBe(runId);
  expect(requiredId(seal.manifestId, "sealed manifest ID")).toBe(manifestId);
  expect(seal.manifestHash).toMatch(/^[a-f0-9]{64}$/i);
  console.info("sealed-export-api: evidence-backed-fixture=passed");

  const exportAudit = () => json<{ items: { runId?: string; manifestId?: string }[]; hasMore?: boolean }>(
    "/v1/audit/search", "export audit", { runId, eventType: "RunExported", take: "100" },
  );
  const before = await exportAudit();
  expect(before.hasMore ?? false).toBe(false);
  expect(before.items, "fresh review must not have a prior ZIP export").toEqual([]);
  const exported = await read(`/v1/artifacts/runs/${runId}/export`, "ZIP export");
  if (exported.status() === 409) {
    const problem = await safeRead("sealed export conflict", () => exported.json()) as { blockReasonCode?: unknown };
    const code = typeof problem.blockReasonCode === "string" && conflictCodes.has(problem.blockReasonCode)
      ? problem.blockReasonCode : "other-conflict";
    throw new Error(`The Career ZIP API declined the synthetic review with HTTP 409 (${code}).`);
  }
  expect(exported.status(), "scoped ZIP download response").toBe(200);
  assertSealedExportIdentity(await safeRead("ZIP bytes", () => exported.body()), { ...seal, runId, manifestId });
  console.info("sealed-export-api: zip-matches-seal=passed");

  await expect.poll(async () => {
    const audit = await exportAudit();
    expect(audit.hasMore ?? false, "fresh export audit history must be complete").toBe(false);
    return audit.items.map((row) => [row.runId?.toLowerCase(), row.manifestId?.toLowerCase()]);
  }, { timeout: 30_000 }).toEqual([[runId, manifestId]]);
  console.info("sealed-export-api: durable-export-audit=passed");
});
