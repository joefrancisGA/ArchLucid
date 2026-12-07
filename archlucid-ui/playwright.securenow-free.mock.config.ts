import { defineConfig, devices } from "@playwright/test";

import { secureNowMockE2eWebServerEnv } from "./e2e/helpers/securenow-mock-e2e-harness";

const secureNowMockEnv = secureNowMockE2eWebServerEnv();
const port = process.env.MOCK_E2E_SECURENOW_PORT ?? "3004";
const baseURL = `http://127.0.0.1:${port}`;
const start = "node --import tsx e2e/start-e2e-with-mock.ts";
const ipOnly = process.env.SECURENOW_FREE_BROWSER_IP_ONLY === "1";

export default defineConfig({
  testDir: "e2e",
  testMatch: "securenow-free.browser.ts",
  ...(ipOnly ? { grep: /@ip-only/ } : { grepInvert: /@ip-only/ }),
  fullyParallel: false,
  forbidOnly: Boolean(process.env.CI),
  retries: 0,
  workers: 1,
  timeout: 120_000,
  expect: { timeout: 30_000 },
  outputDir: process.env.PLAYWRIGHT_OUTPUT_DIR ?? "test-results/securenow-free",
  use: {
    ...devices["Desktop Chrome"],
    baseURL,
    trace: "off",
    ...(process.env.PLAYWRIGHT_CHROMIUM_EXECUTABLE_PATH ? {
      launchOptions: { executablePath: process.env.PLAYWRIGHT_CHROMIUM_EXECUTABLE_PATH },
    } : {}),
  },
  webServer: {
    command: process.env.MOCK_E2E_SKIP_NEXT_BUILD === "1" ? start : `npm run build && ${start}`,
    url: `${baseURL}/security/public-ip-assessment`,
    reuseExistingServer: process.env.MOCK_E2E_REUSE_SERVER === "1",
    timeout: 30 * 60 * 1_000,
    env: {
      ...process.env,
      ...secureNowMockEnv,
      PORT: port,
      TSX_TSCONFIG_PATH: "e2e/tsconfig.json",
      NEXT_PUBLIC_SUPPRESS_ONBOARDING_TOUR: "1",
      NEXT_PUBLIC_OPERATOR_EXPERIENCE: "operator",
      NEXT_PUBLIC_DEMO_MODE: "false",
      NEXT_PUBLIC_DEMO_STATIC_OPERATOR: "false",
      MOCK_AUTH_ME_ROLE: "Reader",
      SECURENOW_FREE_PUBLIC_IP_ASSESSMENT_UI_ENABLED: "true",
      SECURENOW_FREE_ARCHITECTURE_DIAGRAM_UI_ENABLED: ipOnly ? "false" : "true",
    },
  },
});
