import path from "node:path";
import { fileURLToPath } from "node:url";
import react from "@vitejs/plugin-react";
import { defineConfig } from "vitest/config";

const huntRoot = path.dirname(fileURLToPath(import.meta.url));

export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: { "@": path.resolve(huntRoot, "src") },
    tsconfigPaths: true,
  },
  test: {
    environment: "jsdom",
    globals: false,
    setupFiles: ["./testing/vitest-setup-rtl-mock.tsx", "./vitest.setup.ts"],
    include: [
      "src/app/(operator)/architecture/architecture-intelligence/_sections/use-architecture-intelligence-actions.test.ts",
      "src/lib/architecture-intelligence-analysis-checklist.test.ts",
      "src/app/(operator)/architecture/architecture-intelligence/_sections/architecture-intelligence-client-api.test.ts",
    ],
    pool: "forks",
    maxWorkers: 1,
    testTimeout: 30_000,
  },
});
