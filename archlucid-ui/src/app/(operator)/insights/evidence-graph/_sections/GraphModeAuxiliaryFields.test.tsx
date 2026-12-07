import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { GraphModeAuxiliaryFields } from "@/app/(operator)/insights/evidence-graph/_sections/GraphModeAuxiliaryFields";

const replace = vi.fn();

vi.mock("next/navigation", () => ({
  usePathname: () => "/insights/evidence-graph",
  useRouter: () => ({ replace }),
  useSearchParams: () => new URLSearchParams("graphMode=node-neighborhood"),
}));

describe("GraphModeAuxiliaryFields node neighborhood depth", () => {
  it("does not router.replace while typing depth; commits clamped value on blur", () => {
    const onDepthChange = vi.fn();
    replace.mockClear();

    render(
      <GraphModeAuxiliaryFields
        mode="node-neighborhood"
        graphMainColumnMaxClass="max-w-3xl"
        decisionId=""
        onDecisionIdChange={() => undefined}
        nodeId="node-a"
        onNodeIdChange={() => undefined}
        depth={1}
        onDepthChange={onDepthChange}
      />,
    );

    const depthInput = screen.getByLabelText("Depth");
    fireEvent.change(depthInput, { target: { value: "2" } });

    expect(replace).not.toHaveBeenCalled();
    expect(onDepthChange).not.toHaveBeenCalled();

    fireEvent.blur(depthInput);

    expect(onDepthChange).toHaveBeenCalledWith(2);
    expect(replace).toHaveBeenCalledTimes(1);
  });

  it("clamps depth input to 1–3 on Enter", () => {
    const onDepthChange = vi.fn();
    replace.mockClear();

    render(
      <GraphModeAuxiliaryFields
        mode="node-neighborhood"
        graphMainColumnMaxClass="max-w-3xl"
        decisionId=""
        onDecisionIdChange={() => undefined}
        nodeId="node-a"
        onNodeIdChange={() => undefined}
        depth={2}
        onDepthChange={onDepthChange}
      />,
    );

    const depthInput = screen.getByLabelText("Depth");
    fireEvent.change(depthInput, { target: { value: "9" } });
    fireEvent.keyDown(depthInput, { key: "Enter" });

    expect(onDepthChange).toHaveBeenCalledWith(3);
    expect(depthInput).toHaveValue(3);
  });
});