import { describe, expect, it } from "vitest";

import {
  buildIntegrationZoneRecovery,
  buildIntegrationZoneRecoveries,
  type IntegrationZoneLoadSlice,
} from "@/lib/integration-zone-recovery";

describe("integration-zone-recovery (TB-2388)", () => {
  it("builds a three-part recovery presentation naming the failed zone and intact zones", () => {
    const zones: IntegrationZoneLoadSlice[] = [
      {
        id: "connection",
        label: "Azure Boards connection",
        failed: false,
        errorMessage: null,
      },
      {
        id: "settings",
        label: "Azure Boards settings",
        failed: true,
        errorMessage: "Database Query Failed",
      },
    ];

    const recovery = buildIntegrationZoneRecovery(zones[1], zones);

    expect(recovery?.zoneLabel).toBe("Azure Boards settings");
    expect(recovery?.presentation.whatFailed).toContain("Azure Boards settings");
    expect(recovery?.presentation.whatFailed).toContain("Database Query Failed");
    expect(recovery?.presentation.whatIsIntact).toContain("Azure Boards connection");
    expect(recovery?.presentation.nextStep).toContain("Azure Boards settings");
  });

  it("returns recoveries only for failed slices in a multi-zone load", () => {
    const zones: IntegrationZoneLoadSlice[] = [
      {
        id: "health",
        label: "Connector health",
        failed: true,
        errorMessage: "Service unavailable",
      },
      {
        id: "settings",
        label: "Outbound settings",
        failed: false,
        errorMessage: null,
      },
    ];

    const recoveries = buildIntegrationZoneRecoveries(zones);

    expect(recoveries).toHaveLength(1);
    expect(recoveries[0]?.zoneId).toBe("health");
    expect(recoveries[0]?.presentation.whatIsIntact).toContain("Outbound settings");
  });

  it("uses uncertain recovery copy when every zone failed to load", () => {
    const zones: IntegrationZoneLoadSlice[] = [
      { id: "health", label: "Connector health", failed: true, errorMessage: "Unavailable" },
      { id: "settings", label: "Outbound settings", failed: true, errorMessage: "Timed out" },
    ];

    const recoveries = buildIntegrationZoneRecoveries(zones);

    expect(recoveries.map((recovery) => recovery.zoneId)).toEqual(["health", "settings"]);
    for (const recovery of recoveries) {
      expect(recovery.presentation.whatIsIntact).toMatch(/refresh/i);
      expect(recovery.presentation.whatIsIntact).not.toContain("Connector health");
      expect(recovery.presentation.whatIsIntact).not.toContain("Outbound settings");
    }
  });
});
