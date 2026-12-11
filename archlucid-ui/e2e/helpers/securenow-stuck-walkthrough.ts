import type { Page, TestInfo } from "@playwright/test";

import { createCognitiveWalkthroughCapture } from "./cognitive-walkthrough-capture";

const STUCK_EXCLUDED = [
  "Owner stuck-state attestation (M-315)",
  "Live connector or collection health",
  "Human usability observation",
] as const;

/** CW-004 prep — collection-missing path from Home through self-service to cloud connections. */
export function createSecureNowStuckCollectionWalkthrough(page: Page, testInfo: TestInfo) {
  return createCognitiveWalkthroughCapture(page, testInfo, {
    enabled: process.env.SECURENOW_STUCK_WALKTHROUGH_CAPTURE === "1",
    journey: "CW-004 stuck-state — collection missing or stale",
    goal: "Follow the visible stuck-state guidance for a missing or stale collection until you reach Azure connections.",
    entry: "SecureNow Home with the Pilot & evidence disclosure opened.",
    stepsAsserted: [
      "On Home, open Pilot & evidence and locate When you are stuck with the collection-missing row.",
      "Open the self-service operator page at the collection anchor.",
      "Use Open in product and land on Azure connections.",
    ],
    participant: "A signed-in SecureNow operator using the synthetic mock shell (ReadAuthority fixture).",
    excluded: STUCK_EXCLUDED,
  });
}