import assert from "node:assert/strict";
import test from "node:test";

import { firstSessionHttp, hasFirstSessionProblem } from "./first-session-http-evidence.ts";

test("authenticated request errors emit only a fixed stage and reason", async () => {
  await assert.rejects(
    firstSessionHttp("review-export", async () => {
      throw new Error("Cookie: synthetic-session; Authorization: synthetic-bearer; X-CSRF-Token: synthetic-csrf");
    }),
    (error) => {
      assert.equal(error.message, "First-session review-export: request-failed");
      assert.equal(error.cause, undefined);
      assert.doesNotMatch(error.stack, /synthetic-|Cookie:|Authorization:|X-CSRF-Token:/);
      return true;
    },
  );
});

test("problem checks return a boolean without attaching the response payload", () => {
  assert.equal(hasFirstSessionProblem("Recorded evidence conflicts remain unresolved.", "evidence-conflict"), true);
  assert.equal(hasFirstSessionProblem("Export requires a finalized review.", "unsealed-export"), true);
  assert.equal(hasFirstSessionProblem("Cookie: synthetic-session", "unsealed-export"), false);
});
