import { describe, expect, it, vi } from "vitest";

import { fetchAiWorkloadIdentityBindings } from "@/lib/infra-evidence/infra-evidence-ai-workload-bindings-api";
import { proxyJsonGet } from "@/lib/proxy-json-client";

vi.mock("@/lib/proxy-json-client", () => ({
  proxyJsonGet: vi.fn(),
}));

describe("infra-evidence-ai-workload-bindings-api", () => {
  it("maps binding rows from the snapshot list API", async () => {
    vi.mocked(proxyJsonGet).mockResolvedValueOnce({
      snapshotId: "snap-1",
      items: [
        {
          azureResourceId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.CognitiveServices/accounts/aoai",
          aiWorkloadKind: "cognitiveServicesAccount",
          hasIdentityBinding: true,
          identityAzureResourceId: "/subscriptions/sub/.../userAssignedIdentities/id",
          identityBindingProvenance: "ObservedFact",
        },
        { azureResourceId: " ", aiWorkloadKind: "cognitiveServicesAccount" },
      ],
    });

    const rows = await fetchAiWorkloadIdentityBindings("snap-1");

    expect(rows).toHaveLength(1);
    expect(rows[0]?.hasIdentityBinding).toBe(true);
    expect(proxyJsonGet).toHaveBeenCalledWith(
      "/api/proxy/v1/infra-evidence/snapshots/snap-1/ai-workload-identity-bindings",
      { cache: "no-store" },
    );
  });
});