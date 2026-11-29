import { describe, expect, it } from "vitest";

import { SECURENOW_SELF_SERVICE_GUARDRAIL } from "@/lib/product-line/securenow-self-service-copy";
import { SECURENOW_INVESTIGATION_EFFORT_GUARDRAIL } from "@/lib/product-line/securenow-investigation-effort-copy";
import { SECURENOW_COMPLIANCE_NOTES_GUARDRAIL } from "@/lib/product-line/securenow-compliance-notes-copy";
import { SECURENOW_PILOT_DISPOSITION_TENANT_AUDIT_SAVED_LINE } from "@/lib/product-line/securenow-pilot-disposition-storage";
import { ARCHLUCID_SEALED_REVIEW_NEW_REVIEW_INTAKE_LINE } from "@/lib/product-line/archlucid-sealed-review-buyer-path-copy";

describe("score lift round162 light-desk batch honesty", () => {
  it("keeps self-service, investigation, compliance, sponsor audit, and compare buyer-path guardrails", () => {
    expect(SECURENOW_SELF_SERVICE_GUARDRAIL).toMatch(/support SLA|NO_GO/i);
    expect(SECURENOW_INVESTIGATION_EFFORT_GUARDRAIL).toMatch(/savings claim/i);
    expect(SECURENOW_COMPLIANCE_NOTES_GUARDRAIL).toMatch(/CPA|SOC 2|pen test/i);
    expect(SECURENOW_PILOT_DISPOSITION_TENANT_AUDIT_SAVED_LINE).toMatch(/tenant audit/i);
    expect(ARCHLUCID_SEALED_REVIEW_NEW_REVIEW_INTAKE_LINE).toMatch(/tenant review/i);
  });
});