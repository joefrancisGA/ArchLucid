import type { EnterpriseStatusKind } from "@/lib/design-tokens";
import type { HealthReadyResponse } from "@/lib/health-dashboard-types";
import { isSetupHealthReady } from "@/lib/setup-health-present";

export type TroubleshootingPlatformStatus = {
  readonly kind: EnterpriseStatusKind;
  readonly label: string;
};

type PlatformSeverity = "healthy" | "degraded" | "unhealthy" | "unknown";

function severityFromStatus(raw: string): PlatformSeverity {
  const status = raw.toLowerCase();

  if (status.includes("unhealthy") || status.includes("fail") || status.includes("error")) {
    return "unhealthy";
  }

  if (status.includes("degraded") || status.includes("warn")) {
    return "degraded";
  }

  if (isSetupHealthReady(status, { acceptOk: true })) {
    return "healthy";
  }

  return "unknown";
}

function worseSeverity(left: PlatformSeverity, right: PlatformSeverity): PlatformSeverity {
  const rank: Record<PlatformSeverity, number> = {
    healthy: 0,
    unknown: 1,
    degraded: 2,
    unhealthy: 3,
  };

  return rank[right] > rank[left] ? right : left;
}

/** Maps anonymous readiness to troubleshooting Start-here StatusTag copy (worst of overall + entries). */
export function resolveTroubleshootingPlatformStatus(
  body: HealthReadyResponse | null,
): TroubleshootingPlatformStatus {
  if (body === null) {
    return {
      kind: "neutral",
      label: "Status unavailable",
    };
  }

  let severity = severityFromStatus(body.status ?? "");

  for (const entry of body.entries ?? []) {
    severity = worseSeverity(severity, severityFromStatus(entry.status ?? ""));
  }

  switch (severity) {
    case "unhealthy":
      return {
        kind: "blocked",
        label: "Platform unhealthy",
      };

    case "degraded":
      return {
        kind: "needs-attention",
        label: "Platform degraded",
      };

    case "healthy":
      return {
        kind: "ready",
        label: "Platform healthy",
      };

    case "unknown":
      return {
        kind: "needs-attention",
        label: "Platform status unclear",
      };

    default: {
      const exhaustive: never = severity;

      return exhaustive;
    }
  }
}

export function formatTroubleshootingCheckedAt(checkedAt: Date): string {
  // Clock-only label has no shared formatter; pinned to UTC with the zone shown so operators
  // comparing this line against an incident timeline read the same clock (TB-1678).
  const time = checkedAt.toLocaleTimeString("en-US", {
    timeZone: "UTC",
    hour: "2-digit",
    minute: "2-digit",
    timeZoneName: "short",
  });

  return `Checked at ${time}`;
}
