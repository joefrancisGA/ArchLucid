import AxeBuilder from "@axe-core/playwright";
import type { Result } from "axe-core";
import { expect, test } from "@playwright/test";

import { PRODUCT_LINE_COOKIE } from "@/lib/product-line/product-line-storage";

/**
 * WCAG 2.1 Level A + AA rules (includes 2.0 A/AA where tagged in axe-rule-metadata).
 */
const wcag21LevelAaTags = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"] as const;

/**
 * Operator routes exercised under mock API + demo static fallback (see `playwright.mock.config.ts`).
 * There is no `/settings` index; workspace settings represent the primary settings hub.
 */
const operatorAccessibilityRoutes = [
  { path: "/", label: "operator home" },
  { path: "/runs", label: "runs" },
  { path: "/compare", label: "compare" },
  { path: "/settings/tenant", label: "workspace settings" },
] as const;

function summarizeViolations(violations: Result[]): string {

  return violations
    .map((v: Result) => {
      const nodeSummary = v.nodes.slice(0, 3).map((n: { html: string }) => n.html).join("; ");

      return `${v.id} (${v.impact ?? "unknown"}): ${v.help} — instances: ${v.nodes.length}; sample HTML: ${nodeSummary}`;
    })
    .join("\n---\n");
}

test.describe("Accessibility (axe-core, WCAG 2.1 A + AA)", () => {

  for (const route of operatorAccessibilityRoutes) {

    test(`${route.label} (${route.path})`, async ({ page }, testInfo) => {
      await page.goto(route.path, { waitUntil: "load" });

      const results = await new AxeBuilder({ page })
        .withTags([...wcag21LevelAaTags])
        .analyze();

      const violations = results.violations;

      if (violations.length > 0) {

        await testInfo.attach(`${route.label}-axe-violations.json`, {
          body: JSON.stringify(violations, undefined, 2),
          contentType: "application/json",
        });

        await testInfo.attach(`${route.label}-axe-report.txt`, {
          body: summarizeViolations(violations),
          contentType: "text/plain",
        });
      }

      expect(
        violations,
        `WCAG 2.1 A/AA axe violations on ${route.path}:\n${summarizeViolations(violations)}`,
      ).toEqual([]);
    });
  }

  test("SecureNow operator home (/) @securenow-home-a11y", async ({ page, baseURL }, testInfo) => {
    await page.context().addCookies([
      { name: PRODUCT_LINE_COOKIE, value: "security", url: baseURL! },
    ]);
    await page.addInitScript(() => {
      localStorage.setItem("hasSeenOnboarding", "true");
      localStorage.setItem("archlucid-onboarding-tour-completed", "1");
    });

    await page.goto("/", { waitUntil: "load" });
    await page.getByTestId("securenow-home-work-summary").waitFor({ state: "visible", timeout: 60_000 });

    const results = await new AxeBuilder({ page })
      .withTags([...wcag21LevelAaTags])
      .analyze();

    const violations = results.violations;

    if (violations.length > 0) {
      await testInfo.attach("securenow-home-axe-violations.json", {
        body: JSON.stringify(violations, undefined, 2),
        contentType: "application/json",
      });

      await testInfo.attach("securenow-home-axe-report.txt", {
        body: summarizeViolations(violations),
        contentType: "text/plain",
      });
    }

    expect(
      violations,
      `WCAG 2.1 A/AA axe violations on SecureNow home:\n${summarizeViolations(violations)}`,
    ).toEqual([]);
  });

  test("SecureNow compliance notes @securenow-compliance-notes-a11y", async ({ page, baseURL }, testInfo) => {
    await page.context().addCookies([
      { name: PRODUCT_LINE_COOKIE, value: "security", url: baseURL! },
    ]);
    await page.addInitScript(() => {
      localStorage.setItem("hasSeenOnboarding", "true");
      localStorage.setItem("archlucid-onboarding-tour-completed", "1");
    });

    await page.goto("/administration/securenow-compliance-notes", { waitUntil: "load" });
    await page.getByTestId("securenow-compliance-notes-page").waitFor({ state: "visible", timeout: 60_000 });

    const results = await new AxeBuilder({ page })
      .withTags([...wcag21LevelAaTags])
      .analyze();

    const violations = results.violations;

    if (violations.length > 0) {
      await testInfo.attach("securenow-compliance-notes-axe-violations.json", {
        body: JSON.stringify(violations, undefined, 2),
        contentType: "application/json",
      });

      await testInfo.attach("securenow-compliance-notes-axe-report.txt", {
        body: summarizeViolations(violations),
        contentType: "text/plain",
      });
    }

    expect(
      violations,
      `WCAG 2.1 A/AA axe violations on SecureNow compliance notes:\n${summarizeViolations(violations)}`,
    ).toEqual([]);
  });

  test("SecureNow first hour @securenow-first-hour-a11y", async ({ page, baseURL }, testInfo) => {
    await page.context().addCookies([
      { name: PRODUCT_LINE_COOKIE, value: "security", url: baseURL! },
    ]);
    await page.addInitScript(() => {
      localStorage.setItem("hasSeenOnboarding", "true");
      localStorage.setItem("archlucid-onboarding-tour-completed", "1");
    });

    await page.goto("/administration/securenow-first-hour", { waitUntil: "load" });
    await page.getByTestId("securenow-first-useful-answer").waitFor({ state: "visible", timeout: 60_000 });

    const results = await new AxeBuilder({ page })
      .withTags([...wcag21LevelAaTags])
      .analyze();

    const violations = results.violations;

    if (violations.length > 0) {
      await testInfo.attach("securenow-first-hour-axe-violations.json", {
        body: JSON.stringify(violations, undefined, 2),
        contentType: "application/json",
      });

      await testInfo.attach("securenow-first-hour-axe-report.txt", {
        body: summarizeViolations(violations),
        contentType: "text/plain",
      });
    }

    expect(
      violations,
      `WCAG 2.1 A/AA axe violations on SecureNow first hour:\n${summarizeViolations(violations)}`,
    ).toEqual([]);
  });

  test("SecureNow self-service @securenow-self-service-a11y", async ({ page, baseURL }, testInfo) => {
    await page.context().addCookies([
      { name: PRODUCT_LINE_COOKIE, value: "security", url: baseURL! },
    ]);
    await page.addInitScript(() => {
      localStorage.setItem("hasSeenOnboarding", "true");
      localStorage.setItem("archlucid-onboarding-tour-completed", "1");
    });

    await page.goto("/administration/securenow-self-service", { waitUntil: "load" });
    await page.getByTestId("securenow-self-service-page").waitFor({ state: "visible", timeout: 60_000 });

    const results = await new AxeBuilder({ page })
      .withTags([...wcag21LevelAaTags])
      .analyze();

    const violations = results.violations;

    if (violations.length > 0) {
      await testInfo.attach("securenow-self-service-axe-violations.json", {
        body: JSON.stringify(violations, undefined, 2),
        contentType: "application/json",
      });

      await testInfo.attach("securenow-self-service-axe-report.txt", {
        body: summarizeViolations(violations),
        contentType: "text/plain",
      });
    }

    expect(
      violations,
      `WCAG 2.1 A/AA axe violations on SecureNow self-service:\n${summarizeViolations(violations)}`,
    ).toEqual([]);
  });


  test("SecureNow pilot decision @securenow-pilot-decision-a11y", async ({ page, baseURL }, testInfo) => {
    await page.context().addCookies([
      { name: PRODUCT_LINE_COOKIE, value: "security", url: baseURL! },
    ]);
    await page.addInitScript(() => {
      localStorage.setItem("hasSeenOnboarding", "true");
      localStorage.setItem("archlucid-onboarding-tour-completed", "1");
    });

    await page.goto("/administration/securenow-pilot-decision", { waitUntil: "load" });
    await page.getByTestId("securenow-pilot-decision-page").waitFor({ state: "visible", timeout: 60_000 });

    const results = await new AxeBuilder({ page })
      .withTags([...wcag21LevelAaTags])
      .analyze();

    const violations = results.violations;

    if (violations.length > 0) {
      await testInfo.attach("securenow-pilot-decision-axe-violations.json", {
        body: JSON.stringify(violations, undefined, 2),
        contentType: "application/json",
      });

      await testInfo.attach("securenow-pilot-decision-axe-report.txt", {
        body: summarizeViolations(violations),
        contentType: "text/plain",
      });
    }

    expect(
      violations,
      `WCAG 2.1 A/AA axe violations on SecureNow pilot decision:\n${summarizeViolations(violations)}`,
    ).toEqual([]);
  });
});
