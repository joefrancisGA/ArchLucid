import { expect, type Page, type Response } from "@playwright/test";

import { SIMPLIFIED_PILOT_ADVANCED_CONFIG_OPEN_PARAM } from "@/lib/architecture/simplified-pilot-advanced-config-disclosure-url";
import { WIZARD_ADVANCED_SECTION_KEY_PARAM } from "@/lib/wizard/wizard-advanced-section-disclosure-url";
import { WIZARD_STEP_ADVANCED_OPEN_PARAM } from "@/lib/wizard/wizard-step-advanced-disclosure-url";

import {
  isArchitectureRequestCreateResponse,
  readCreatedRunIdFromArchitectureRequestCreate,
} from "./architecture-request-create-response";
import {
  liveE2eArchitectureDescription, uniquePrivateBetaSystemName,
} from "./live-api-client";
import { formatSimplifiedPilotWizardMountFailure } from "./simplified-pilot-wizard-mount-failure";
import { clickThroughBlockingOverlays } from "./dismiss-blocking-modal-overlays";
import {
  ensureFirstSessionPurposeChooserClosed,
  waitAndDismissFirstSessionPurposeChooser,
} from "./live-seat-scope-assertions";
import { expandWizardBaselineZipEvidence } from "./wizard-baseline-zip-evidence";

/**
 * Working desks redirect `/architecture/reviews/new` when `path` is absent (DA-09).
 * Keep `path=detailed` so `baseline=1` can mount SimplifiedPilotWizard instead of Create architecture.
 */
export const PRIVATE_BETA_SIMPLIFIED_PILOT_WIZARD_HREF =
  "/architecture/reviews/new?path=detailed&baseline=1";

export type PilotEvidenceZip = { name: string; mimeType: string; buffer: Buffer };
type PilotWizardDocument = { name: string; contentType: string; content: string };

/**
 * Submits the baseline simplified pilot wizard (`?baseline=1`) and returns the created run id.
 * With a ZIP, require its upload receipt to be carried in the subsequent create request.
 * An inline document is entered in the actual wizard before the review is created.
 * A caller asserting a downstream export can supply its own unique review name.
 */
