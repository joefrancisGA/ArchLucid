import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { POLICY_PACK_CURATED_RULES_METADATA_V1 } from "@/lib/policy/policy-pack-curated-rules-constants";
import { PolicyRulePreviewDialog } from "./PolicyRulePreviewDialog";

const query = vi.hoisted(() => ({ data: { packs: [] as unknown[] } }));
vi.mock("@/hooks/use-effective-policy-packs-query", () => ({
  useEffectivePolicyPacksQuery: () => ({ data: query.data, isError: false, isPending: false }),
}));

function pack(id: string, version: string, description: string) {
  return {
    policyPackId: id,
    name: id,
    version,
    contentJson: JSON.stringify({ metadata: {
      [POLICY_PACK_CURATED_RULES_METADATA_V1]: JSON.stringify({
        schemaVersion: 1,
        kind: "archlucid.policyPack.curatedRules.v1",
        pack: { name: id, version },
        rules: [{
          id: "rule-1", title: "Example rule", description,
          remediationGuidance: "", severity: "High", evidenceHints: [], frameworkMappings: [],
        }],
      }),
    } }),
  };
}

describe("Policy rule preview provenance", () => {
  it("uses only the recorded pack and version when multiple packs share its rule ID", () => {
    query.data.packs = [
      pack("different-pack", "2.0.0", "Unrelated pack text"),
      pack("cited-pack", "3.0.0", "Same pack newer version"),
      pack("cited-pack", "2.0.0", "Recorded rule text"),
    ];
    render(<PolicyRulePreviewDialog
      open onOpenChange={vi.fn()} ruleId="rule-1" packId="cited-pack" packVersion="2.0.0"
    />);

    expect(screen.getByText("Recorded rule text")).toBeInTheDocument();
    expect(screen.queryByText("Unrelated pack text")).not.toBeInTheDocument();
    expect(screen.queryByText("Same pack newer version")).not.toBeInTheDocument();
  });

  it("keeps the missing-text explanation when only a non-cited version is effective", () => {
    query.data.packs = [pack("cited-pack", "3.0.0", "Same pack newer version")];
    render(<PolicyRulePreviewDialog
      open onOpenChange={vi.fn()} ruleId="rule-1" packId="cited-pack" packVersion="2.0.0"
    />);

    expect(screen.queryByText("Same pack newer version")).not.toBeInTheDocument();
    expect(screen.getByRole("note")).toHaveTextContent("Curated rule text was not stored");
  });
});
