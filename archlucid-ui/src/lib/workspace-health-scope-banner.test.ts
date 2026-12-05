import { describe, expect, it } from "vitest";

import { formatSponsorWorkspaceScopeDescription } from "@/lib/workspace-health-scope-banner";

describe("formatSponsorWorkspaceScopeDescription", () => {
  it("uses stored labels only for the matching effective request scope", () => {
    const text = formatSponsorWorkspaceScopeDescription(
      {
        tenantId: "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
        workspaceId: "11111111-2222-3333-4444-555555555555",
        projectId: "66666666-7777-8888-9999-aaaaaaaaaaaa",
        workspaceLabel: "North America",
        projectLabel: "Core platform",
      },
      { tenantId: "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee", workspaceId: "11111111-2222-3333-4444-555555555555", projectId: "66666666-7777-8888-9999-aaaaaaaaaaaa" },
    );

    expect(text).toContain("North America");
    expect(text).toContain("Core platform");
    expect(text).toContain("not a cross-workspace sponsor rollup");
  });

  it("does not label current workspace metrics with a stale sample selection", () => {
    const text = formatSponsorWorkspaceScopeDescription({
      tenantId: "same-tenant", workspaceId: "sample", projectId: "same-project",
      workspaceLabel: "Sample workspace", projectLabel: "Sample project",
    }, { tenantId: "same-tenant", workspaceId: "live", projectId: "same-project" });

    expect(text).toContain("workspace live");
    expect(text).not.toContain("Sample workspace");
  });

  it("falls back to header IDs when no operator record", () => {
    const text = formatSponsorWorkspaceScopeDescription(null, {
      tenantId: "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
      workspaceId: "bbbbbbbb-cccc-dddd-eeee-ffffffffffff",
      projectId: "cccccccc-dddd-eeee-ffff-000000000000",
    });

    expect(text).toContain("aaaaaaaa…");
    expect(text).toContain("bbbbbbbb…");
  });
});
