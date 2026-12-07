import { expect, type Page } from "@playwright/test";

import { SECURENOW_REMEDIATION_FACTORY_PATH } from "@/lib/governance/governance-route-paths";
import { PRODUCT_LINE_COOKIE } from "@/lib/product-line/product-line-storage";

import { waitForLiveOperatorPageHydration } from "./live-page-readiness";
import { resolveNextDistDirName } from "./next-dist-dir";
import { registerOperatorJourneyApiRoutes } from "./register-operator-api-routes";

/** SecureNow standalone Next build (security product at build time), not Architecture + cookie. */
export const SECURENOW_MOCK_E2E_STANDALONE_DIST_DIR = ".next-security" as const;

/** Playwright `webServer.env` for SecureNow mock configs — keep build and `node server.js` on one dist tree. */
export function secureNowMockE2eWebServerEnv(
  overrides: NodeJS.ProcessEnv = process.env,
): Record<string, string> {
  const distDir = resolveNextDistDirName({
    ...overrides,
    NEXT_DIST_DIR: overrides.NEXT_DIST_DIR ?? SECURENOW_MOCK_E2E_STANDALONE_DIST_DIR,
  });

  return {
    NEXT_PUBLIC_ARCHLUCID_PRODUCT: "security",
    NEXT_DIST_DIR: distDir,
  };
}

/**
 * Coupled ArchLucid UI: Architecture build with product-line cookie set to SecureNow.
 * Standalone SecureNow Next omits the cookie; build env `security` selects the shell.
 */
export function isSecureNowCoupledArchLucidMockE2e(env: NodeJS.ProcessEnv = process.env): boolean {
  return env.MOCK_E2E_SECURENOW_COUPLED === "1";
}

export async function suppressOnboardingForMockE2e(page: Page): Promise<void> {
  await page.addInitScript(() => {
    localStorage.setItem("hasSeenOnboarding", "true");
    localStorage.setItem("archlucid-onboarding-tour-completed", "1");
  });
}

export async function prepareSecureNowMockOperatorPage(page: Page, baseURL: string): Promise<void> {
  await suppressOnboardingForMockE2e(page);

  if (isSecureNowCoupledArchLucidMockE2e()) {
    await page.context().addCookies([
      { name: PRODUCT_LINE_COOKIE, value: "security", url: baseURL },
    ]);
  }
}

/** Registers shared operator mock routes and waits for the deferred shell to hydrate. */
export async function prepareSecureNowMockOperatorShellForNavigation(page: Page): Promise<void> {
  await registerOperatorJourneyApiRoutes(page, {});
}

export async function waitForSecureNowMockOperatorShellReady(
  page: Page,
  options?: { timeoutMs?: number },
): Promise<void> {
  const timeoutMs = options?.timeoutMs ?? 90_000;

  await waitForLiveOperatorPageHydration(page, { timeoutMs });
  await expect(page.getByTestId("operator-shell-deferred-loading")).toHaveCount(0, { timeout: timeoutMs });
  await expect(page.getByTestId("operator-shell-access-gate-loading")).toHaveCount(0, { timeout: timeoutMs });
}

export function secureNowRemediationFactoryPathInspectHref(
  pathId: string,
  options?: { readonly runId?: string },
): string {
  const params = new URLSearchParams({ pathId });

  const runId = options?.runId?.trim() ?? "";

  if (runId.length > 0) {
    params.set("runId", runId);
  }

  return `${SECURENOW_REMEDIATION_FACTORY_PATH}?${params.toString()}`;
}