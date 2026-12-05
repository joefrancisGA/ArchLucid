import { randomUUID } from "node:crypto";
import { expect, type APIRequestContext, type APIResponse } from "@playwright/test";

import {
  isArchitectureRunStatusCommitted,
  type RunDetailsJson,
} from "./live-api-client";

const requiredAnswers: Readonly<Record<string, string>> = {
  "l0.pillar.cloud-target": "Azure",
  "l0.actor.additional-kinds": "No additional actor kinds.",
  "l0.pillar.reliability": "Restore within one business day, with daily backups.",
  "l0.pillar.security": "Internal documents are restricted to authenticated employees.",
  "l0.pillar.cost": "Use consumption pricing and monitor monthly costs.",
  "l0.pillar.operations": "Monitor application errors and access audit events.",
  "l0.pillar.performance": "Serve 100 concurrent readers within two seconds.",
  "l0.pillar.sustainability": "Scale down when idle and keep audit events for 90 days.",
};

/** Creates a real Working review through the admitted draft workflow, with no fixture writes to SQL. */
export async function prepareEvidenceBackedSealedReview(
  request: APIRequestContext, origin: string, submitterToken: string,
): Promise<string> {
  const url = new URL(origin);
  if (!["127.0.0.1", "localhost", "[::1]"].includes(url.hostname) || url.origin !== origin || url.username || url.password || !["http:", "https:"].includes(url.protocol)) {
    throw new Error("Sealed ZIP setup requires the owned loopback API.");
  }

  async function send(stage: string, path: string, method: "GET" | "POST" | "PATCH" | "PUT", data?: object) {
    let response: APIResponse;
    try {
      response = await request.fetch(origin + path, {
        method, data, maxRedirects: 0, timeout: 60_000,
        headers: {
          Authorization: `Bearer ${submitterToken}`, Accept: "application/json",
          ...(method === "GET" ? {} : { "Idempotency-Key": randomUUID() }),
        },
      });
    } catch {
      throw new Error(`Sealed ZIP fixture ${stage}: request failed.`);
    }
    expect(response.ok(), `Sealed ZIP fixture ${stage}: HTTP ${response.status()}`).toBe(true);
    return response;
  }

  // This harness intentionally runs Simulator. Record its honest rehearsal posture through
  // the normal preference API before execution, without changing the measurement floor.
  const posture = await send("label simulator rehearsal", "/v1/user/preferences/working-career-rehearsal-door",
    "PUT", { door: "rehearsal" });
  expect(posture.status()).toBe(204);
  const draftRoot = "/v1/architecture/draft";
  const draft = await (await send("create draft", draftRoot, "POST", {
    freeTextIntent: "Design an internal Azure document search application with private SQL, managed identity, and Microsoft Entra authentication.",
    systemName: "Sealed ZIP asserted-evidence rehearsal",
  })).json() as { draftId?: string; updatedUtc?: string };
  expect(draft.draftId).toMatch(/^[0-9a-f-]{36}$/i);
  expect(draft.updatedUtc).toBeTruthy();
  const draftPath = `${draftRoot}/${draft.draftId}`;
  await send("assert business outcome and actor", draftPath, "PATCH", {
    expectedUpdatedUtc: draft.updatedUtc,
    businessOutcome: "Let authorized employees find internal documents without broadening access.",
    actorSet: { actors: [
      { label: "Document reader", kind: "Human", trustOrigin: "Internal", contract: "Sync", origin: "Asserted", confidence: 100 },
    ] },
  });
  const admission = await (await send("admit draft", `${draftPath}/admit`, "POST")).json() as { admitted?: boolean };
  expect(admission.admitted, "Working draft admission must be real").toBe(true);

  const questions = await (await send("read required questions", `${draftPath}/questions`, "GET")).json() as {
    selection?: { pendingMustQuestions?: { questionKey: string }[] };
  };
  expect(questions.selection?.pendingMustQuestions).toBeDefined();
  for (const item of questions.selection!.pendingMustQuestions!) {
    const answer = Object.hasOwn(requiredAnswers, item.questionKey) ? requiredAnswers[item.questionKey] : undefined;
    if (!answer) throw new Error("The sealed ZIP fixture encountered a new required intake question.");
    await send("record asserted answer", `${draftPath}/answer`, "POST", { questionKey: item.questionKey, answer });
  }
  const run = await (await send("submit admitted draft", `${draftPath}/submit`, "POST", {})).json() as {
    runId?: string;
  };
  expect(run.runId).toMatch(/^(?:[0-9a-f]{32}|[0-9a-f-]{36})$/i);
  const runId = run.runId!;
  const review = `/v1/architecture/review/${encodeURIComponent(runId)}`;
  const readRunState = async () => (await (await send("read review state", review, "GET")).json() as RunDetailsJson).run?.status;
  // Draft submission can publish inline. Start execution only if the draft was admitted without starting it.
  const initial = await readRunState();
  if (initial === "Created" || initial === 1) {
    await send("execute admitted review", `${review}/execute/async`, "POST");
  }
  let readyStatus: Awaited<ReturnType<typeof readRunState>> = initial;
  await expect.poll(async () => {
    readyStatus = await readRunState();
    return isArchitectureRunStatusCommitted(readyStatus) || readyStatus === "ReadyForCommit" || readyStatus === 4;
  }, { timeout: 90_000, message: "the real analysis pipeline produced a sealable review" }).toBe(true);
  if (!isArchitectureRunStatusCommitted(readyStatus)) {
    await send("seal real review", `${review}/finalize`, "POST");
  }
  return runId;
}
