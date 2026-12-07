import assert from "node:assert/strict";
import test from "node:test";

import { createReviewRetryFixture, newRetryFixtureRunId } from "./review-retry.ts";

test("a retry fixture is isolated, accepts one execute, and resumes the same review", () => {
  const handle = createReviewRetryFixture({
    architectureRequestId: "same-intake",
    projectId: "fixture-project",
    createdUtc: "2025-06-01T12:00:00.000Z",
  });
  const runId = newRetryFixtureRunId();
  const anotherRun = newRetryFixtureRunId();
  const detail = (id) => `/v1/authority/reviews/${id}/buyer-summary`;
  const execute = `/v1/architecture/review/${runId}/execute/async`;
  const operation = `/v1/operations/run:${runId}`;

  function request(method, path) {
    const result = {};
    const response = {
      writeHead(status, headers) { Object.assign(result, { status, headers }); },
      end() {},
    };
    result.handled = handle(method, path, response, (_, status, body) => Object.assign(result, { status, body }));
    return result;
  }

  assert.equal(request("GET", "/v1/authority/reviews/unrelated/buyer-summary").handled, false);
  assert.equal(request("GET", detail(runId)).body.run.legacyRunStatus, "Failed");
  assert.deepEqual(request("POST", execute), { handled: true, status: 202, headers: { Location: operation } });
  assert.equal(request("POST", execute).status, 409);
  assert.equal(request("GET", operation).body.state, "Failed"); // Stale prior-attempt heartbeat.
  assert.equal(request("GET", operation).body.state, "Running");
  assert.equal(request("GET", operation).body.state, "Running");
  const completion = request("GET", operation).body;
  assert.equal(completion.state, "Succeeded");
  assert.equal(completion.resultRef.runId, runId);
  const recovered = request("GET", detail(runId)).body.run;
  assert.equal(recovered.runId, runId);
  assert.equal(recovered.architectureRequestId, "same-intake");
  assert.equal(recovered.legacyRunStatus, "ReadyForCommit");
  assert.equal(recovered.retryCount, 1);
  assert.equal(recovered.goldenManifestId, undefined);
  assert.equal(request("GET", detail(anotherRun)).body.run.legacyRunStatus, "Failed");
});
