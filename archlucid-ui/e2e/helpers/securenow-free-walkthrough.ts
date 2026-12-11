import { execFileSync } from "node:child_process";
import fs from "node:fs/promises";
import path from "node:path";
import type { Page, TestInfo } from "@playwright/test";

/** CW-001 is opt-in evidence from the synthetic Free mock test, not a second journey. */
export function createSecureNowFreeWalkthrough(page: Page, testInfo: TestInfo) {
  return createWalkthrough<"first-view" | "evidence" | "diagram">(page, testInfo, {
    enabled: process.env.SECURENOW_FREE_WALKTHROUGH_CAPTURE === "1",
    journey: "CW-001",
    goal: "Find a public IP, explain what SecureNow can and cannot conclude about it, and find the supporting evidence. Identify what else can be taken away for the same snapshot.",
    entry: "A direct assessment link with a synthetic snapshot already selected.",
    stepsAsserted: [
      "Open the direct assessment with a preloaded synthetic snapshot and display its public IP.",
      "Open Technical justification and Evidence references and verify the documented reachability limitation and cited inventory row.",
      "View the full architecture diagram, verify the capture-gaps notice, and download matching Mermaid source for the same snapshot.",
    ],
  });
}

export function createSecureNowFreeRetryWalkthrough(page: Page, testInfo: TestInfo) {
  return createWalkthrough<"load-failed" | "recovered">(page, testInfo, {
    enabled: process.env.SECURENOW_FREE_RETRY_WALKTHROUGH_CAPTURE === "1",
    journey: "CW-001 load failure and retry",
    goal: "Recover a public IP assessment when the first load fails, without mistaking the failure for an empty inventory.",
    entry: "A direct assessment link with a preloaded synthetic snapshot that initially fails to load.",
    stepsAsserted: [
      "Open the preloaded assessment and verify a safe failure message with retry; no assessment results or bogus empty inventory.",
      "Retry and verify the same snapshot loads with summary, table, and no raw upstream diagnostic.",
    ],
  });
}

export function createSecureNowFreeEntryWalkthrough(
  page: Page, testInfo: TestInfo, scenario: "with-snapshot" | "without-snapshot",
) {
  return createWalkthrough<"entry" | "result">(page, testInfo, {
    enabled: process.env.SECURENOW_FREE_ENTRY_WALKTHROUGH_CAPTURE === "1",
    entryWithoutQuery: true,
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
  });
}

async function createWalkthrough<Step extends string>(page: Page, testInfo: TestInfo, options: {
  enabled: boolean;
  entryWithoutQuery?: boolean;
  journey: string;
  goal: string;
  entry: string;
  stepsAsserted: string[];
}) {
  if (!options.enabled) return undefined;

  let revision = process.env.GIT_SHA?.trim();
  if (!revision) {
    try {
      revision = execFileSync("git", ["rev-parse", "HEAD"], { encoding: "utf8" }).trim();
    } catch {
      revision = "unknown";
    }
  }

  const output = testInfo.outputPath("cognitive-walkthrough");
  const reviewer = path.join(output, "reviewer");
  const witness = path.join(output, "test-witness");
  const checkpoints: Array<{
    id: string;
    screenshot: string;
    viewportText: string;
    scrollY: number;
  }> = [];
  const stepNames: Step[] = [];
  const startedAt = new Date().toISOString();

  await fs.mkdir(reviewer, { recursive: true });

  return {
    async capture(name: Step) {
      const location = new URL(page.url());
      if (location.protocol !== "http:" || location.hostname !== "127.0.0.1" ||
          location.pathname !== "/security/public-ip-assessment" ||
          (options.entryWithoutQuery && location.search !== "")) {
        throw new Error("SecureNow walkthrough only captures its loopback synthetic assessment entry");
      }
      const id = "step-" + (checkpoints.length + 1);
      const screenshot = id + ".png";
      const viewportText = id + ".txt";
      await page.screenshot({ path: path.join(reviewer, screenshot), animations: "disabled" });
      const { text, scrollY } = await page.evaluate(() => {
        const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
        const range = document.createRange();
        const visible: string[] = [];

        const isVisible = (element: Element) => {
          const anyEl = element as unknown as { checkVisibility?: (options?: unknown) => boolean };
          if (typeof anyEl.checkVisibility === "function") {
            return anyEl.checkVisibility({ opacityProperty: true, visibilityProperty: true });
          }

          // Fallback for engines/runtimes where Element.checkVisibility() is not available.
          const el = element as HTMLElement;
          const style = window.getComputedStyle(el);
          if (style.display === "none") return false;
          if (style.visibility === "hidden" || style.visibility === "collapse") return false;
          if (style.opacity === "0") return false;
          // content-visibility can hide rendering while still being in the DOM (supported in Chromium).
          if ((style as unknown as { contentVisibility?: string }).contentVisibility === "hidden") return false;
          return true;
        };

        for (let node = walker.nextNode(); node !== null; node = walker.nextNode()) {
          const label = node.textContent?.trim();
          const parent = node.parentElement;
          if (!label || !parent || parent.closest("script,style,template,svg,[aria-hidden=true]") ||
              !isVisible(parent)) continue;
          range.selectNodeContents(node);
          if (Array.from(range.getClientRects()).some(rect =>
            rect.height > 0 && rect.width > 0 && rect.bottom > 0 && rect.right > 0 &&
            rect.top < window.innerHeight && rect.left < window.innerWidth,
          )) visible.push(label);
        }
        return { text: visible.join("\n"), scrollY: window.scrollY };
      });
      await fs.writeFile(path.join(reviewer, viewportText), text + "\n", "utf8");
      checkpoints.push({ id, screenshot, viewportText, scrollY });
      stepNames.push(name);
    },
    async finish() {
      const writeJson = (file: string, value: object) =>
        fs.writeFile(file, JSON.stringify(value, null, 2) + "\n", "utf8");
      await fs.mkdir(witness, { recursive: true });
      await writeJson(path.join(witness, "outcome.json"), {
        revision,
        test: testInfo.title,
        checkpoints: checkpoints.map(({ id }, index) => ({ id, name: stepNames[index] })),
        stepsAsserted: options.stepsAsserted,
      });
      await writeJson(path.join(reviewer, "manifest.json"), {
        schemaVersion: 1,
        journey: options.journey,
        revision,
        startedAt,
        testMode: "synthetic-mock",
        participant: "A first-time SecureNow Free evaluator familiar with Azure inventory, using the fixture Reader role.",
        goal: options.goal,
        entry: options.entry,
        excluded: ["Homepage discovery", "Sign-in or live preview grants", "Observed network reachability", "Human usability observation"],
        viewport: page.viewportSize(),
        checkpoints,
      });
    },
  };
}
