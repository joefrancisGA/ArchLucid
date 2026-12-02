import assert from "node:assert/strict";
import { once } from "node:events";
import { createServer } from "node:http";
import test from "node:test";

import {
  buildUpdatedBaseline,
  compareFirstLoadJsBudget,
  parseRouteBundleStatsFirstLoadJsKb,
} from "./first-load-js-baseline.mjs";
import { waitForHttpOk } from "./run-lighthouse-ci.mjs";

const baseline = { schemaVersion: 1, regressionToleranceKb: 5, routes: { "/welcome": { firstLoadJsKb: 10 } } };
const trackedRoutes = ["/welcome"];

test("invalid diagnostics cannot become passing or refreshable measurements", () => {
  const malformed = [NaN, Infinity, -1024].map((firstLoadUncompressedJsBytes) => ({
    route: "/welcome/page",
    firstLoadUncompressedJsBytes,
  }));
  const evidence = parseRouteBundleStatsFirstLoadJsKb(malformed);

  assert.equal(evidence.has("/welcome"), false);
  assert.equal(compareFirstLoadJsBudget(evidence, baseline, trackedRoutes).ok, false);
  assert.throws(() => buildUpdatedBaseline(new Map([["/welcome", NaN]]), baseline, trackedRoutes), /invalid/);
});

test("invalid baseline limits do not pass and valid measurements keep the budget behavior", () => {
  const evidence = new Map([["/welcome", 11]]);
  assert.equal(compareFirstLoadJsBudget(evidence, { ...baseline, regressionToleranceKb: Infinity }, trackedRoutes).ok, false);
  const missingMeasurement = { ...baseline, routes: { "/welcome": {} } };
  assert.equal(compareFirstLoadJsBudget(evidence, missingMeasurement, trackedRoutes).ok, false);
  assert.equal(compareFirstLoadJsBudget(evidence, baseline, trackedRoutes).ok, true);
  assert.equal(compareFirstLoadJsBudget(new Map([["/welcome", 16]]), baseline, trackedRoutes).ok, false);
});

async function loopback(t, handler) {
  const server = createServer(handler);
  server.listen(0, "127.0.0.1");
  await once(server, "listening");
  t.after(() => {
    server.closeAllConnections();
    server.close();
  });
  return `http://127.0.0.1:${server.address().port}/welcome`;
}

test("Lighthouse waits through a 404 and only proceeds on a 2xx", { timeout: 3_000 }, async (t) => {
  let requests = 0;
  const url = await loopback(t, (_request, response) => {
    response.writeHead(++requests === 1 ? 404 : 200).end();
  });
  await waitForHttpOk(url, 1_000, 5);
  assert.equal(requests, 2);
});

test("Lighthouse readiness times out even when the server never sends headers", { timeout: 3_000 }, async (t) => {
  const url = await loopback(t, () => {});
  await assert.rejects(waitForHttpOk(url, 150, 5), /Timed out waiting/);
});
