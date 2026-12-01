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
      "src/lib/architecture/architecture-diagram-override-edge.test.ts",
      "src/lib/architecture/architecture-diagram-click-focus.test.ts",
      "src/lib/architecture/architecture-diagram-model.test.ts",
      "src/lib/architecture/architecture-diagram-storage.test.ts",
      "src/lib/architecture/architecture-diagram-selection-url-sync.test.ts",
      "src/lib/architecture/architecture-diagram-selection-url.test.ts",
      "src/components/architecture/use-architecture-diagram-panel.on-save-mermaid.test.tsx",
      "src/components/architecture/use-architecture-diagram-panel.diagram-model-url-sync.test.tsx",
      "src/components/architecture/use-architecture-diagram-panel.highlighted-node-url.test.tsx",
      "src/components/architecture/use-architecture-diagram-panel.highlighted-node-router-lag.test.tsx",
      "src/components/architecture/use-architecture-diagram-panel.orphan-diag-url.test.tsx",
      "src/components/architecture/use-architecture-diagram-panel.router-search-fallback.test.tsx",
      "src/components/architecture/use-architecture-diagram-panel.stale-router-committed-window.test.tsx",
      "src/components/architecture/use-architecture-diagram-panel.diag-edit-deep-link.test.tsx",
      "src/components/architecture/use-architecture-diagram-panel.diag-edit-readonly.test.tsx",
      "src/components/architecture/use-architecture-diagram-panel.diag-edit-inferred-lock.test.tsx",
      "src/components/architecture/use-architecture-diagram-panel.version-switch-editor.test.tsx",
      "src/components/architecture/use-architecture-diagram-panel.pass-25-monitors.test.tsx",
      "src/components/architecture/use-architecture-diagram-panel.version-activate-race.test.tsx",
      "src/components/architecture/use-architecture-diagram-panel.insufficient-cached.test.tsx",
      "src/components/architecture/use-architecture-diagram-panel.copy-display-parity.test.tsx",
      "src/components/architecture/use-architecture-diagram-panel.pass-30-monitors.test.tsx",
      "src/components/architecture/use-architecture-diagram-panel.pass-31-monitors.test.tsx",
    ],
    pool: "forks",
    maxWorkers: 1,
    testTimeout: 30_000,
  },
});


