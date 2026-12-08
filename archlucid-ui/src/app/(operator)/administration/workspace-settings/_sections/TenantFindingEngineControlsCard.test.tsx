import { fireEvent, screen, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { renderWithOperatorQuery } from "@/testing/operator-query-test-helpers";

import { TenantFindingEngineControlsCard } from "./TenantFindingEngineControlsCard";

describe("TenantFindingEngineControlsCard", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("loads controls and disables portfolio recurrence on toggle", async () => {
    let portfolioEnabled = true;

    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);

      if (url.includes("finding-engine-controls") && (!init?.method || init.method === "GET")) {
        return new Response(
          JSON.stringify({
            effectiveEnableLlmJudge: false,
            effectiveEnableLlmJudgeForEngineFindings: false,
            effectivePortfolioRecurrenceEnabled: portfolioEnabled,
            hostDefaultEnableLlmJudge: false,
            hostDefaultEnableLlmJudgeForEngineFindings: false,
            hostDefaultPortfolioRecurrenceEnabled: true,
            enableLlmJudgeOverridden: false,
            enableLlmJudgeForEngineFindingsOverridden: false,
            portfolioRecurrenceEnabledOverridden: !portfolioEnabled,
          }),
          { status: 200, headers: { "Content-Type": "application/json" } },
        );
      }

      if (url.includes("finding-engine-controls") && init?.method === "PUT") {
        portfolioEnabled = false;

        return new Response(
          JSON.stringify({
            effectiveEnableLlmJudge: false,
            effectiveEnableLlmJudgeForEngineFindings: false,
            effectivePortfolioRecurrenceEnabled: false,
            hostDefaultEnableLlmJudge: false,
            hostDefaultEnableLlmJudgeForEngineFindings: false,
            hostDefaultPortfolioRecurrenceEnabled: true,
            enableLlmJudgeOverridden: false,
            enableLlmJudgeForEngineFindingsOverridden: false,
            portfolioRecurrenceEnabledOverridden: true,
          }),
          { status: 200, headers: { "Content-Type": "application/json" } },
        );
      }

      return new Response("not found", { status: 404 });
    });

    vi.stubGlobal("fetch", fetchMock);

    renderWithOperatorQuery(<TenantFindingEngineControlsCard />);

    await waitFor(() => {
      expect(screen.getByTestId("finding-engine-controls")).toBeInTheDocument();
    });

    const portfolioToggle = screen.getByTestId("finding-engine-toggle-Portfolio recurrence scan");
    fireEvent.click(portfolioToggle);

    await waitFor(() => {
      const putCall = fetchMock.mock.calls.find(
        ([url, init]) => String(url).includes("finding-engine-controls") && init?.method === "PUT",
      );
      expect(putCall).toBeDefined();
      expect(JSON.parse(String(putCall?.[1]?.body))).toMatchObject({
        portfolioRecurrenceEnabled: false,
      });
    });

    await waitFor(() => {
      expect(screen.getByTestId("finding-engine-toggle-Portfolio recurrence scan")).not.toBeChecked();
    });
  });

  it("distinguishes insight-density toggles from the Record finalize semantic judge (LY-017)", async () => {
    const fetchMock = vi.fn(async () => {
      return new Response(
        JSON.stringify({
          effectiveEnableLlmJudge: false,
          effectiveEnableLlmJudgeForEngineFindings: false,
          effectivePortfolioRecurrenceEnabled: true,
          hostDefaultEnableLlmJudge: false,
          hostDefaultEnableLlmJudgeForEngineFindings: false,
          hostDefaultPortfolioRecurrenceEnabled: true,
          enableLlmJudgeOverridden: false,
          enableLlmJudgeForEngineFindingsOverridden: false,
          portfolioRecurrenceEnabledOverridden: false,
        }),
        { status: 200, headers: { "Content-Type": "application/json" } },
      );
    });

    vi.stubGlobal("fetch", fetchMock);

    renderWithOperatorQuery(<TenantFindingEngineControlsCard />);

    await waitFor(() => {
      expect(screen.getByTestId("finding-engine-controls")).toBeInTheDocument();
    });

    expect(screen.getByTestId("tenant-finding-engine-controls-card")).toHaveTextContent(
      "do not control the semantic support judge",
    );
    expect(screen.getByTestId("tenant-finding-engine-controls-card")).toHaveTextContent(
      "EnableLlmJudgeOnFinalize",
    );
    expect(screen.getByTestId("tenant-finding-engine-controls-card")).toHaveTextContent("Practice skips");
  });

  it("restores the saved setting and lets the operator retry after a rejected toggle", async () => {
    let writes = 0;
    let portfolioEnabled = true;
    const fetchMock = vi.fn(async (_input: RequestInfo | URL, init?: RequestInit) => {
      if (init?.method === "PUT" && ++writes === 1) {
        return new Response(null, { status: 503 });
      }
      if (init?.method === "PUT") {
        portfolioEnabled = false;
      }
      return Response.json({
        effectiveEnableLlmJudge: false,
        effectiveEnableLlmJudgeForEngineFindings: false,
        effectivePortfolioRecurrenceEnabled: portfolioEnabled,
        hostDefaultEnableLlmJudge: false,
        hostDefaultEnableLlmJudgeForEngineFindings: false,
        hostDefaultPortfolioRecurrenceEnabled: true,
        enableLlmJudgeOverridden: false,
        enableLlmJudgeForEngineFindingsOverridden: false,
        portfolioRecurrenceEnabledOverridden: !portfolioEnabled,
      });
    });
    vi.stubGlobal("fetch", fetchMock);
    renderWithOperatorQuery(<TenantFindingEngineControlsCard />);

    const toggleId = "finding-engine-toggle-Portfolio recurrence scan";
    fireEvent.click(await screen.findByTestId(toggleId));
    expect(await screen.findByRole("alert")).toBeVisible();
    expect(screen.getByTestId(toggleId)).toBeChecked();

    fireEvent.click(screen.getByTestId(toggleId));
    await waitFor(() => {
      expect(screen.queryByRole("alert")).not.toBeInTheDocument();
      expect(screen.getByTestId(toggleId)).not.toBeChecked();
    });
    expect(writes).toBe(2);
  });

});
