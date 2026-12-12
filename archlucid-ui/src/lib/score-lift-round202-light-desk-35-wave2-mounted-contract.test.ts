import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round202 light desk wave2 mounted contract", () => {
  it("mounts AWS and GCP partial capture strips on SecureNow cloud connection detail", () => {
    const aws = readUiSource(
      "app/(operator)/integrations/cloud-connections/_sections/AwsCloudConnectionDetailClient.tsx",
    );
    const gcp = readUiSource(
      "app/(operator)/integrations/cloud-connections/_sections/GcpCloudConnectionDetailClient.tsx",
    );
    expect(aws).toContain("SecureNowAwsCloudConnectionsPartialCaptureStrip");
    expect(gcp).toContain("SecureNowGcpCloudConnectionsPartialCaptureStrip");
  });

  it("mounts first-hour collection agent next step and needs-attention no-snapshot honesty", () => {
    const firstHour = readUiSource("app/(operator)/administration/securenow-first-hour/SecureNowFirstHourPageView.tsx");
    expect(firstHour).toContain("SecureNowFirstHourCollectionAgentNextStep");
    const needsAttention = readUiSource(
      "app/(operator)/governance/needs-attention/_sections/NeedsAttentionInboxAllClearPartialHonesty.tsx",
    );
    expect(needsAttention).toContain("needs-attention-inbox-all-clear-no-snapshot-scope");
  });
});