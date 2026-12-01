import path from "node:path";
import { fileURLToPath } from "node:url";
import react from "@vitejs/plugin-react";
import { defineConfig } from "vitest/config";
const huntRoot = path.dirname(fileURLToPath(import.meta.url));
export default defineConfig({
  plugins: [react()],
  resolve: { alias: { "@": path.resolve(huntRoot, "src") }, tsconfigPaths: true },
  test: {
    environment: "jsdom",
    globals: false,
    setupFiles: ["./testing/vitest-setup-rtl-mock.tsx", "./vitest.setup.ts"],
    include: [
      "src/lib/infra-evidence/apply-diagram-view-plan-to-search.test.ts",
      "src/lib/infra-evidence/infra-evidence-diagrams-filter-url.test.ts",
      "src/lib/infra-evidence/infra-diagrams-resource-id-disclosure-url.test.ts",
    ],
    pool: "forks",
    maxWorkers: 1,
    testTimeout: 30_000,
  },
});

