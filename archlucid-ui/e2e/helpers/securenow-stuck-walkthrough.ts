import type { Page, TestInfo } from "@playwright/test";

import { createCognitiveWalkthroughCapture } from "./cognitive-walkthrough-capture";

const STUCK_EXCLUDED = [
  "Owner stuck-state attestation (M-315)",
  "Live connector or collection health",
  "Human usability observation",
] as const;

const STUCK_PARTICIPANT =
  "A signed-in SecureNow operator using the synthetic mock shell (ReadAuthority fixture).";

export type SecureNowStuckWalkthroughScenario = "collection" | "connector" | "ranking" | "email";

type StuckWalkthroughStep =
  | "home-stuck"
  | "self-service-step"
  | "destination";

const STUCK_JOURNEY_BY_SCENARIO: Record<SecureNowStuckWalkthroughScenario, string> = {
  collection: "CW-004 stuck-state — collection missing or stale",
  connector: "CW-004 stuck-state — connector will not finish",
  ranking: "CW-004 stuck-state — no ranked path or not verified",
  email: "CW-004 stuck-state — still stuck",
};

const STUCK_GOAL_BY_SCENARIO: Record<SecureNowStuckWalkthroughScenario, string> = {
  collection:
    "Follow the visible stuck-state guidance for a missing or stale collection until you reach Azure connections.",
  connector:
    "Follow the visible stuck-state guidance for a stuck connector until you reach connection status.",
  ranking:
    "Follow the visible stuck-state guidance for ranking gaps until you reach Priorities & waves.",
  email:
    "Follow the visible stuck-state guidance for still stuck until you reach the support mailto.",
};

const STUCK_STEPS_ASSERTED: Record<SecureNowStuckWalkthroughScenario, readonly string[]> = {
  collection: [
    "On Home, open Pilot & evidence and open the collection-missing self-service row.",
    "On the self-service page at the collection anchor, use Open in product.",
    "Land on Azure connections.",
  ],
  connector: [
    "On Home, open Pilot & evidence and open the connector self-service row.",
    "On the self-service page at the connector anchor, use Open in product.",
    "Land on connection status.",
  ],
  ranking: [
    "On Home, open Pilot & evidence and open the ranking self-service row.",
    "On the self-service page at the ranking anchor, use Open Priorities & waves.",
    "Land on remediation factory.",
  ],
  email: [
    "On Home, open Pilot & evidence and open the still-stuck self-service row.",
    "On the self-service page at the email anchor, verify Email support mailto.",
    "mailto uses subject SecureNow.",
  ],
};

/** CW-004 prep — stuck-state paths from Home through self-service (signed-in mock). */
export function createSecureNowStuckWalkthrough(
  page: Page,
  testInfo: TestInfo,
  scenario: SecureNowStuckWalkthroughScenario,
) {
  return createCognitiveWalkthroughCapture<StuckWalkthroughStep>(page, testInfo, {
    enabled: process.env.SECURENOW_STUCK_WALKTHROUGH_CAPTURE === "1",
    journey: STUCK_JOURNEY_BY_SCENARIO[scenario],
    goal: STUCK_GOAL_BY_SCENARIO[scenario],
    entry: "SecureNow Home with the Pilot & evidence disclosure opened.",
    stepsAsserted: STUCK_STEPS_ASSERTED[scenario],
    participant: STUCK_PARTICIPANT,
    excluded: STUCK_EXCLUDED,
  });
}

/** @deprecated Use createSecureNowStuckWalkthrough(page, testInfo, "collection"). */
export function createSecureNowStuckCollectionWalkthrough(page: Page, testInfo: TestInfo) {
  return createSecureNowStuckWalkthrough(page, testInfo, "collection");
}