import {
  CLOUD_PROVIDER_NEUTRAL_ORDER,
  type CloudPlatformScope,
  type CloudProviderId,
} from "@/lib/cloud-platform-scope-storage";

export function countVisibleCloudProviders(
  scope: CloudPlatformScope,
  providerOrder: readonly CloudProviderId[] = CLOUD_PROVIDER_NEUTRAL_ORDER,
): number {
  return providerOrder.filter((providerId) => scope[providerId]).length;
}

export function wouldLeaveNoVisibleCloudProviders(
  scope: CloudPlatformScope,
  providerId: CloudProviderId,
  providerOrder: readonly CloudProviderId[] = CLOUD_PROVIDER_NEUTRAL_ORDER,
): boolean {
  if (!scope[providerId]) {
    return false;
  }

  return countVisibleCloudProviders(scope, providerOrder) <= 1;
}
