import { selectSuccessfulHealthReadySummary, type HealthReadyRead, type HealthReadyResponse } from "@/lib/health-dashboard-ready";
import { HEALTH_READY_PATH } from "@/lib/health-endpoint-paths";
import { mergeRegistrationScopeForProxy } from "@/lib/proxy-fetch-registration-scope";

function isReadinessEntry(entry: unknown): entry is HealthReadyResponse["entries"][number] {
  return typeof entry === "object" && entry !== null
    && "name" in entry && typeof entry.name === "string" && entry.name.trim().length > 0
    && "status" in entry && (
      entry.status === "Healthy" || entry.status === "Degraded" || entry.status === "Unhealthy"
    );
}

function parseUnreadySummary(body: unknown): HealthReadyResponse | null {
  if (typeof body !== "object" || body === null
    || !("status" in body) || (body.status !== "Degraded" && body.status !== "Unhealthy")
    || !("entries" in body) || !Array.isArray(body.entries) || !body.entries.every(isReadinessEntry)) {
    return null;
  }

  // Only diagnostic fields are used from an unsuccessful response.
  return { status: body.status, entries: body.entries.map(({ name, status }) => ({ name, status })) };
}

/** Decodes only the anonymous /health/ready summary on HTTP 503, not a gateway error. */
export async function readUnreadyHealthSummary(response: Response): Promise<HealthReadyResponse | null> {
  const mediaType = response.headers.get("content-type")?.split(";", 1)[0]?.trim().toLowerCase();
  if (response.status !== 503 || mediaType !== "application/json") {
    return null;
  }

  try {
    return parseUnreadySummary(await response.json());
  } catch {
    return null;
  }
}

/** Reads the anonymous readiness report without treating an HTTP 503 as a successful probe. */
export async function fetchHealthReadyReport(): Promise<HealthReadyRead | null> {
  try {
    const res = await fetch(
      HEALTH_READY_PATH,
      mergeRegistrationScopeForProxy({ headers: { Accept: "application/json" }, cache: "no-store" }),
    );

    if (res.ok) {
      return { httpOk: true, summary: (await res.json()) as HealthReadyResponse };
    }

    const summary = await readUnreadyHealthSummary(res);

    return summary === null ? null : { httpOk: false, summary };
  } catch {
    return null;
  }
}

/** Success-only readiness probe for callers that use a non-null result as an availability signal. */
export async function fetchHealthReadySummary(): Promise<HealthReadyResponse | null> {
  return selectSuccessfulHealthReadySummary(await fetchHealthReadyReport());
}
