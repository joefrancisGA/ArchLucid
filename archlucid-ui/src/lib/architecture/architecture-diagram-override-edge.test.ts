import { describe, expect, it } from "vitest";

import {
  applyArchitectureDiagramOverrides,
  buildArchitectureDiagramModel,
} from "@/lib/architecture/architecture-diagram-model";

function buildModel(dataFlows: readonly string[]) {
  return buildArchitectureDiagramModel(
    {
      sections: [
        {
          key: "systems-and-services",
          title: "Systems and services",
          narrativeMarkdown: null,
          entities: [
            { label: "Alpha", detail: null, provenance: "asserted" },
            { label: "Beta", detail: null, provenance: "asserted" },
            { label: "Gamma", detail: null, provenance: "asserted" },
          ],
          provenance: "asserted",
        },
        {
          key: "data-flows",
          title: "Data flows",
          narrativeMarkdown: null,
          entities: dataFlows.map((flowText) => ({ label: flowText, detail: null, provenance: "asserted" })),
          provenance: "asserted",
        },
      ],
      hasPartialParseFailure: false,
      suppressedArtifactCount: 0,
      sourceText: "diagram",
    },
    "Payments",
  );
}

function buildQueuesModel(
  order: readonly { readonly label: string; readonly detail: string | null }[],
) {
  return buildArchitectureDiagramModel(
    {
      sections: [
        {
          key: "systems-and-services",
          title: "Systems",
          narrativeMarkdown: null,
          entities: order.map((entity) => ({ ...entity, provenance: "asserted" as const })),
          provenance: "asserted",
        },
      ],
      hasPartialParseFailure: false,
      suppressedArtifactCount: 0,
      sourceText: "diagram",
    },
    "Test",
  );
}

describe("applyArchitectureDiagramOverrides", () => {
  it("applies edge removal by stable endpoints when positional edge ids shift", () => {
    const original = buildModel(["Alpha -> Beta"]);
    const alphaBeta = original.edges.find((edge) => edge.sourceId === "system_alpha" && edge.targetId === "system_beta");

    expect(alphaBeta).toBeDefined();
    expect(alphaBeta?.id).toBe("edge_0");

    const shifted = buildModel(["Gamma -> Alpha", "Alpha -> Beta"]);
    const shiftedAlphaBeta = shifted.edges.find((edge) => edge.sourceId === "system_alpha" && edge.targetId === "system_beta");

    expect(shiftedAlphaBeta?.id).toBe("edge_1");

    const applied = applyArchitectureDiagramOverrides(shifted, [], [
      { ...(alphaBeta as NonNullable<typeof alphaBeta>), removed: true },
    ]);

    expect(applied.edges.some((edge) => edge.sourceId === "system_gamma" && edge.targetId === "system_alpha" && !edge.removed)).toBe(true);
    expect(applied.edges.some((edge) => edge.sourceId === "system_alpha" && edge.targetId === "system_beta")).toBe(false);
  });

  it("applies node removal by entity fingerprint when positional node ids shift after reorder", () => {
    const original = buildQueuesModel([
      { label: "Queue", detail: "first" },
      { label: "Queue", detail: "second" },
    ]);
    const removedTarget = original.nodes[1];

    expect(removedTarget.id).toBe("system_queue_1");

    const shifted = buildQueuesModel([
      { label: "Queue", detail: "second" },
      { label: "Queue", detail: "first" },
    ]);
    const applied = applyArchitectureDiagramOverrides(shifted, [{ ...removedTarget, removed: true }], []);

    expect(applied.nodes.filter((node) => !node.removed).map((node) => node.id)).toEqual(["system_queue_1"]);
  });

  it("does not share fingerprints between omitted entities and asserted honesty copy labels", () => {
    const model = buildArchitectureDiagramModel(
      {
        sections: [
          {
            key: "systems-and-services",
            title: "Systems",
            narrativeMarkdown: null,
            entities: [
              { label: "", detail: null, provenance: "asserted" },
              { label: "Node label was not stored.", detail: null, provenance: "asserted" },
            ],
            provenance: "asserted",
          },
        ],
        hasPartialParseFailure: false,
        suppressedArtifactCount: 0,
        sourceText: "diagram",
      },
      "Test",
    );

    expect(model.nodes[0]?.entityFingerprint).not.toBe(model.nodes[1]?.entityFingerprint);

    const omittedOverrideTarget = model.nodes[0]!;
    const applied = applyArchitectureDiagramOverrides(model, [{ ...omittedOverrideTarget, removed: true }], []);

    expect(applied.nodes.find((node) => node.id === model.nodes[0]!.id)?.removed).toBe(true);
    expect(applied.nodes.find((node) => node.id === model.nodes[1]!.id)?.removed).toBe(false);
  });

  it("does not fan out fingerprint node removal when two not-stored entities share a fingerprint", () => {
    const model = buildArchitectureDiagramModel(
      {
        sections: [
          {
            key: "systems-and-services",
            title: "Systems",
            narrativeMarkdown: null,
            entities: [
              { label: "", detail: null, provenance: "asserted" },
              { label: "", detail: null, provenance: "asserted" },
            ],
            provenance: "asserted",
          },
        ],
        hasPartialParseFailure: false,
        suppressedArtifactCount: 0,
        sourceText: "diagram",
      },
      "Test",
    );

    expect(model.nodes[0]?.entityFingerprint).toBe(model.nodes[1]?.entityFingerprint);

    const applied = applyArchitectureDiagramOverrides(model, [{ ...model.nodes[1]!, removed: true }], []);

    expect(applied.nodes.filter((node) => node.removed)).toHaveLength(1);
    expect(applied.nodes.find((node) => node.id === model.nodes[0]!.id)?.removed).toBe(false);
    expect(applied.nodes.find((node) => node.id === model.nodes[1]!.id)?.removed).toBe(true);
  });

  it("applies node removal to only one unlabeled entity when not-stored and stored-empty share no fingerprint", () => {
    const model = buildArchitectureDiagramModel(
      {
        sections: [
          {
            key: "systems-and-services",
            title: "Systems",
            narrativeMarkdown: null,
            entities: [
              { label: "", detail: null, provenance: "asserted" },
              { label: "   ", detail: null, provenance: "asserted" },
            ],
            provenance: "asserted",
          },
        ],
        hasPartialParseFailure: false,
        suppressedArtifactCount: 0,
        sourceText: "diagram",
      },
      "Test",
    );

    expect(model.nodes[0]?.entityFingerprint).not.toBe(model.nodes[1]?.entityFingerprint);

    const applied = applyArchitectureDiagramOverrides(model, [{ ...model.nodes[0]!, removed: true }], []);

    expect(applied.nodes.filter((node) => node.removed)).toHaveLength(1);
    expect(applied.nodes.filter((node) => !node.removed)).toHaveLength(1);
  });

  it("ignores legacy id-only node overrides when the live node has an entity fingerprint", () => {
    const shifted = buildQueuesModel([
      { label: "Queue", detail: "second" },
      { label: "Queue", detail: "first" },
    ]);
    const node = shifted.nodes.find((candidate) => candidate.id === "system_queue_1");

    expect(node).toBeDefined();

    const legacyOverride = {
      ...(node as NonNullable<typeof node>),
      entityFingerprint: "",
      removed: true,
    };
    const applied = applyArchitectureDiagramOverrides(shifted, [legacyOverride], []);

    expect(applied.nodes.find((candidate) => candidate.id === "system_queue_1")?.removed).toBe(false);
  });
});
