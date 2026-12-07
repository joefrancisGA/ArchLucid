import { screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { useHealthReadySummaryQuery } from "@/hooks/use-health-ready-summary-query";
import { useOperatorQueryTestLifecycle } from "@/testing/operator-query-test-helpers";
import { renderWithOperatorQuery } from "@/testing/render-with-operator-query";

import { SystemHealthStatusStrip } from "./SystemHealthStatusStrip";

const originalFetch = globalThis.fetch;

function SuccessOnlyReadinessObserver() {
  const { data, isSuccess } = useHealthReadySummaryQuery();

  return <output aria-label="Success-only probe">{isSuccess ? data?.status ?? "unavailable" : "pending"}</output>;
}

describe("SystemHealthStatusStrip", () => {
  useOperatorQueryTestLifecycle();

  beforeEach(() => {
    globalThis.fetch = vi.fn(async (input: RequestInfo | URL) => {
      const url = typeof input === "string" ? input : input instanceof URL ? input.toString() : input.url;

      if (url.includes("/api/proxy/health/ready")) {
        return new Response(
          JSON.stringify({
            status: "Healthy",
            entries: [{ name: "data_archival", status: "Healthy" }],
          }),
          { status: 200 },
        );
      }

      return new Response("not found", { status: 404 });
    }) as unknown as typeof fetch;
  });

  afterEach(() => {
    globalThis.fetch = originalFetch;
  });

  it("renders readiness strip when platform health needs attention", async () => {
    globalThis.fetch = vi.fn(async (input: RequestInfo | URL) => {
      const url = typeof input === "string" ? input : input instanceof URL ? input.toString() : input.url;

      if (url.includes("/api/proxy/health/ready")) {
        return new Response(
          JSON.stringify({
            status: "Degraded",
            entries: [{ name: "data_archival", status: "Healthy" }],
          }),
          { status: 200 },
        );
      }

      return new Response("not found", { status: 404 });
    }) as unknown as typeof fetch;

    renderWithOperatorQuery(<SystemHealthStatusStrip />);

    await waitFor(() => {
      expect(screen.getByTestId("command-center-health-card")).toBeInTheDocument();
    });
    expect(screen.getByText(/platform services:/i)).toBeInTheDocument();
  });

  it.each(["Degraded", "Unhealthy"])(
    "shows the %s report from HTTP 503 without making the same read available to a success-only observer",
    async (status) => {
      globalThis.fetch = vi.fn(async () => Response.json(
        { status, entries: [{ name: "data_archival", status }] },
        { status: 503 },
      ));

      renderWithOperatorQuery(<><SuccessOnlyReadinessObserver /><SystemHealthStatusStrip /></>);

      expect(await screen.findByTestId("command-center-health-card")).toHaveTextContent(`Platform services: ${status}`);
      expect(screen.getByLabelText("Success-only probe")).toHaveTextContent("unavailable");
      expect(globalThis.fetch).toHaveBeenCalledTimes(1);
    },
  );

  it.each([
    { status: "Unhealthy", archival: "Healthy", visibleText: "Unhealthy" },
    { status: "Healthy", archival: "Unhealthy", visibleText: /^Unhealthy\b/i },
  ])("does not hide readiness when either source is unhealthy: %j", async ({ status, archival, visibleText }) => {
    globalThis.fetch = vi.fn(async () => new Response(JSON.stringify({
      status,
      entries: [{ name: "data_archival", status: archival }],
    }), { status: 200 }));

    renderWithOperatorQuery(<SystemHealthStatusStrip />);

    expect(await screen.findByText(visibleText)).toBeInTheDocument();
    expect(screen.getByTestId("command-center-health-card")).toBeInTheDocument();
  });

  it("hides the strip when readiness is fully healthy", async () => {
    renderWithOperatorQuery(<SystemHealthStatusStrip />);

    await waitFor(() => {
      expect(globalThis.fetch).toHaveBeenCalled();
    });

    expect(screen.queryByTestId("command-center-health-card")).not.toBeInTheDocument();
  });

  it("shows data_archival status from readiness payload when archival needs attention", async () => {
    globalThis.fetch = vi.fn(async (input: RequestInfo | URL) => {
      const url = typeof input === "string" ? input : input instanceof URL ? input.toString() : input.url;

      if (url.includes("/api/proxy/health/ready")) {
        return new Response(
          JSON.stringify({
            status: "Healthy",
            entries: [{ name: "data_archival", status: "Degraded" }],
          }),
          { status: 200 },
        );
      }

      return new Response("not found", { status: 404 });
    }) as unknown as typeof fetch;

    renderWithOperatorQuery(<SystemHealthStatusStrip />);

    await waitFor(() => {
      expect(screen.getByTestId("command-center-data-archival-health")).toBeInTheDocument();
    });
    expect(screen.getByText(/retention history:/i)).toBeInTheDocument();
  });

  it("shows explicit warning label when data_archival is Degraded", async () => {
    globalThis.fetch = vi.fn(async (input: RequestInfo | URL) => {
      const url = typeof input === "string" ? input : input instanceof URL ? input.toString() : input.url;

      if (url.includes("/api/proxy/health/ready")) {
        return new Response(
          JSON.stringify({
            status: "Degraded",
            entries: [{ name: "data_archival", status: "Degraded" }],
          }),
          { status: 200 },
        );
      }

      return new Response("not found", { status: 404 });
    }) as unknown as typeof fetch;

    renderWithOperatorQuery(<SystemHealthStatusStrip />);

    await waitFor(() => {
      expect(screen.getByText(/\(warning\)/i)).toBeInTheDocument();
    });
  });
});
