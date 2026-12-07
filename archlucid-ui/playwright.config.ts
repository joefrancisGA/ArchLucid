import { createRequire } from "node:module";
import { defineConfig, devices, type ReporterDescription } from "@playwright/test";

const require = createRequire(import.meta.url);

/**
 * Default Playwright config: **live ArchLucid API + SQL** (operator journeys + live axe routes).
 * CI (`ui-e2e-live`) sets `LIVE_E2E_SKIP_NEXT_BUILD=1` after a separate `npm run build`.
 *
 * Mock-backed specs: `npx playwright test -c playwright.mock.config.ts`.
 */
const skipNextBuild = process.env.LIVE_E2E_SKIP_NEXT_BUILD === "1";

/** Extra JSON report for the RC live UI job. Unset everywhere else so local and other CI lanes stay list/html only. */
function ciReporters(): ReporterDescription[] {
  const reporters: ReporterDescription[] = [
    ["list"],
    ["html", { open: "never", outputFolder: "playwright-report" }],
  ];
  const jsonOutputFile = process.env.RELEASE_GATE_PLAYWRIGHT_JSON?.trim() ?? "";

  if (jsonOutputFile.length > 0) {
    reporters.push(["json", { outputFile: jsonOutputFile }]);
  }

  return reporters;
}

const liveUiBaseUrl = process.env.PLAYWRIGHT_BASE_URL ?? "http://127.0.0.1:3000";
const liveWebServerCommand = skipNextBuild
  ? "npx tsx --tsconfig e2e/tsconfig.json e2e/start-e2e-live-api.ts"
  : "npm run build && npx tsx --tsconfig e2e/tsconfig.json e2e/start-e2e-live-api.ts";

export default defineConfig({
  testDir: "e2e",
  globalSetup: require.resolve("./e2e/global-setup-live-api-infra.ts"),
  /**
   * `live-api-*.spec.ts` — journeys against real SQL + API.
   * `marketing-accessibility-public.spec.ts` — static marketing route (no API); still uses the live webServer bundle.
   */
  testMatch: ["live-api-invite-flow.spec.ts", "live-api-*.spec.ts", "demo-workspace-*.smoke.spec.ts", "marketing-accessibility-public.spec.ts", "marketing-demo-preview.spec.ts"],
  fullyParallel: false,
  forbidOnly: Boolean(process.env.CI),
  retries: process.env.CI ? 1 : 0,
  workers: 1,
  reporter: process.env.CI ? ciReporters() : "list",
  use: {
    baseURL: liveUiBaseUrl,
    trace: "on-first-retry",
  },
  projects: [{ name: "chromium", use: { ...devices["Desktop Chrome"] } }],
  webServer: {
    command: liveWebServerCommand,
    url: liveUiBaseUrl,
    reuseExistingServer: !process.env.CI,
    // Local `npm run build` + standalone asset sync routinely exceeds 3 minutes on Windows HDDs /
    // cold caches; CI uses LIVE_E2E_SKIP_NEXT_BUILD=1 and only waits for standalone boot (120s).
    timeout: skipNextBuild ? 120_000 : 600_000,
    env: {
      LIVE_API_URL: process.env.LIVE_API_URL ?? "http://127.0.0.1:5128",
      // RSC run-detail SSR calls the API directly (not Playwright request). Mirror live E2E auth lanes:
      // ApiKey CI sets LIVE_API_KEY only; JWT CI sets ARCHLUCID_PROXY_BEARER_TOKEN before Playwright.
      ARCHLUCID_API_KEY: process.env.ARCHLUCID_API_KEY ?? process.env.LIVE_API_KEY ?? "",
      ARCHLUCID_PROXY_BEARER_TOKEN:
        process.env.ARCHLUCID_PROXY_BEARER_TOKEN ?? process.env.LIVE_JWT_TOKEN ?? "",
      ARCHLUCID_BFF_SESSION_SIGNING_SECRET:
        process.env.ARCHLUCID_BFF_SESSION_SIGNING_SECRET ?? "",
      // CI may serve the browser on localhost while Next derives its request origin from loopback binding.
      ARCHLUCID_BFF_ALLOWED_ORIGINS: process.env.PLAYWRIGHT_BASE_URL ?? "",
      ARCHLUCID_PROXY_ALLOW_CLIENT_SCOPE_HEADERS: process.env.ARCHLUCID_PROXY_ALLOW_CLIENT_SCOPE_HEADERS ?? "true",
      NEXT_PUBLIC_SUPPRESS_ONBOARDING_TOUR: "1",
    },
  },
});
