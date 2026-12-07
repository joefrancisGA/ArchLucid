import { render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

const listRunsByProjectPaged = vi.fn();
const enrichSignedRecordsListRows = vi.fn();
const searchParamsState = { value: "" };

vi.mock("next/navigation", async (importOriginal) => {
  const { extendNextNavigationVitestMock } = await import("@/testing/next-navigation-vitest-mock");

  return extendNextNavigationVitestMock(importOriginal, {
    useSearchParams: () => new URLSearchParams(searchParamsState.value),
  });
});

vi.mock("@/lib/api", () => ({
  listRunsByProjectPaged: (...args: unknown[]) => listRunsByProjectPaged(...args),
}));

vi.mock("@/lib/operator/operator-static-demo", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/operator/operator-static-demo")>();

  return {
    ...actual,
    areSpineStaticDemoPayloadsAvailable: () => true,
    tryStaticDemoRunSummariesPaged: () => null,
  };
});

vi.mock("./signed-records-list-deferred-chunks", async (importOriginal) => {
  const actual = await importOriginal<typeof import("./signed-records-list-deferred-chunks")>();
  const { SignedRecordsListTable } = await import("./SignedRecordsListTable");

  return {
    ...actual,
    SignedRecordsListTableDeferred: SignedRecordsListTable,
  };
});

vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => ({
    mode: "guided",
    mounted: true,
    accountSyncState: "synced",
    isWorkingMode: false,
    setAndPersist: vi.fn(),
  }),
}));

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isOperatorExperienceFullShellEnv: () => true,
  };
});

vi.mock("./enrich-signed-records-list-rows", () => ({
  enrichSignedRecordsListRows: (...args: unknown[]) => enrichSignedRecordsListRows(...args),
}));

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ runId: "", activeRunId: "" }),
}));

vi.mock("./SignedRecordsListNextReviewFooterClient", () => ({
  SignedRecordsListNextReviewFooterClient: () => null,
}));

vi.mock("@/components/governance/AssessmentCorrectionStatusPanel", () => ({
  AssessmentCorrectionStatusPanel: (props: {
    readonly initialOriginalAssessmentId?: string | null;
    readonly initialOriginalDescriptorSha256?: string | null;
    readonly autoLoad?: boolean;
  }) => (
    <div
      data-testid="signed-records-assessment-correction-panel-stub"
      data-auto-load={props.autoLoad === true ? "true" : "false"}
      data-assessment-id={props.initialOriginalAssessmentId ?? ""}
      data-descriptor={props.initialOriginalDescriptorSha256 ?? ""}
    />
  ),
}));

import SignedRecordsListClient from "./SignedRecordsListClient";

import type { RunSummary } from "@/types/authority";

const scopedRunId = "f0011000-0000-4000-8000-000000000099";
const manifestDigest = "b".repeat(64);

const finalizedRun: RunSummary = {
  runId: scopedRunId,
  projectId: "default",
  description: "Scoped list review",
  createdUtc: "2026-01-15T12:00:00.000Z",
  hasContextSnapshot: true,
  hasGraphSnapshot: false,
  hasFindingsSnapshot: true,
  hasGoldenManifest: true,
};

beforeEach(() => {
  searchParamsState.value = `runId=${scopedRunId}`;
  listRunsByProjectPaged.mockResolvedValue({
    items: [finalizedRun],
    totalCount: 1,
    page: 1,
    pageSize: 100,
    hasMore: false,
  });
  enrichSignedRecordsListRows.mockImplementation(async (rows: readonly { runId: string }[]) =>
    rows.map((row) => ({
      runId: row.runId,
      reviewTitle: "Scoped list review",
      committedUtc: "2026-03-20T16:45:00.000Z",
      manifestVersion: "2.4.1",
      manifestId: "manifest-abc",
      reviewHref: `/architecture/reviews/${row.runId}`,
      signedRecordHref: "/governance/sealed-records/manifest-abc",
      sealIntegrity: { kind: "ready" as const, label: "Finalized" },
      sealDigestTruncated: `${manifestDigest.slice(0, 8)}…`,
      sealDigestFull: manifestDigest,
      recordLookupFailure: null,
    })),
  );
});

describe("SignedRecordsListClient FND-110 scoped list pin", () => {
  it("auto-loads assessment correction panel when scoped run has a seal digest pin", async () => {
    render(<SignedRecordsListClient />);

    await waitFor(() => {
      expect(screen.getByTestId("signed-records-assessment-correction-panel-stub")).toBeInTheDocument();
    });

    const stub = screen.getByTestId("signed-records-assessment-correction-panel-stub");
    expect(stub).toHaveAttribute("data-auto-load", "true");
    expect(stub).toHaveAttribute("data-assessment-id", scopedRunId);
    expect(stub).toHaveAttribute("data-descriptor", manifestDigest);
  });
});