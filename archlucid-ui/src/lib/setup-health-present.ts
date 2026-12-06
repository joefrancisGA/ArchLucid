import type { HealthReadyResponse } from "@/lib/health-dashboard-types";

export type SetupHealthTone = "ready" | "attention" | "unknown";

export type SetupHealthPresentation = {
  readonly tone: SetupHealthTone;
  readonly label: string;
  readonly isHealthy: boolean;
};

/** Readiness is a status token: "Unhealthy" and "Broken" are not positive evidence. */
export function isSetupHealthReady(
  status: string | null | undefined,
  { acceptOk = false }: { readonly acceptOk?: boolean } = {},
): boolean {
  const normalized = status?.trim().toLowerCase();

  return normalized === "healthy" || (acceptOk && normalized === "ok");
}

/** Maps anonymous `GET /health/ready` summary to operator-facing setup health copy. */
export function resolveSetupHealthPresentation(body: HealthReadyResponse | null): SetupHealthPresentation {
  if (body === null) {
    return {
      tone: "unknown",
      label: "Workspace setup incomplete",
      isHealthy: false,
    };
  }

  const status = (body.status ?? "").toLowerCase();

  if (status.includes("unhealthy")) {
    return {
      tone: "attention",
      label: "Setup blocked",
      isHealthy: false,
    };
  }

  if (status.includes("degraded") || status.includes("warn")) {
    return {
      tone: "attention",
      label: "Setup needs attention",
      isHealthy: false,
    };
  }

  if (isSetupHealthReady(status, { acceptOk: true })) {
    return {
      tone: "ready",
      label: "Setup healthy",
      isHealthy: true,
    };
  }

  return {
    tone: "attention",
    label: "Setup blocked",
    isHealthy: false,
  };
}
