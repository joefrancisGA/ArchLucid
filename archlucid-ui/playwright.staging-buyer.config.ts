import { defineConfig } from "@playwright/test";

// Explicit hosted smoke. No local server, retries, traces, screenshots, or default origin.
export default defineConfig({
  testDir: "./e2e/staging",
  testMatch: "**/buyer-evidence.smoke.ts",
  reporter: "line",
  workers: 1,
  retries: 0,
  timeout: 360_000,
  use: {
    baseURL: process.env.PLAYWRIGHT_BASE_URL,
    trace: "off",
    screenshot: "off",
    video: "off",
  },
});
