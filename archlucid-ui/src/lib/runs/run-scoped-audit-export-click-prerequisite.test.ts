import { describe, expect, it } from "vitest";

import { runScopedAuditExportClickNamesPrerequisite } from "@/lib/runs/run-scoped-audit-export-click-prerequisite";

describe("runScopedAuditExportClickNamesPrerequisite", () => {
  it("names the prerequisite only for unsealed and finalize blocks", () => {
    expect(runScopedAuditExportClickNamesPrerequisite("unsealed")).toBe(true);
    expect(runScopedAuditExportClickNamesPrerequisite("finalize")).toBe(true);
    expect(runScopedAuditExportClickNamesPrerequisite("other")).toBe(false);
    expect(runScopedAuditExportClickNamesPrerequisite("none")).toBe(false);
  });
});
