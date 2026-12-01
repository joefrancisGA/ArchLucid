import path from "node:path";
import { fileURLToPath } from "node:url";
import react from "@vitejs/plugin-react";
import { defineConfig } from "vitest/config";

const huntRoot = path.dirname(fileURLToPath(import.meta.url));

/** Scoped set-3 ui-marketing-surfaces hunt tests (no RTL provider setup). */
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
    setupFiles: ["./vitest.setup.ts"],
    include: [
      "src/components/marketing/MarketingAccessibilityMarkdownInline.test.tsx",
      "src/lib/marketing/build-self-demo-cta-href.test.ts",
      "src/components/marketing/MarketingPricingQuotePanel.test.tsx",
      "src/hooks/use-marketing-early-access-submit.test.ts",
    ],
    pool: "forks",
    maxWorkers: 1,
    clearMocks: true,
    restoreMocks: true,
    testTimeout: 30_000,
  },
});
