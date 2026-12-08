import { readFile } from "node:fs/promises";
import { expect, test } from "@playwright/test";

import {
  FND115_CASE_ID,
  FND115_FINDING_ID,
  FND115_IMPACTS_PATH,
  FND115_RUN_ID,
  registerFnd115ContradictionMockRoutes,
} from "./fixtures/fnd115-contradiction-review";

const caseEndpoint = `/api/proxy/v1/runs/${FND115_RUN_ID}/findings/${FND115_FINDING_ID}/evidence-contradiction/engineering-case-link`;

test.describe("FND-115 scoped evidence contradiction workbench @fnd115-contradiction-review", () => {
  for (const { scenario, role, matched } of [
    { scenario: "matched admin", role: "Admin", matched: true },
    { scenario: "admin without a retained match", role: "Admin", matched: false },
    { scenario: "operator", role: "Operator", matched: true },
  ] as const) {
    test(`${scenario} downloads both citations, while only an authorized match gets the case link`, async ({ page }) => {
      test.setTimeout(120_000);
      let caseReads = 0;
      await registerFnd115ContradictionMockRoutes(page);
      await page.route((url) => url.pathname === "/api/proxy/api/auth/me", (route) => route.fulfill({
        json: { name: "FND-115 reviewer", claims: [{ type: "roles", value: role }], hasCommittedArchitectureReview: true },
      }));
      await page.route((url) => url.pathname === caseEndpoint, async (route) => {
        expect(route.request().method()).toBe("GET");
        caseReads += 1;
        await route.fulfill({
          json: matched
            ? { reviewCaseId: FND115_CASE_ID, engineeringImpactsPath: FND115_IMPACTS_PATH }
            : { reviewCaseId: null, engineeringImpactsPath: null },
        });
      });

      const principal = page.waitForResponse((response) => new URL(response.url()).pathname === "/api/proxy/api/auth/me");
      const caseResponse = role === "Admin"
        ? page.waitForResponse((response) => new URL(response.url()).pathname === caseEndpoint)
        : null;
      await page.goto(`/architecture/reviews/${FND115_RUN_ID}?reviewTab=overview`);
      await principal;
      const disclosure = page.getByTestId("run-detail-coverage-curation-disclosure");
      if (await disclosure.getAttribute("open") === null) {
        await disclosure.getByText("Finding coverage and curation", { exact: true }).click();
      }
      const row = disclosure.getByTestId(`coverage-checklist-item-${FND115_FINDING_ID}`);
      await expect(row.getByRole("list", { name: "Competing observations" })).toContainText("inventory-receipt-a");
      await expect(row.getByRole("list", { name: "Competing observations" })).toContainText("control-plane-receipt-b");
      if (caseResponse !== null) await (await caseResponse).finished();

      const link = row.getByRole("link", { name: "Open engineering case impacts" });
      if (role === "Admin" && matched) {
        await expect(link).toHaveAttribute("href", `/api/proxy${FND115_IMPACTS_PATH}`);
      } else {
        await expect(link).toHaveCount(0);
      }

      const downloadEvent = page.waitForEvent("download");
      await row.getByRole("button", { name: "Download unresolved evidence report" }).click();
      const download = await downloadEvent;
      expect(download.suggestedFilename()).toBe("unresolved-evidence-conflict.txt");
      const report = await readFile(await download.path(), "utf8");
      expect(report).toContain("Recorded as true | Source inventory-capture | Evidence reference inventory-receipt-a | Provenance ObservedFact");
      expect(report).toContain("Recorded as false | Source control-plane-read | Evidence reference control-plane-receipt-b | Provenance ObservedFact");
      expect(report).toContain("Neither exposure nor absence of exposure is established.");
      expect(report).toContain("A reviewer decision is human judgment, not deterministic proof.");
      expect(report).not.toContain(FND115_CASE_ID);
      if (!matched || role !== "Admin") await expect(link).toHaveCount(0);
      if (role === "Operator") expect(caseReads).toBe(0);
    });
  }
});
