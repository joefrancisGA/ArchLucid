import {
  isPostureProjection,
  POSTURE_BASELINE_PROJECTION_HEADER,
  POSTURE_BASELINE_ROUTE,
} from "@/lib/infra-evidence/securenow-posture-adoption-contract";
import { proxyJsonPost } from "@/lib/proxy-json-client";

const GUID = /^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/i;
const EMPTY_GUID = "00000000-0000-0000-0000-000000000000";
// AzureInventoryBaselineKind.Security, which the existing adoption endpoint requires.
const SECURITY_BASELINE_KIND = 2;

function isExactId(value: unknown): value is string {
  return typeof value === "string" && value.length === 36 && value !== EMPTY_GUID && GUID.test(value);
}

export function isExactPostureObservation(observation: Readonly<{ captureId: string; projectionSha256: string }>): boolean {
  return isExactId(observation.captureId) && isPostureProjection(observation.projectionSha256);
}

export async function adoptSecureNowPostureBaseline(
  observation: Readonly<{ captureId: string; projectionSha256: string }>,
): Promise<string> {
  if (!isExactPostureObservation(observation)) {
    throw new Error("An exact posture observation is required.");
  }

  const result = await proxyJsonPost<{ succeeded?: boolean; baselineId?: string | null }>(
    `/api/proxy/${POSTURE_BASELINE_ROUTE}`,
    // Do not send DesignatedBy. Without the projection header, the server must reject this
    // payload, rather than falling through to an ordinary inventory designation.
    { snapshotId: observation.captureId, baselineKind: SECURITY_BASELINE_KIND },
    { headers: { [POSTURE_BASELINE_PROJECTION_HEADER]: observation.projectionSha256 }, cache: "no-store" },
  );

  if (result?.succeeded !== true || !isExactId(result.baselineId)) {
    throw new Error("Posture baseline acceptance was not confirmed.");
  }
  return result.baselineId;
}
