import assert from "node:assert/strict";
import test from "node:test";

import {
  classifyFirstSessionGraphNotFound, firstSessionHttp, firstSessionPublicationReceipt, hasFirstSessionProblem,
} from "./first-session-http-evidence.ts";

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

test("the graph 404 reports whether the review or its snapshot was missing", () => {
  assert.equal(classifyFirstSessionGraphNotFound("Run 'fixture' does not have a graph snapshot."), "graph-snapshot-unavailable");
  assert.equal(classifyFirstSessionGraphNotFound("Run 'fixture' was not found."), "review-not-found");
  assert.equal(classifyFirstSessionGraphNotFound("unrecognized route"), "graph-404-unclassified");
});

test("publication receipts expose only allowlisted statuses and snapshot-presence flags", () => {
  assert.deepEqual(firstSessionPublicationReceipt({ run: {
    legacyRunStatus: "Failed", hasGraphSnapshot: false, hasFindingsSnapshot: false,
    hasGoldenManifest: false, isDeadLettered: true, lastFailureReason: "private detail",
  } }), {
    status: "Failed", hasGraphSnapshot: false, hasFindingsSnapshot: false,
    hasGoldenManifest: false, isDeadLettered: true,
  });
  assert.equal(firstSessionPublicationReceipt({ run: { legacyRunStatus: "private detail" } }).status, "unknown");
  assert.equal(firstSessionPublicationReceipt(undefined).status, "unknown");
});
