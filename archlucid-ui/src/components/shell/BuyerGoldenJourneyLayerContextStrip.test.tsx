import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { SHOWCASE_STATIC_DEMO_RUN_ID } from "@/lib/showcase-static-demo";
import { BuyerGoldenJourneyLayerContextStrip } from "./BuyerGoldenJourneyLayerContextStrip";

const routing = vi.hoisted(() => ({
  path: "/insights/evidence-graph",
  search: new URLSearchParams(),
}));

vi.mock("next/navigation", () => ({
  usePathname: () => routing.path,
  useSearchParams: () => routing.search,
}));
vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionEvalChrome: () => true,
}));
vi.mock("@/components/LayerContextStrip", () => ({
  LayerContextStrip: ({ buyerGoldenJourneyNav }: { buyerGoldenJourneyNav?: unknown }) => (
    <div data-testid="layer-strip" data-has-stepper={String(buyerGoldenJourneyNav !== undefined)} />
  ),
}));

describe("BuyerGoldenJourneyLayerContextStrip", () => {
  it("updates the stepper on same-path client navigation without a popstate event", () => {
    routing.search = new URLSearchParams({ runId: SHOWCASE_STATIC_DEMO_RUN_ID });
    window.history.replaceState(null, "", `${routing.path}?${routing.search}`);
    const { rerender } = render(<BuyerGoldenJourneyLayerContextStrip />);
    expect(screen.getByTestId("layer-strip")).toHaveAttribute("data-has-stepper", "true");

    routing.search = new URLSearchParams({ runId: "another-review" });
    window.history.pushState(null, "", `${routing.path}?${routing.search}`);
    rerender(<BuyerGoldenJourneyLayerContextStrip />);
    expect(screen.queryByTestId("layer-strip")?.dataset.hasStepper).not.toBe("true");
  });
});
