import { describe, expect, it, vi } from "vitest";
import { getRunExportHistory } from "@/lib/api/run-export-history-api";
import { apiGet } from "@/lib/api/http";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { ApiRequestError } from "@/lib/api-request-error";
import { readZipFindingEngineEvidence, runZipCareerBlockedReason } from "./run-zip-career-readiness";

vi.mock("@/lib/api/http", () => ({ apiGet: vi.fn() }));

describe("ZIP Career readiness from read-only export history", () => {
  it("preserves the actual Career block through the history client's error handling", async () => {
    const detail = "Only 12 catalog engines produced findings.";
    const error = new ApiRequestError("Conflict", {
      httpStatus: 409,
      correlationId: null,
      problem: { errorCode: "CAREER_ARTIFACT_BLOCKED", detail },
    });
    vi.mocked(apiGet).mockRejectedValueOnce(error);
    await expect(getRunExportHistory("run-id")).rejects.toBe(error);
    expect(apiGet).toHaveBeenLastCalledWith("/v1/architecture/review/run-id/exports");
    expect(runZipCareerBlockedReason(toApiLoadFailure(error))).toBe(detail);
  });

  it("does not classify history-only conflicts or unavailability as a ZIP rejection", () => {
    const history = new ApiRequestError("Conflict", {
      httpStatus: 409,
      correlationId: null,
      problem: { errorCode: "CONFLICT", detail: "Export history lineage has not been verified." },
    });
    expect(runZipCareerBlockedReason(toApiLoadFailure(history))).toBeNull();
    expect(runZipCareerBlockedReason(toApiLoadFailure(new Error("Network unavailable")))).toBeNull();
  });

  it("distinguishes names with stored findings from names with recorded failures", () => {
    expect(readZipFindingEngineEvidence({
      findings: [{ engineType: "beta" }, { engineType: "alpha" }, { engineType: "alpha" }, null],
      engineFailures: [{ engineType: "beta", exceptionMessage: "do not show" }, { engineType: "gamma" }],
    })).toEqual({
      withFindings: ["alpha", "beta"],
      withFailures: ["beta", "gamma"],
    });
    expect(readZipFindingEngineEvidence(undefined)).toEqual({ withFindings: [], withFailures: [] });
  });
});
