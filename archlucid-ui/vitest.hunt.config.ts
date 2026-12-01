import path from "node:path";
import { fileURLToPath } from "node:url";

import react from "@vitejs/plugin-react";
import { defineConfig } from "vitest/config";

const huntRoot = path.dirname(fileURLToPath(import.meta.url));

export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: {
      "@": path.resolve(huntRoot, "src"),
    },
    tsconfigPaths: true,
  },
  test: {
    environment: "jsdom",
    globals: false,
    setupFiles: ["./testing/vitest-setup-rtl-mock.tsx", "./vitest.setup.ts", "./testing/vitest-memory-telemetry.mjs"],
    include: [
      "src/lib/product-line/securenow-citation-rejection-detail.test.ts",
      "src/lib/product-line/securenow-compliance-routes.test.ts",
      "src/lib/auth/livelihood-mutation-401-resume.test.ts",
      "src/lib/auth/live-seat-training-walkthrough-from-home.test.ts",
      "src/lib/auth/exit-live-seat-training.test.ts",
      "src/components/auth/FirstSessionPurposeChooserHost.test.tsx",
      "src/lib/proxy/bff-session-request.test.ts",
      "src/lib/auth/post-auth-bootstrap-denial-copy.test.ts",
      "src/lib/api/downloads-blob-trigger-browser.test.ts",
      "src/lib/api/downloads-blob-trigger-scoped-proxy.test.ts",
      "src/lib/api/downloads-export-jobs.test.ts",
      "src/lib/learning-planning-report-download.test.ts",
      "src/lib/product-learning-report-download.test.ts",
      "src/lib/security-evidence-path-api.test.ts",
      "src/lib/security-evidence-path-presentation.test.ts",
      "src/lib/security-evidence-path-cut-point-presentation.test.ts",
      "src/lib/security-evidence-path-rank-display.test.ts",
      "src/lib/governance/remediation-factory-path-view.test.ts",
      "src/lib/governance/remediation-factory-ranked-path-view-counts.test.ts",
      "src/lib/remediation-factory/remediation-factory-page-cut-points.test.ts",
      "src/lib/remediation-factory/remediation-factory-top-cut-path-highlight.test.ts",
      "src/lib/remediation-priority-reader-sentence.test.ts",
      "src/lib/governance/audit-evidence-package-api.test.ts",
    ],
    pool: "forks",
    maxWorkers: 1,
    clearMocks: true,
    restoreMocks: true,
    testTimeout: 30_000,
  },
});
