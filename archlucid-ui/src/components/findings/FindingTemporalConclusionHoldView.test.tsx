import { render, screen, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { mapFindingInspectApiPayload } from "@/lib/findings/finding-inspect-payload-map";
import { FindingTemporalConclusionHoldView } from "./FindingTemporalConclusionHoldView";

vi.mock("@/components/operator/OperatorPageContainer", () => ({
  OperatorPageContainer: ({ children }: { children: React.ReactNode }) => <main>{children}</main>,
}));

vi.mock("@/components/operator/OperatorPageHeader", () => ({
  OperatorPageHeader: ({ title }: { title: string }) => <h1>{title}</h1>,
}));

vi.mock("@/components/ui/status-tag", () => ({
  StatusTag: ({ label }: { label: string }) => <span>{label}</span>,
}));

describe("FindingTemporalConclusionHoldView", () => {
  it("renders insufficient evidence and keeps raw references available for review", () => {
    const payload = mapFindingInspectApiPayload({
      temporalConclusionHold: "incompatible",
      trustLabel: "EvidenceBacked",
      typedPayload: { title: "Verified exposure" },
      evidence: [{ artifactId: "retained-artifact", lineRange: "1–2", excerpt: "Source observation" }],
    });
    render(<FindingTemporalConclusionHoldView payload={payload} backHref="/findings" />);

    expect(screen.getByRole("heading", { name: "Finding needs review" })).toBeTruthy();
    const timing = screen.getByRole("region", { name: "Evidence timing" });
    expect(within(timing).getByText("Insufficient evidence")).toBeTruthy();
    expect(within(timing).getByText("The evidence does not support a common time window.")).toBeTruthy();
    expect(within(timing).getByText("This finding does not confirm exposure or establish that it is absent.")).toBeTruthy();
    expect(screen.queryByText("Verified exposure")).toBeNull();
    expect(screen.getByText("Review retained evidence references")).toBeTruthy();
    expect(screen.getByText(/retained-artifact/)).toBeTruthy();
  });
});
