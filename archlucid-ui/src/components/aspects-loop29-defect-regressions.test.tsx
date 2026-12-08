import { readFileSync } from "node:fs";
import { join } from "node:path";
import { describe, expect, it } from "vitest";

import { ACCELERATOR_CHOOSER_HELP_CLAIM_DISCIPLINE } from "@/lib/accelerator-chooser-help-evidence-copy";
import { ACCELERATOR_CHOOSER_HELP_PREREQUISITE } from "@/lib/accelerator-chooser-help-guide-content";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";

const hooksDir = join(__dirname, "..", "hooks");

describe("ASPECTS-FE-D-48001-work-ownership-delete-policy-operator-query-key", () => {
  it("scopes work-ownership delete policy under operator query keys", () => {
    const source = readFileSync(join(hooksDir, "use-work-ownership-delete-policy-query.ts"), "utf8");

    expect(source).toContain("operatorQueryKeys.tenantWorkOwnershipDeletePolicy");
    expect(operatorQueryKeys.tenantWorkOwnershipDeletePolicy[0]).toBe("operator");
  });
});

describe("ASPECTS-FE-D-48002-working-career-rehearsal-door-sync-cancel", () => {
  it("cancels server hydrate before applying door state", () => {
    const source = readFileSync(join(hooksDir, "use-working-career-rehearsal-door.ts"), "utf8");

    expect(source).toMatch(/let cancelled = false/);
    expect(source).toMatch(/if \(cancelled \|\| synced === null\)/);
  });
});

describe("ASPECTS-FE-D-48003-workspace-baseline-artifacts-unmount-guard", () => {
  it("guards setState after unmount during baseline artifact fetch", () => {
    const source = readFileSync(join(hooksDir, "use-workspace-baseline-artifacts.ts"), "utf8");

    expect(source).toContain("mountedRef");
    expect(source).toMatch(/if \(!mountedRef\.current\)/);
  });
});

describe("ASPECTS-FE-D-48004-soft-navigation-refresh-release", () => {
  it("releases refresh navigations when the transition settles", () => {
    const source = readFileSync(join(hooksDir, "use-soft-navigation-loading.ts"), "utf8");

    expect(source).toMatch(/pendingModeRef\.current !== "refresh"/);
    expect(source).toMatch(/isPending, releaseNavigation/);
  });
});

describe("ASPECTS-FE-D-48033-accelerator-chooser-help-prerequisite-claim-mismatch", () => {
  it("does not claim packs require a prior finalized review when prerequisite allows first review", () => {
    expect(ACCELERATOR_CHOOSER_HELP_PREREQUISITE.toLowerCase()).toContain("first review");
    expect(ACCELERATOR_CHOOSER_HELP_CLAIM_DISCIPLINE.toLowerCase()).toContain("first review");
    expect(ACCELERATOR_CHOOSER_HELP_CLAIM_DISCIPLINE.toLowerCase()).not.toContain("after a first finalized");
  });
});