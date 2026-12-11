/** SecureNow Free public IP assessment preview (shared-link entry). */
export const SECURENOW_FREE_PUBLIC_IP_ASSESSMENT_PATH = "/security/public-ip-assessment";

export function isSecureNowFreePublicIpAssessmentRoute(pathname: string): boolean {
  return pathname === SECURENOW_FREE_PUBLIC_IP_ASSESSMENT_PATH;
}