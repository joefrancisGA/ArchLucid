import { readFileSync } from "node:fs";
import { join } from "node:path";
import { describe, expect, it } from "vitest";

import { architectureDraftBlockedReason } from "@/lib/architecture/architecture-draft-blocked-reason";
import { architectureDraftListBlockedReason } from "@/lib/architecture/architecture-draft-list-blocked-reason";
import { exportSealedManifestConflictMessage } from "@/lib/api/export-sealed-manifest-conflict";
import { scopedProxyDownloadBlockedReason } from "@/lib/api/scoped-proxy-download-blocked-reason";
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

describe("ASPECTS-FE-D-48326-scoped-proxy-default-409-compare-copy", () => {
  it("returns null for detail-less 409 so export sealed copy can apply", () => {
    expect(scopedProxyDownloadBlockedReason(emptyDetail409())).toBeNull();
    expect(exportSealedManifestConflictMessage(emptyDetail409())).toContain("Export blocked");
  });
});

describe("ASPECTS-FE-D-48395-architecture-draft-blocked-reason-fallback", () => {
  it("does not return compare-default copy when detail is empty", () => {
    expect(architectureDraftBlockedReason(emptyDetail409())).toBeNull();
  });
});

describe("ASPECTS-FE-D-48409-architecture-draft-list-blocked-reason-fallback", () => {
  it("does not return compare-default copy when detail is empty", () => {
    expect(architectureDraftListBlockedReason(emptyDetail409())).toBeNull();
  });
});

describe("ASPECTS-FE-D-48330-board-pack-missing-oidc-ready", () => {
  it("awaits ensureOidcBearerReady before board pack download fetch", () => {
    const source = readFileSync(
      join(__dirname, "../lib/api/sponsor-roi-board-pack-api.ts"),
      "utf8",
    );

    expect(source).toContain("await ensureOidcBearerReady()");
  });
});