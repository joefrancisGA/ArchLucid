import { readFile } from "node:fs/promises";
import { expect, test } from "@playwright/test";

import { FIXTURE_RUN_ID } from "./fixtures/ids";

const snapshotId = "22222222-2222-2222-2222-222222222222";
const target = { id: "graph:orders", label: "Orders", kind: "BusinessService" };

test.describe("operational dependency coverage workbenches", () => {
  for (const workbench of [
    {
      title: "Architecture review",
      href: `/architecture/reviews/${FIXTURE_RUN_ID}`,
      endpoint: `/v1/runs/${FIXTURE_RUN_ID}/operational-dependency-coverage`,
      pin: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
      source: "ArchitectureGraph",
    },
    {
      title: "SecureNow drift",
      href: `/governance/infrastructure/drift?snapshotId=${snapshotId}`,
      endpoint: `/v1/infra-evidence/snapshots/${snapshotId}/operational-dependency-coverage`,
      pin: snapshotId,
      source: "AzureInventory",
    },
  ]) {
    test(`${workbench.title} preserves status and evidence in the diagram and download`, async ({ page }) => {
      test.setTimeout(120_000);

      const recordId = "fnd118-private-endpoint-record";
      const markdown = `# Operational dependency coverage\nDNS: unknown. Scoped absence: not established.\nEvidence: ${workbench.pin} / ${recordId}\n`;
      if (workbench.source === "AzureInventory") {
        await page.route((url) => url.pathname.endsWith("/api/proxy/v1/infra-evidence/snapshots"), (route) => route.fulfill({
          json: {
            items: [{ snapshotId, subscriptionName: "FND118", capturedUtc: "2026-11-25T00:00:00Z", resourceCount: 2 }],
            totalCount: 1, page: 1, pageSize: 50, hasMore: false,
          },
        }));
      }

      await page.route((url) => url.pathname.endsWith(workbench.endpoint), async (route) => {
        const query = new URL(route.request().url()).searchParams;
        if (!query.has("serviceId")) {
          await route.fulfill({ json: { targets: [target], targetsTruncated: false } });
          return;
        }
        expect(query.get("serviceId")).toBe(target.id);
        expect(query.get("environment")).toBe("production");
        expect(query.get("fromUtc")).toMatch(/^2026-11-24T00:00:00/);
        expect(query.get("toUtc")).toMatch(/^2026-11-27T23:59:59/);
        await route.fulfill({
          json: {
            targets: [target], targetsTruncated: false,
            assessment: {
              schemaVersion: 1, serviceId: target.id, serviceLabel: target.label, environment: "production",
              fromUtc: "2026-11-24T00:00:00Z", toUtc: "2026-11-27T23:59:59Z",
              classes: [{
                dependencyClass: "DnsConfiguration", status: "unknown", canAssertScopedAbsence: false,
                reasons: ["no-relationship-was-observed-not-proof-of-absence"],
                readOnlyVerification: "Read the resolver configuration.", checks: [],
              }],
              sources: [{ source: workbench.source, snapshotId: workbench.pin, version: "1", recordedUtc: "2026-11-25T00:00:00Z" }],
              relationships: [{
                dependentId: target.id, dependentLabel: "Orders", dependencyId: "endpoint", dependencyLabel: "Private endpoint",
                dependencyClass: "PrivateEndpointTarget", status: "verified", reason: "recorded-observation-not-class-completeness",
                evidence: { snapshotId: workbench.pin, recordId, nativeRelationship: "privateEndpointTarget", provenance: "ObservedFact" },
              }],
              relationshipsTruncated: false,
              diagramMermaid: 'flowchart TD\n  n0["Orders"] -. coverage .-> n1["DNS: unknown"]',
              reportMarkdown: markdown,
            },
          },
        });
      });

      await page.goto(workbench.href);
      const panel = page.getByRole("region", { name: "Operational dependency coverage" });
      await panel.getByRole("button", { name: "Load dependency coverage" }).click({ timeout: 60_000 });
      await panel.getByLabel("Service or component").selectOption(target.id);
      await panel.getByLabel("Environment").fill("production");
      await panel.getByLabel("From date (UTC)").fill("2026-11-24");
      await panel.getByLabel("Through date (UTC)").fill("2026-11-27");
      await panel.getByRole("button", { name: "Assess coverage" }).click();
      await expect(panel.getByText("Unknown", { exact: true })).toBeVisible();
      await panel.locator("summary").filter({ hasText: /DNS.*Unknown/ }).click();
      await expect(panel.getByText("Read the resolver configuration.")).toBeVisible();
      await panel.getByText("Recorded relationships and source evidence").click();
      await panel.getByText(/Orders → Private endpoint/).click();
      await expect(panel.getByText(`Snapshot ${workbench.pin} · record ${recordId}`)).toBeVisible();
      await panel.getByRole("button", { name: "Show dependency diagram" }).click();
      await expect(panel.getByText("DNS: unknown", { exact: true })).toBeVisible();

      const downloaded = page.waitForEvent("download");
      await panel.getByRole("button", { name: "Download coverage report" }).click();
      const report = await downloaded;
      expect(report.suggestedFilename()).toBe("operational-dependency-coverage.md");
      expect(await readFile(await report.path(), "utf8")).toBe(markdown);
    });
  }
});
