import { describe, expect, it, beforeEach } from "vitest";

import { apiConflictDetailOrNull } from "@/lib/api/api-conflict-detail-blocked-reason";
import { exportSealedManifestConflictMessage } from "@/lib/api/export-sealed-manifest-conflict";
import { architectureIdentityBlockedReason } from "@/lib/architecture/architecture-identity-blocked-reason";
import {
  getArchitectureDraftRegistrySnapshot,
  upsertArchitectureDraftRegistryEntry,
  type ArchitectureDraftRegistryEntry,
} from "@/lib/architecture/architecture-draft-registry";
import { wizardIntakeDraftMutationBlockedReason } from "@/lib/architecture/wizard-intake-draft-mutation-blocked-reason";
import {
  ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT,
  writeOperatorScopeToStorage,
} from "@/lib/operator/operator-scope-storage";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";

function emptyDetail409(): ApiLoadFailureState {
  return {
    httpStatus: 409,
    message: "",
    problem: { detail: "   " },
    correlationId: null,
    retryAfterSeconds: null,
  };
}

function sampleEntry(draftId: string): ArchitectureDraftRegistryEntry {
  return {
    draftId,
    displayName: `Draft ${draftId}`,
    customerStatus: "draft",
    ownerLabel: "You",
    lastUpdatedUtc: "2026-08-27T12:00:00.000Z",
    linkedReviewId: null,
    serverUpdatedUtc: "2026-08-27T12:00:00.000Z",
    serverDraftStatus: "Drafting",
  };
}

describe("ASPECTS-FE-D-48429-identity-blocked-empty-409-compare-copy", () => {
  it("returns null when 409 has no detail", () => {
    expect(architectureIdentityBlockedReason(emptyDetail409())).toBeNull();
    expect(exportSealedManifestConflictMessage(emptyDetail409())).toContain("Export blocked");
  });
});

describe("ASPECTS-FE-D-48513-wizard-intake-draft-blocked-reason-empty-409-compare-copy", () => {
  it("returns null when 409 has no detail", () => {
    expect(wizardIntakeDraftMutationBlockedReason(emptyDetail409())).toBeNull();
  });
});

describe("ASPECTS-FE-D-48420-draft-registry-localstorage-missing-scope-key", () => {
  beforeEach(() => {
    window.localStorage.clear();
  });

  it("isolates registry entries per operator scope", () => {
    upsertArchitectureDraftRegistryEntry(sampleEntry("scope-a"));
    expect(getArchitectureDraftRegistrySnapshot()).toHaveLength(1);

    writeOperatorScopeToStorage({
      tenantId: "tenant-1",
      workspaceId: "workspace-2",
      projectId: "project-3",
      workspaceLabel: "",
      projectLabel: "",
    });
    window.dispatchEvent(new Event(ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT));

    expect(getArchitectureDraftRegistrySnapshot()).toHaveLength(0);

    upsertArchitectureDraftRegistryEntry(sampleEntry("scope-b"));
    expect(getArchitectureDraftRegistrySnapshot()[0]?.draftId).toBe("scope-b");
  });
});

describe("apiConflictDetailOrNull", () => {
  it("returns explicit detail for populated 409 problems", () => {
    const failure: ApiLoadFailureState = {
      httpStatus: 409,
      message: "",
      problem: { detail: "Draft is sealed." },
      correlationId: null,
      retryAfterSeconds: null,
    };

    expect(apiConflictDetailOrNull(failure)).toBe("Draft is sealed.");
  });
});