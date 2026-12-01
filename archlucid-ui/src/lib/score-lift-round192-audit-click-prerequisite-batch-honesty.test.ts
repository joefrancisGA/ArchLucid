import { describe, expect, it } from "vitest";

import { runScopedAuditExportClickNamesPrerequisite } from "@/lib/runs/run-scoped-audit-export-click-prerequisite";

describe("score lift round192 audit click prerequisite batch honesty", () => {
  it("withholds the seal line from permission and career blocks", () => {
    expect(runScopedAuditExportClickNamesPrerequisite("other")).toBe(false);
    expect(runScopedAuditExportClickNamesPrerequisite("finalize")).toBe(true);
  });
});
