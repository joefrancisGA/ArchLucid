import type { Page, TestInfo } from "@playwright/test";

import { createCognitiveWalkthroughCapture } from "./cognitive-walkthrough-capture";

const FREE_ASSESSMENT_EXCLUDED = [
  "Homepage discovery",
  "Sign-in or live preview grants",
  "Observed network reachability",
  "Human usability observation",
] as const;

const FREE_PARTICIPANT =
  "A first-time SecureNow Free evaluator familiar with Azure inventory, using the fixture Reader role.";

function assertFreeAssessmentCaptureLocation(location: URL, entryWithoutQuery?: boolean) {
  if (location.pathname !== "/security/public-ip-assessment" ||
      (entryWithoutQuery === true && location.search !== "")) {
    throw new Error("SecureNow Free walkthrough only captures its loopback synthetic assessment entry");
  }
}

/** CW-001 is opt-in evidence from the synthetic Free mock test, not a second journey. */
export function createSecureNowFreeWalkthrough(page: Page, testInfo: TestInfo) {
  return createCognitiveWalkthroughCapture(page, testInfo, {
    enabled: process.env.SECURENOW_FREE_WALKTHROUGH_CAPTURE === "1",
    journey: "CW-001",
    goal: "Find a public IP, explain what SecureNow can and cannot conclude about it, and find the supporting evidence. Identify what else can be taken away for the same snapshot.",
    entry: "A direct assessment link with a synthetic snapshot already selected.",
    stepsAsserted: [
      "Open the direct assessment with a preloaded synthetic snapshot and display its public IP.",
      "Open Technical justification and Evidence references and verify the documented reachability limitation and cited inventory row.",
      "View the full architecture diagram, verify the capture-gaps notice, and download matching Mermaid source for the same snapshot.",
    ],
    participant: FREE_PARTICIPANT,
    excluded: FREE_ASSESSMENT_EXCLUDED,
    assertCaptureLocation: (location) => assertFreeAssessmentCaptureLocation(location),
  });
}

export function createSecureNowFreeRetryWalkthrough(page: Page, testInfo: TestInfo) {
  return createCognitiveWalkthroughCapture(page, testInfo, {
    enabled: process.env.SECURENOW_FREE_RETRY_WALKTHROUGH_CAPTURE === "1",
    journey: "CW-001 load failure and retry",
    goal: "Recover a public IP assessment when the first load fails, without mistaking the failure for an empty inventory.",
    entry: "A direct assessment link with a preloaded synthetic snapshot that initially fails to load.",
    stepsAsserted: [
      "Open the preloaded assessment and verify a safe failure message with retry; no assessment results or bogus empty inventory.",
      "Retry and verify the same snapshot loads with summary, table, and no raw upstream diagnostic.",
    ],
    participant: FREE_PARTICIPANT,
    excluded: FREE_ASSESSMENT_EXCLUDED,
    assertCaptureLocation: (location) => assertFreeAssessmentCaptureLocation(location),
  });
}

export function createSecureNowFreeEntryWalkthrough(
  page: Page,
  testInfo: TestInfo,
  scenario: "with-snapshot" | "without-snapshot",
) {
  return createCognitiveWalkthroughCapture(page, testInfo, {
    enabled: process.env.SECURENOW_FREE_ENTRY_WALKTHROUGH_CAPTURE === "1",
    journey: "SecureNow Free preview entry",
    goal: "Try to begin a public IP assessment from the shared preview link.",
    entry: "A direct assessment link without a snapshot preselected.",
    stepsAsserted: scenario === "with-snapshot"
      ? [
          "Open the shared assessment entry and verify the snapshot form starts empty.",
          "Enter the supplied synthetic snapshot ID and load it using the visible assessment button.",
          "Verify the known public IP and the untested live reachability status.",
        ]
      : [
          "Open the shared assessment entry without a snapshot ID.",
          "Verify that the existing-snapshot prerequisite is visible, the load action stays disabled, and no assessment request or result occurs.",
        ],
    participant: FREE_PARTICIPANT,
    excluded: FREE_ASSESSMENT_EXCLUDED,
    assertCaptureLocation: (location) => assertFreeAssessmentCaptureLocation(location, true),
  });
}