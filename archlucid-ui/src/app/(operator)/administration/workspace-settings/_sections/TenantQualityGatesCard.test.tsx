import { fireEvent, screen, waitFor, within } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { renderWithOperatorQuery } from "@/testing/operator-query-test-helpers";

import { TenantQualityGatesCard } from "./TenantQualityGatesCard";

describe("TenantQualityGatesCard", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("loads mode and applies PilotStrict on button click", async () => {
    let effectiveMode: "WarnOnly" | "PilotStrict" = "WarnOnly";
    let source: "HostDefault" | "TenantOverride" = "HostDefault";

    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);

      if (url.includes("agent-output-quality-gate-mode") && (!init?.method || init.method === "GET")) {
        return new Response(
          JSON.stringify({ effectiveMode, source, hostDefaultMode: "WarnOnly" }),
          { status: 200, headers: { "Content-Type": "application/json" } },
        );
      }

      if (url.includes("agent-output-quality-gate-mode") && init?.method === "PUT") {
        effectiveMode = "PilotStrict";
        source = "TenantOverride";

        return new Response(
          JSON.stringify({ effectiveMode, source, hostDefaultMode: "WarnOnly" }),
          { status: 200, headers: { "Content-Type": "application/json" } },
        );
      }

      return new Response("not found", { status: 404 });
    });

    vi.stubGlobal("fetch", fetchMock);

    renderWithOperatorQuery(<TenantQualityGatesCard />);

    await waitFor(() => {
      expect(screen.getByTestId("quality-gate-mode-controls")).toBeInTheDocument();
    });

    expect(screen.getByTestId("mutating-in-workspace-chip")).toBeInTheDocument();
    expect(screen.queryByText(/runs that miss evidence/i)).not.toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Strict quality" }));

    await waitFor(() => {
      const controls = screen.getByTestId("quality-gate-mode-controls");
      expect(within(controls).getByText("Strict quality")).toBeInTheDocument();
    });

    expect(fetchMock).toHaveBeenCalledWith(
      expect.stringContaining("agent-output-quality-gate-mode"),
      expect.objectContaining({ method: "PUT" }),
    );
  });

  it("keeps the effective quality gate and retry controls after a rejected save", async () => {
    let writes = 0;
    let effectiveMode = "WarnOnly";
    const fetchMock = vi.fn(async (_input: RequestInfo | URL, init?: RequestInit) => {
      if (init?.method === "PUT" && ++writes === 1) {
        return new Response(null, { status: 503 });
      }
      if (init?.method === "PUT") {
        effectiveMode = "PilotStrict";
      }
      return Response.json({ effectiveMode, source: "TenantOverride", hostDefaultMode: "WarnOnly" });
    });
    vi.stubGlobal("fetch", fetchMock);
    renderWithOperatorQuery(<TenantQualityGatesCard />);

    fireEvent.click(await screen.findByRole("button", { name: "Strict quality" }));
    expect(await screen.findByRole("alert")).toBeVisible();
    expect(screen.getByTestId("quality-gate-mode-controls")).not.toHaveTextContent("Effective mode: Strict quality");

    fireEvent.click(screen.getByRole("button", { name: "Strict quality" }));
    await waitFor(() => {
      expect(screen.getByTestId("quality-gate-mode-controls")).toHaveTextContent("Effective mode: Strict quality");
    });
    expect(writes).toBe(2);
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });

});
