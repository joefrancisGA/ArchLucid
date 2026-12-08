import { render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { AiWorkloadIdentityBindingsSnapshotPanel } from "@/components/infra-evidence/AiWorkloadIdentityBindingsSnapshotPanel";
import { fetchAiWorkloadIdentityBindings } from "@/lib/infra-evidence/infra-evidence-ai-workload-bindings-api";

vi.mock("@/lib/infra-evidence/infra-evidence-ai-workload-bindings-api", () => ({
  fetchAiWorkloadIdentityBindings: vi.fn(),
}));

describe("AiWorkloadIdentityBindingsSnapshotPanel", () => {
  it("renders binding rows and highlights the current resource", async () => {
    vi.mocked(fetchAiWorkloadIdentityBindings).mockResolvedValueOnce([
      {
        azureResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Search/searchServices/idx",
        aiWorkloadKind: "aiSearchService",
        hasIdentityBinding: false,
        identityAzureResourceId: null,
        identityBindingProvenance: null,
      },
    ]);

    render(
      <AiWorkloadIdentityBindingsSnapshotPanel
        snapshotId="22222222-2222-2222-2222-222222222222"
        highlightAzureResourceId="/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Search/searchServices/idx"
      />,
    );

    await waitFor(() => {
      expect(screen.getByTestId("ai-workload-binding-row-idx")).toBeInTheDocument();
    });

    expect(screen.getByText(/this resource/i)).toBeInTheDocument();
    expect(screen.getByText(/Not in snapshot/i)).toBeInTheDocument();
  });
});