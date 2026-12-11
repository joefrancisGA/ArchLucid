/** Explicit gap when optional live Azure inventory setup is incomplete. */
export function resolveSecureNowCollectionBlockerKindLine(stepId: string): string | null {
  switch (stepId) {
    case "provider":
      return "For live Azure inventory: Reader role is not confirmed on the subscription in scope.";
    case "subscription":
      return "For live Azure inventory: no Azure subscription is selected for SecureNow scope.";
    case "capture":
      return "For live Azure inventory: the latest Azure inventory capture has not succeeded.";
    default:
      return null;
  }
}