export async function submitPrivateBetaSimplifiedPilotWizard(
  page: Page,
  evidenceZip?: PilotEvidenceZip,
  document?: PilotWizardDocument,
  options: { reviewName?: string } = {},
): Promise<string> {
  const documentsDisclosure = new URLSearchParams({
    [SIMPLIFIED_PILOT_ADVANCED_CONFIG_OPEN_PARAM]: "1",
    [WIZARD_STEP_ADVANCED_OPEN_PARAM]: "1",
    [WIZARD_ADVANCED_SECTION_KEY_PARAM]: "documents",
  });
  const href = document
    ? `${PRIVATE_BETA_SIMPLIFIED_PILOT_WIZARD_HREF}&${documentsDisclosure}`
    : PRIVATE_BETA_SIMPLIFIED_PILOT_WIZARD_HREF;
  await page.goto(href, { waitUntil: "domcontentloaded" });
  await waitAndDismissFirstSessionPurposeChooser(page);

  try {
    await expect(page.getByTestId("simplified-pilot-wizard")).toBeVisible({ timeout: 60_000 });
  } catch (error: unknown) {
    const visibleShells = [
      (await page.getByTestId("reviews-new-working-redirect").isVisible().catch(() => false))
        ? "reviews-new-working-redirect"
        : null,
      (await page.getByTestId("reviews-new-path-switcher").isVisible().catch(() => false))
        ? "reviews-new-path-switcher"
        : null,
      (await page.getByTestId("simplified-pilot-progress").isVisible().catch(() => false))
        ? "simplified-pilot-progress"
        : null,
      (await page.getByText(/Something went wrong/i).isVisible().catch(() => false))
        ? "generic-error-shell"
        : null,
    ].filter((marker): marker is string => marker !== null);
    const stepOneRendered = await page
      .getByTestId("simplified-pilot-progress")
      .getByText(/step 1 of 4/i)
      .isVisible()
      .catch(() => false);
    throw new Error(
      formatSimplifiedPilotWizardMountFailure({
        pageUrl: page.url(),
        visibleShells,
        stepOneRendered,
      }),
      { cause: error },
    );
  }

  await expect(page.getByTestId("simplified-pilot-progress")).toContainText(/step 1 of 4/i, {
    timeout: 30_000,
  });

  const forward = page.getByRole("button", { name: /^(Continue|Next)$/ });

  await expect(page.getByRole("textbox", { name: "System Name" })).toBeVisible({ timeout: 30_000 });

  const systemName = page.getByRole("textbox", { name: "System Name" });

  // Baseline wizard prefills CustomerWebApp. Earlier private-beta cases in the same SQL catalog
  // already commit that name, and a timed-out first attempt still occupies it, so Playwright
  // retry 409s with "A review named 'CustomerWebApp' already exists" unless this create is unique.
  const uniqueName = options.reviewName ?? uniquePrivateBetaSystemName("PrivateBetaInvitee");

  const description = page.getByRole("textbox", { name: "Description" });
  const descriptionText = (await description.inputValue()).trim();

  if (descriptionText.length < 10) {
    await description.fill(
      liveE2eArchitectureDescription("Private beta invitee UI wizard first meaningful action."),
    );
  }

  await ensureSimplifiedPilotEnvironmentSelected(page);
  await ensureFirstSessionPurposeChooserClosed(page, 60_000);
  if (document) {
    await addWizardDocument(page, document);
  }
  // Fill after the app is interactive and disclosures have settled. An earlier edit
  // can be replaced by the hydrated wizard's default preset.
  await systemName.fill(uniqueName);
  await expect(systemName).toHaveValue(uniqueName);
  await clickThroughBlockingOverlays(page, forward);

  await expect(page.getByTestId("simplified-pilot-progress")).toContainText(/step 2 of 4/i, {
    timeout: 30_000,
  });

  if (evidenceZip !== undefined) {
    await expandWizardBaselineZipEvidence(page);
    await page.getByTestId("wizard-baseline-zip-field-input").setInputFiles(evidenceZip);
    await expect(page.getByTestId("wizard-azure-zip-ready")).toBeVisible({ timeout: 30_000 });
    await expect(page.getByTestId("wizard-azure-zip-error")).toHaveCount(0);
  }

  await ensureFirstSessionPurposeChooserClosed(page, 60_000);
  await clickThroughBlockingOverlays(page, forward);

  await expect(page.getByTestId("wizard-baseline-metrics-step")).toBeVisible({ timeout: 30_000 });
  await page.getByTestId("wizard-baseline-review-cycle-hours").fill("40");

  await ensureFirstSessionPurposeChooserClosed(page, 60_000);
  await clickThroughBlockingOverlays(page, forward);

  await expect(page.getByRole("button", { name: "Start an architecture review" })).toBeVisible({
    timeout: 60_000,
  });

  const startReview = page.getByRole("button", { name: "Start an architecture review" });
  const [createResp, uploadResp] = await Promise.all([
    page.waitForResponse(
      (response) => isArchitectureRequestCreateResponse(toCreateResponseArgs(response)),
      { timeout: liveE2ePrivateBetaWizardCreateTimeoutMs() },
    ),
    evidenceZip === undefined
      ? Promise.resolve(null)
      : page.waitForResponse(isAzureEvidenceUpload, { timeout: 120_000 }),
    startReview.click(),
  ]);
  const bodyText = await createResp.text();

  expect(
    createResp.ok(),
    `POST /architecture/request failed with HTTP ${String(createResp.status())}`,
  ).toBeTruthy();

  const posted = createResp.request().postDataJSON() as {
    systemName?: string;
    documents?: PilotWizardDocument[];
    expectedAzureEvidencePackageId?: string;
  };
  expect(posted.systemName === uniqueName, "the wizard submitted the edited review name").toBe(true);
  if (document) {
    expect(posted.documents, "the wizard submitted the asserted topology with the review").toContainEqual(document);
  }

  // Async create admits with 202 + Location while LegacyRunStatus stays Created, so
  // GET /v1/operations/run:{id} stays Pending. Polling for Succeeded times out after a
  // successful pipeline (run 38402768097). Callers wait on the reviews list instead.
  const runId = readCreatedRunIdFromArchitectureRequestCreate({
    status: createResp.status(),
    bodyText,
    location: createResp.headers()["location"],
  });

  if (uploadResp !== null) {
    expect(uploadResp.status(), "inventory package accepted before create").toBe(202);
    expect(new URL(uploadResp.url()).searchParams.has("runId"), "upload precedes allocation of the review").toBe(false);
    const receipt = await uploadResp.json() as { packageId?: string };
    expect(receipt.packageId, "the upload returns a package receipt").toMatch(/^[a-f0-9-]{36}$/i);
    expect(posted.expectedAzureEvidencePackageId, "create requires the exact uploaded package")
      .toBe(receipt.packageId);
  }

  return runId;
}

function isAzureEvidenceUpload(response: Response): boolean {
  const url = new URL(response.url());
  return response.request().method() === "POST"
    && url.pathname === "/api/proxy/v1/azure-extractor/upload";
}

async function addWizardDocument(page: Page, document: PilotWizardDocument): Promise<void> {
  const wizard = page.getByTestId("simplified-pilot-wizard");
  const add = wizard.getByRole("button", { name: "Add document", exact: true });
  await expect(add).toBeVisible();
  const index = await wizard.locator("input[id^='doc-name-']").count();
  await clickThroughBlockingOverlays(page, add);
  await wizard.locator(`#doc-name-${index}`).fill(document.name);
  await wizard.locator(`#doc-ct-${index}`).fill(document.contentType);
  await wizard.locator(`#doc-body-${index}`).fill(document.content);
}

/** Step 0 requires a lifecycle environment; Radix Select is not filled by `fill()` on System Name. */
async function ensureSimplifiedPilotEnvironmentSelected(page: Page): Promise<void> {
  const trigger = page.locator("#wizard-environment");

  if (!(await trigger.isVisible().catch(() => false))) {
    return;
  }

  const current = ((await trigger.textContent()) ?? "").trim();

  if (current.length > 0 && !/select environment/i.test(current)) {
    return;
  }

  await trigger.click();
  await page.getByRole("option", { name: "Production" }).click();
}

function toCreateResponseArgs(response: Response): {
  url: string;
  method: string;
} {
  return {
    url: response.url(),
    method: response.request().method(),
  };
}

function liveE2ePrivateBetaWizardCreateTimeoutMs(): number {
  // Async create is stub + enqueue (202). The previous 540s CI budget waited for a JSON
  // sync body that Real-mode wizard create never sends.
  return process.env.CI ? 120_000 : 180_000;
}
