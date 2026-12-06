import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { writeSecureNowLastOpenedSnapshotId, writeSecureNowPinnedPathId } from "@/lib/product-line/securenow-stickiness";
import { writeSecureNowPilotDisposition } from "@/lib/product-line/securenow-pilot-disposition-storage";
import { fetchInfraEvidenceSnapshots } from "@/lib/infra-evidence/infra-evidence-drift-api";
import { fetchRemediationInstances } from "@/lib/infra-evidence/infra-evidence-remediation-api";
import { fetchSecurityEvidencePathAttackPathReport } from "@/lib/security-evidence-path-api";

import { SecureNowReturnHomeSection } from "./SecureNowReturnHomeSection";

const scope = { tenantId: "tenant-1", workspaceId: "workspace-1", projectId: "project-1" };

vi.mock("@/hooks/use-operator-scope-query-key", () => ({ useOperatorScopeQueryKey: () => scope }));
vi.mock("@/hooks/use-securenow-collection-setup-input", () => ({
  useSecureNowCollectionSetupInput: () => ({ collectionInput: null }),
}));
vi.mock("@/lib/infra-evidence/infra-evidence-drift-api", () => ({
  fetchInfraEvidenceSnapshots: vi.fn(async () => ({
    items: ["latest", "previous"].map((snapshotId) => ({ snapshotId, captureStatus: "Succeeded" })),
  })),
}));
vi.mock("@/lib/infra-evidence/infra-evidence-remediation-api", () => ({
  fetchRemediationInstances: vi.fn(async () => []),
}));
vi.mock("@/lib/infra-evidence/securenow-question-queue-api", () => ({
  listSecureNowQuestions: vi.fn(async () => []),
}));
vi.mock("@/lib/security-evidence-path-api", () => ({
  fetchRankedSecurityEvidencePaths: async () => ({ items: [] }),
  fetchSecurityEvidencePathAttackPathReport: vi.fn(),
}));

describe("SecureNowReturnHomeSection", () => {
  afterEach(() => window.localStorage.clear());

  it("does not promote unconfirmed browser-wide work into scoped workspace status", async () => {
    writeSecureNowLastOpenedSnapshotId(scope, "outside-current-project");
    writeSecureNowPinnedPathId(scope, "outside-current-project");
    writeSecureNowPilotDisposition("outside-current-project", { outcome: "Extend", rationale: "Later check." });
    vi.mocked(fetchSecurityEvidencePathAttackPathReport).mockImplementation(async (snapshotId) => ({
      snapshotId, vulnerableAttackPaths: [], unevaluatedGroups: [],
    }));

    render(
      <QueryClientProvider client={new QueryClient()}>
        <SecureNowReturnHomeSection workspaceStatus={{ primaryHref: null }} />
      </QueryClientProvider>,
    );

    expect(await screen.findByRole("link", { name: "Latest capture on this workspace" })).toHaveAttribute(
      "href", "/infrastructure/snapshots-drift?snapshotId=latest",
    );
    expect(screen.queryByText(/outside-current-project/)).not.toBeInTheDocument();
    expect(screen.queryByRole("link", { name: "Sponsor follow-up" })).not.toBeInTheDocument();
  });

  it("distinguishes an unavailable remediation read from confirmed empty unfinished work", async () => {
    vi.mocked(fetchInfraEvidenceSnapshots).mockResolvedValueOnce({
      items: [], totalCount: 0, page: 1, pageSize: 20, hasMore: false,
    });
    vi.mocked(fetchRemediationInstances).mockRejectedValueOnce(new Error("Remediation read failed"));
    const client = new QueryClient();

    render(
      <QueryClientProvider client={client}>
        <SecureNowReturnHomeSection />
      </QueryClientProvider>,
    );

    expect(await screen.findByText(/unfinished remediation work could not be checked/i)).toBeInTheDocument();
    expect(screen.queryByText(/nothing unfinished/i)).not.toBeInTheDocument();
  });


  it("shows canonical return reasons when live unfinished work is empty", async () => {
    vi.mocked(fetchInfraEvidenceSnapshots).mockResolvedValueOnce({
      items: [], totalCount: 0, page: 1, pageSize: 20, hasMore: false,
    });
    vi.mocked(fetchRemediationInstances).mockResolvedValueOnce([]);
    const client = new QueryClient();

    render(
      <QueryClientProvider client={client}>
        <SecureNowReturnHomeSection />
      </QueryClientProvider>,
    );

    expect(await screen.findByTestId("securenow-return-home-canonical-fallback")).toBeInTheDocument();
    expect(screen.getByTestId("securenow-return-home-canonical-guide")).toHaveAttribute(
      "href",
      "/administration/securenow-return-reasons",
    );
    expect(screen.getByRole("link", { name: "Open questions" })).toHaveAttribute("href", "/infrastructure/diagrams");
  });

  it.each([
    { outcome: "failed request", comparisonAvailable: false },
    { outcome: "unavailable report", comparisonAvailable: false },
    { outcome: "successful empty report", comparisonAvailable: true },
  ])(
    "requires comparable evidence to mark a watched path gone ($outcome)",
    async ({ outcome, comparisonAvailable }) => {
      writeSecureNowPinnedPathId(scope, "watched-path");
      vi.mocked(fetchSecurityEvidencePathAttackPathReport).mockImplementation(async (snapshotId) => {
        if (snapshotId === "previous") {
          return {
            snapshotId,
            vulnerableAttackPaths: [],
            unevaluatedGroups: [{
              reasonCode: "unknown",
              whyText: "Insufficient evidence",
              pathCount: 1,
              pathIds: ["watched-path"],
              engineName: null,
              limitValue: null,
              pathsEmitted: null,
            }],
          };
        }
        if (outcome === "failed request") {
          throw new Error("Report request failed");
        }
        return comparisonAvailable ? { snapshotId, vulnerableAttackPaths: [], unevaluatedGroups: [] } : null;
      });

      const client = new QueryClient();
      render(
        <QueryClientProvider client={client}>
          <SecureNowReturnHomeSection />
        </QueryClientProvider>,
      );

      expect(await screen.findByRole("link", { name: "Latest capture on this workspace" })).toBeInTheDocument();
      expect(screen.queryByText(/watched-path is gone/) !== null).toBe(comparisonAvailable);
      expect(screen.queryByRole("link", { name: "Recent changes" }) !== null).toBe(comparisonAvailable);
    },
  );
});
