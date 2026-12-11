import { execFileSync } from "node:child_process";
import fs from "node:fs/promises";
import path from "node:path";
import type { Page, TestInfo } from "@playwright/test";

export type CognitiveWalkthroughCaptureOptions<Step extends string> = {
  readonly enabled: boolean;
  readonly journey: string;
  readonly goal: string;
  readonly entry: string;
  readonly stepsAsserted: readonly string[];
  readonly participant: string;
  readonly excluded: readonly string[];
  readonly assertCaptureLocation?: (location: URL) => void;
};

export async function createCognitiveWalkthroughCapture<Step extends string>(
  page: Page,
  testInfo: TestInfo,
  options: CognitiveWalkthroughCaptureOptions<Step>,
) {
  if (!options.enabled) {
    return undefined;
  }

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

  const assertLoopback = (location: URL) => {
    if (location.protocol !== "http:" || location.hostname !== "127.0.0.1") {
      throw new Error("Cognitive walkthrough capture only supports loopback http fixtures");
    }
  };

  return {
    async capture(name: Step) {
      const location = new URL(page.url());
      assertLoopback(location);
      options.assertCaptureLocation?.(location);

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

          const el = element as HTMLElement;
          const style = window.getComputedStyle(el);

          if (style.display === "none") {
            return false;
          }

          if (style.visibility === "hidden" || style.visibility === "collapse") {
            return false;
          }

          if (style.opacity === "0") {
            return false;
          }

          if ((style as unknown as { contentVisibility?: string }).contentVisibility === "hidden") {
            return false;
          }

          return true;
        };

        for (let node = walker.nextNode(); node !== null; node = walker.nextNode()) {
          const label = node.textContent?.trim();
          const parent = node.parentElement;

          if (!label || !parent || parent.closest("script,style,template,svg,[aria-hidden=true]") ||
              !isVisible(parent)) {
            continue;
          }

          range.selectNodeContents(node);

          if (Array.from(range.getClientRects()).some((rect) =>
            rect.height > 0 && rect.width > 0 && rect.bottom > 0 && rect.right > 0 &&
            rect.top < window.innerHeight && rect.left < window.innerWidth,
          )) {
            visible.push(label);
          }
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
        participant: options.participant,
        goal: options.goal,
        entry: options.entry,
        excluded: options.excluded,
        viewport: page.viewportSize(),
        checkpoints,
      });
    },
  };
}