import { act, render } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import type { GraphViewModel } from "@/types/graph";
import { GraphFitViewSync, pickHeroNodeId } from "@/components/GraphViewerReactFlowTriggers";

const fitView = vi.hoisted(() => vi.fn());
vi.mock("reactflow", () => ({
  useReactFlow: () => ({ fitView }),
}));

describe("GraphViewerReactFlowTriggers", () => {
  it("pickHeroNodeId prefers explicit default when present", () => {
    const graph: GraphViewModel = {
      nodes: [
        { id: "finding-1", type: "Finding", label: "Finding" },
        { id: "manifest-1", type: "GoldenManifest", label: "Manifest" },
      ],
      edges: [],
    };

    const hero = pickHeroNodeId(graph, "manifest-1");

    expect(hero?.id).toBe("manifest-1");
  });

  it("pickHeroNodeId falls back to first finding node", () => {
    const graph: GraphViewModel = {
      nodes: [
        { id: "manifest-1", type: "GoldenManifest", label: "Manifest" },
        { id: "finding-1", type: "Finding", label: "Finding" },
      ],
      edges: [],
    };

    const hero = pickHeroNodeId(graph, undefined);

    expect(hero?.id).toBe("finding-1");
  });

  it("fits a live viewport but ignores a queued inner frame after unmount", () => {
    fitView.mockClear();
    const frames: FrameRequestCallback[] = [];
    const requestFrame = vi.spyOn(window, "requestAnimationFrame").mockImplementation((callback) => frames.push(callback));
    const cancelFrame = vi.spyOn(window, "cancelAnimationFrame").mockImplementation(() => undefined);
    const flushFrame = () => {
      const next = frames.shift();
      expect(next).toBeDefined();
      act(() => next?.(16));
    };

    try {
      const props = { nodeCount: 1, edgeCount: 0, padding: 0.1, maxZoom: 1.2 } as const;
      const { rerender, unmount } = render(<GraphFitViewSync {...props} presentationKey="operator" />);
      flushFrame();
      expect(fitView).not.toHaveBeenCalled();
      flushFrame();
      expect(fitView).toHaveBeenCalledExactlyOnceWith({ padding: 0.1, maxZoom: 1.2, duration: 260 });

      rerender(<GraphFitViewSync {...props} presentationKey="buyer" />);
      flushFrame(); // The outer frame has already queued the inner callback.
      unmount();
      flushFrame();

      expect(fitView).toHaveBeenCalledTimes(1);
    } finally {
      requestFrame.mockRestore();
      cancelFrame.mockRestore();
    }
  });
});
