import { defineConfig } from "@playwright/test";

// This proof uses only Playwright's HTTP request fixture. No application
// webServer or browser project is started by this config.
export default defineConfig({
  testDir: "e2e",
  testMatch: "sealed-export-api.proof.ts",
  workers: 1,
  retries: 0,
  forbidOnly: true,
  timeout: 360_000,
});
