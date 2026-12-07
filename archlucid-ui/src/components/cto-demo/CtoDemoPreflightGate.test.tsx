import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { CtoDemoPreflightGate } from "@/components/cto-demo/CtoDemoPreflightGate";
import { BUYER_CTO_DEMO_ENVIRONMENT_UNAVAILABLE_MESSAGE } from "@/lib/buyer/buyer-polish-copy";
import { BUYER_CTO_DEMO_PREFLIGHT_ACKNOWLEDGED_STORAGE_KEY } from "@/lib/buyer/buyer-cto-demo-tour";
import { evaluateBuyerCtoDemoReadiness } from "@/lib/buyer/buyer-cto-demo-readiness";

vi.mock("@/lib/buyer/buyer-cto-demo-readiness", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/buyer/buyer-cto-demo-readiness")>();

  return {
    ...actual,
    evaluateBuyerCtoDemoReadiness: vi.fn(actual.evaluateBuyerCtoDemoReadiness),
  };
});

describe("CtoDemoPreflightGate", () => {
  beforeEach(() => {
    sessionStorage.clear();
    vi.mocked(evaluateBuyerCtoDemoReadiness).mockResolvedValue({
      verdict: "ready",
      checks: [],
    });
  });

  it("shows agenda preview and begins demo when ready", async () => {
    const onAcknowledged = vi.fn();

    render(<CtoDemoPreflightGate onAcknowledged={onAcknowledged} />);

    await waitFor(() => {
      expect(screen.getByTestId("cto-demo-agenda-preview")).toBeInTheDocument();
      expect(screen.getByTestId("cto-demo-preflight-begin")).not.toBeDisabled();
    });

    fireEvent.click(screen.getByTestId("cto-demo-preflight-begin"));

    expect(onAcknowledged).toHaveBeenCalledTimes(1);
    expect(sessionStorage.getItem(BUYER_CTO_DEMO_PREFLIGHT_ACKNOWLEDGED_STORAGE_KEY)).toBe("1");
  });

  it("surfaces readiness failures with alert copy and rerun control", async () => {
    vi.mocked(evaluateBuyerCtoDemoReadiness).mockRejectedValueOnce(new Error("network"));

    render(<CtoDemoPreflightGate onAcknowledged={vi.fn()} />);

    await waitFor(() => {
      expect(screen.getByTestId("cto-demo-preflight-check-error")).toHaveTextContent(
        BUYER_CTO_DEMO_ENVIRONMENT_UNAVAILABLE_MESSAGE,
      );
      expect(screen.getByTestId("cto-demo-preflight-begin")).toBeDisabled();
      expect(screen.getByTestId("cto-demo-preflight-rerun")).not.toBeDisabled();
    });
  });
});
