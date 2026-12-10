import { describe, expect, it } from "vitest";

import {
  clearAuditEvidenceLookupIdentifierDraft,
  fieldsFromDraft,
  parseAuditEvidenceLookupIdentifierDraft,
  persistAuditEvidenceLookupIdentifierDraft,
  readAuditEvidenceLookupIdentifierDraft,
} from "@/lib/governance/audit-evidence-lookup-identifier-draft";

describe("audit-evidence-lookup-identifier-draft", () => {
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
  });
});
