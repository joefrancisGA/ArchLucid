import path from "node:path";
import { fileURLToPath } from "node:url";

import { defineConfig } from "vitest/config";

const huntRoot = path.dirname(fileURLToPath(import.meta.url));

/** Scoped hunt config: queue API unit tests only (no RTL setup / sibling node_modules). */
export default defineConfig({
  resolve: {
    alias: {
      "@": path.resolve(huntRoot, "src"),
    },
    tsconfigPaths: true,
  },
  test: {
    environment: "jsdom",
    globals: false,
    setupFiles: ['./vitest.setup.ts'],
    include: [
      "src/lib/infra-evidence/securenow-question-queue-api.test.ts",
      "src/lib/infra-evidence/securenow-question-mutation-resource-id.test.ts",
    ],
    pool: "forks",
    maxWorkers: 1,
    clearMocks: true,
    restoreMocks: true,
    testTimeout: 30_000,
  },
});
