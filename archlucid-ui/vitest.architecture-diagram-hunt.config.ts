import path from "node:path";
import { fileURLToPath } from "node:url";
import { defineConfig } from "vitest/config";

const huntRoot = path.dirname(fileURLToPath(import.meta.url));

export default defineConfig({
  resolve: {
    alias: { "@": path.resolve(huntRoot, "src") },
    tsconfigPaths: true,
  },
  test: {
    environment: "jsdom",
    globals: false,
    include: [
      "src/lib/architecture/architecture-diagram-override-edge.test.ts",
      "src/lib/architecture/architecture-diagram-click-focus.test.ts",
      "src/lib/architecture/architecture-diagram-model.test.ts",
      "src/lib/architecture/architecture-diagram-storage.test.ts",
      "src/lib/architecture/architecture-diagram-selection-url-sync.test.ts",
    ],
    pool: "forks",
    maxWorkers: 1,
    testTimeout: 30_000,
  },
});