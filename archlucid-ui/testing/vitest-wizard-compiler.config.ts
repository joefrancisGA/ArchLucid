import { createRequire } from "node:module";
import { defineConfig } from "vitest/config";

import baseline from "../vitest.config";

const require = createRequire(import.meta.url);
const babel = require("@babel/core");
const reactCompiler = require("babel-plugin-react-compiler");

// Run from archlucid-ui: vitest run --config testing/vitest-wizard-compiler.config.ts
// Use the same compiler as the Next build on the shared identity field. The normal
// Vitest setup does not compile it and can mask stale registrations after a preset reset.
export default defineConfig({
  ...baseline,
  plugins: [
    ...(baseline.plugins ?? []),
    {
      name: "wizard-identity-react-compiler",
      enforce: "pre",
      transform(source, id) {
        // Vite plugin `id` can include query params (e.g. `...?v=...`), so strip them before matching.
        const cleanId = id.split("?", 1)[0];
        if (!cleanId.endsWith("/components/wizard/steps/WizardStepIdentity.tsx")) return;

        const compiled = babel.transformSync(source, {
          filename: cleanId,
          plugins: [reactCompiler],
          parserOpts: { plugins: ["typescript", "jsx"] },
          configFile: false,
          babelrc: false,
          sourceMaps: true,
        });

        if (!compiled?.code) {
          throw new Error(`Failed to compile ${cleanId} with babel-plugin-react-compiler`);
        }

        return { code: compiled.code, map: compiled.map };
      },
    },
  ],
  test: {
    ...baseline.test,
    include: [
      "src/**/QuickStartWizard.test.tsx",
      "src/**/SimplifiedPilotWizard.test.tsx",
      "src/**/WizardStepIdentity.test.tsx",
    ],
  },
});
