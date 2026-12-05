import { describe, expect, it } from "vitest";

import {
  formatIntegrationReadinessFreshness,
  formatIntegrationReadinessLastChecked,
  formatIntegrationReadinessWorkspaceScopeLine,
  INTEGRATION_READINESS_STALE_AFTER_MS,
  isIntegrationReadinessSnapshotStale,
  resolveConnectorConfigureHelper,
  resolveConnectorDetailsLabel,
  resolveConnectorRowActionLabel,
  resolveIntegrationBackgroundDeliveryLabel,
} from "@/lib/integration-readiness-present";
import type { IntegrationEventBusStatusDto } from "@/types/operate-rhythm";

function eventBus(partial: Partial<IntegrationEventBusStatusDto> = {}): IntegrationEventBusStatusDto {
  return {
    publisherConfigured: false,
    transactionalOutboxEnabled: false,
    consumerConfigured: false,
    usesLegacyConnectionString: false,
    smokeReadiness: "NotConfigured",
    ...partial,
  };
}

describe("integration-readiness-present", () => {
  it("maps event bus readiness to plain-language background delivery labels", () => {
    expect(resolveIntegrationBackgroundDeliveryLabel(eventBus({ smokeReadiness: "LocallyValid" }))).toBe("Configured");
    expect(resolveIntegrationBackgroundDeliveryLabel(eventBus({ smokeReadiness: "NotConfigured" }))).toBe("Not required");
    expect(resolveIntegrationBackgroundDeliveryLabel(eventBus({ smokeReadiness: "ConfigurationIncomplete" }))).toBe(
      "Not configured",
    );
  });

  it("uses descriptive configure helpers and detail labels", () => {
    expect(resolveConnectorConfigureHelper("teams")).toMatch(/channel/i);
    expect(resolveConnectorDetailsLabel("Ready", false)).toBe("What this enables");
    expect(resolveConnectorDetailsLabel("Recommended", true)).toBe("View requirements");
    expect(resolveConnectorDetailsLabel("Not configured", false)).toBe("View setup details");
    expect(resolveConnectorRowActionLabel("Recommended", false, "/integrations/teams")).toBe("Open setup");
  });

  it("labels configuration reads without implying a probe timestamp", () => {
    const readAt = new Date("2026-08-12T15:30:00.000Z");

    expect(formatIntegrationReadinessLastChecked(readAt)).toMatch(/^Configuration read at /);
    expect(formatIntegrationReadinessLastChecked(readAt)).not.toMatch(/^Last checked:/);
  });

  it("marks snapshots stale after the readiness threshold", () => {
    const readAt = new Date("2026-08-12T15:30:00.000Z");
    const nowMs = readAt.getTime() + INTEGRATION_READINESS_STALE_AFTER_MS + 1;

    expect(isIntegrationReadinessSnapshotStale(readAt, nowMs)).toBe(true);
    expect(formatIntegrationReadinessFreshness(readAt, null, nowMs).stale).toBe(true);
  });

  it("names workspace scope consistently on the summary strip", () => {
    expect(formatIntegrationReadinessWorkspaceScopeLine("Claims Intake")).toBe("Workspace scope: Claims Intake");
  });

  it("keeps integration readiness fresh through the exact five-minute boundary", () => {
    const readAt = new Date("2026-08-12T15:30:00.000Z");
    const boundary = readAt.getTime() + 5 * 60 * 1_000;

    expect(isIntegrationReadinessSnapshotStale(readAt, boundary - 1)).toBe(false);
    expect(isIntegrationReadinessSnapshotStale(readAt, boundary)).toBe(false);
    expect(isIntegrationReadinessSnapshotStale(readAt, boundary + 1)).toBe(true);
  });

  it("shows the server snapshot age without treating the recent local read as stale", () => {
    const readAt = new Date("2026-08-12T15:29:30.000Z");
    const nowMs = Date.parse("2026-08-12T15:30:00.000Z");
    const localRelativeTime = new Intl.RelativeTimeFormat(undefined, { numeric: "auto" });
    const snapshot = formatIntegrationReadinessFreshness(
      readAt,
      " 2026-08-12T15:00:00.000Z ",
      nowMs,
    );

    expect(snapshot.relativeLine).toBe(localRelativeTime.format(-30, "minute"));
    expect(snapshot.stale).toBe(false);
    expect(formatIntegrationReadinessFreshness(readAt, " ", nowMs).relativeLine).toBe(
      localRelativeTime.format(-30, "second"),
    );
  });
});
