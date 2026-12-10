import { afterEach, beforeEach, describe, expect, it } from "vitest";

import {
  AUDIT_EVIDENCE_LOOKUP_IDENTIFIER_DRAFT_STORAGE_KEY,
  clearAuditEvidenceLookupIdentifierDraft,
  fieldsFromDraft,
  parseAuditEvidenceLookupIdentifierDraft,
  persistAuditEvidenceLookupIdentifierDraft,
  readAuditEvidenceLookupIdentifierDraft,
} from "@/lib/governance/audit-evidence-lookup-identifier-draft";

describe("audit-evidence-lookup-identifier-draft", () => {
  beforeEach(() => {
    clearAuditEvidenceLookupIdentifierDraft();
  });

  afterEach(() => {
    clearAuditEvidenceLookupIdentifierDraft();
  });

  it("round-trips v1 identifier draft through localStorage", () => {
    persistAuditEvidenceLookupIdentifierDraft({
      assessmentId: "a",
      snapshotId: "s",
      controlId: "c",
    });

    const draft = readAuditEvidenceLookupIdentifierDraft();

    expect(draft?.schemaVersion).toBe(1);
    expect(draft?.assessmentId).toBe("a");
    expect(draft?.snapshotId).toBe("s");
    expect(draft?.controlId).toBe("c");
  });

  it("returns null for corrupted JSON and clears persisted draft", () => {
    window.localStorage.setItem("archlucid.auditEvidenceLookupIdentifiers.v1", "{bad-json");

    expect(readAuditEvidenceLookupIdentifierDraft()).toBeNull();

    clearAuditEvidenceLookupIdentifierDraft();

    expect(window.localStorage.getItem("archlucid.auditEvidenceLookupIdentifiers.v1")).toBeNull();
    expect(readAuditEvidenceLookupIdentifierDraft()).toBeNull();
    expect(fieldsFromDraft(null).assessmentId).toBe("");
    expect(fieldsFromDraft(null).controlId).toBe("");
  });

  it("rejects unknown schema versions", () => {
    expect(
      parseAuditEvidenceLookupIdentifierDraft(
        JSON.stringify({ schemaVersion: 2, assessmentId: "a", snapshotId: "s", controlId: "c" }),
      ),
    ).toBeNull();
    expect(parseAuditEvidenceLookupIdentifierDraft("not-json")).toBeNull();
    expect(parseAuditEvidenceLookupIdentifierDraft("")).toBeNull();
  });

  it("clears the versioned storage key", () => {
    persistAuditEvidenceLookupIdentifierDraft({ assessmentId: "a", snapshotId: "s", controlId: "c" });

    expect(window.localStorage.getItem(AUDIT_EVIDENCE_LOOKUP_IDENTIFIER_DRAFT_STORAGE_KEY)).not.toBeNull();

    clearAuditEvidenceLookupIdentifierDraft();

    expect(readAuditEvidenceLookupIdentifierDraft()).toBeNull();
  });

  it("fieldsFromDraft returns empty strings when no draft exists", () => {
    const fields = fieldsFromDraft(null);

    expect(fields.assessmentId).toBe("");
    expect(fields.snapshotId).toBe("");
    expect(fields.controlId).toBe("");
  });

  it("returns null for empty persisted draft payloads", () => {
    expect(parseAuditEvidenceLookupIdentifierDraft("")).toBeNull();
    expect(parseAuditEvidenceLookupIdentifierDraft("   ")).toBeNull();
  });
});
