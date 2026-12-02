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
        if (!id.endsWith("/components/wizard/steps/WizardStepIdentity.tsx")) return;

        const compiled = babel.transformSync(source, {
          filename: id,
          plugins: [reactCompiler],
          parserOpts: { plugins: ["typescript", "jsx"] },
          configFile: false,
          babelrc: false,
          sourceMaps: true,
        });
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
