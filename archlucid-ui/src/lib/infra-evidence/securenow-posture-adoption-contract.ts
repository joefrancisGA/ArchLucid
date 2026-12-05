export const POSTURE_BASELINE_PROJECTION_HEADER = "SecureNow-Posture-Projection";
export const POSTURE_BASELINE_ROUTE = "v1/infra-evidence/azure-inventory/baselines";

const POSTURE_BASELINE_ROUTE_PATTERN = /^\/?v1(?:\.0)?\/infra-evidence\/azure-inventory\/baselines\/?$/i;
const EXACT_PROJECTION = /^[a-f0-9]{64}$/i;

export function isPostureBaselineAdoptionRequest(method: string, path: string, headers: Headers): boolean {
  return method === "POST" && POSTURE_BASELINE_ROUTE_PATTERN.test(path) &&
    headers.has(POSTURE_BASELINE_PROJECTION_HEADER);
}

export function isPostureProjection(value: unknown): value is string {
  return typeof value === "string" && value.length === 64 && EXACT_PROJECTION.test(value);
}
