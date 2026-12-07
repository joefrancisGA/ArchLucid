import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

const hoistedAdminHealthLoad = vi.hoisted(() => ({ demo: false }));

vi.mock("./_sections/load-admin-health-page-data", () => ({
  loadAdminHealthPageData: () => Promise.resolve(hoistedAdminHealthLoad),
}));

import AdminHealthPage from "./page";

function jsonResponse(data: unknown, status = 200) {
  return new Response(JSON.stringify(data), { status, headers: { "Content-Type": "application/json" } });
}

describe("AdminHealthPage", () => {
  it("renders readiness entries from /health/ready", async () => {
    const fetchMock = vi.fn(
      async (url: string | URL) => {
        const s = String(url);
        if (s.includes("health/ready")) {
          return jsonResponse({
            status: "Healthy",
            entries: [{ name: "database", status: "Healthy", durationMs: 12.3 }],
          });
        }
        if (s.includes("/version")) {
          return jsonResponse({ informationalVersion: "1.0.0+abc", commitSha: "abc123" });
        }
        if (s.includes("/api/proxy/health/diagnostics")) {
          return jsonResponse({ status: "Healthy", entries: [] });
        }
        if (s.includes("operator-task-success-rates")) {
          return jsonResponse({
            windowNote: "n",
            firstRunCommittedTotal: 1,
            firstSessionCompletedTotal: 1,
            firstRunCommittedPerSessionRatio: 1,
          });
        }
        return new Response("n", { status: 404 });
      },
    );
    vi.stubGlobal("fetch", fetchMock);
    const page = await AdminHealthPage();

    render(page);
    expect(await screen.findByTestId("admin-health-ready-table")).toBeInTheDocument();
    expect(screen.getByTestId("admin-health-sources")).toBeInTheDocument();
    expect(screen.queryByTestId("admin-health-claim-discipline")).not.toBeInTheDocument();
    fireEvent.click(await screen.findByText(/Show all 1 check/i));
    expect(await screen.findByText("Primary database")).toBeInTheDocument();
    const technicalDetails = screen.getByTestId("health-check-technical-database");

    fireEvent.click(technicalDetails.querySelector("summary")!);
    expect(await within(technicalDetails).findByText("12 ms")).toBeInTheDocument();
    vi.unstubAllGlobals();
  });

  it.each([200, 503])("shows Degraded when overall readiness status is Degraded (HTTP %i)", async (status) => {
    const fetchMock = vi.fn(
      async (url: string | URL) => {
        const s = String(url);
        if (s.includes("/health/ready")) {
          return jsonResponse({ status: "Degraded", entries: [{ name: "database", status: "Degraded" }] }, status);
        }
        if (s.includes("/version")) {
          return jsonResponse({});
        }
        if (s.includes("/api/proxy/health/diagnostics")) {
          return jsonResponse({ status: "Healthy", entries: [] });
        }
        if (s.includes("operator-task-success-rates")) {
          return jsonResponse({
            windowNote: "n",
            firstRunCommittedTotal: 0,
            firstSessionCompletedTotal: 0,
            firstRunCommittedPerSessionRatio: 0,
          });
        }
        return new Response("n", { status: 404 });
      },
    );
    vi.stubGlobal("fetch", fetchMock);
    const page = await AdminHealthPage();

    render(page);
    const badge = await screen.findByTestId("admin-health-overall-badge");
    await waitFor(() => expect(badge).toHaveTextContent(/degraded/i));
    expect(await screen.findByText("Primary database")).toBeInTheDocument();
    expect(screen.queryByText(/readiness check failed/i)).not.toBeInTheDocument();
    vi.unstubAllGlobals();
  });

  it.each([200, 503])("shows Unhealthy when overall readiness status is Unhealthy (HTTP %i)", async (status) => {
    const fetchMock = vi.fn(
      async (url: string | URL) => {
        const s = String(url);
        if (s.includes("/health/ready")) {
          return jsonResponse({ status: "Unhealthy", entries: [{ name: "database", status: "Unhealthy" }] }, status);
        }
        if (s.includes("/version")) {
          return jsonResponse({});
        }
        if (s.includes("/api/proxy/health/diagnostics")) {
          return new Response("forbidden", { status: 403 });
        }
        if (s.includes("operator-task-success-rates")) {
          return new Response("n", { status: 401 });
        }
        return new Response("n", { status: 404 });
      },
    );
    vi.stubGlobal("fetch", fetchMock);
    const page = await AdminHealthPage();

    render(page);
    const badge = await screen.findByTestId("admin-health-overall-badge");
    await waitFor(() => expect(badge).toHaveTextContent(/unhealthy/i));
    expect(await screen.findByText("Primary database")).toBeInTheDocument();
    expect(await screen.findByTestId("admin-health-circuit-note")).toHaveTextContent(/authenticated administrator session/i);
    expect(screen.queryByText(/readiness check failed/i)).not.toBeInTheDocument();
    vi.unstubAllGlobals();
  });

  it("notes auth when /health/diagnostics returns 401", async () => {
    const fetchMock = vi.fn(
      async (url: string | URL) => {
        const s = String(url);
        if (s.includes("/health/ready")) {
          return jsonResponse({ status: "Healthy", entries: [] });
        }
        if (s.includes("/version")) {
          return jsonResponse({});
        }
        if (s.includes("/api/proxy/health/diagnostics")) {
          return new Response("unauth", { status: 401 });
        }
        if (s.includes("operator-task-success-rates")) {
          return jsonResponse({
            windowNote: "n",
            firstRunCommittedTotal: 0,
            firstSessionCompletedTotal: 0,
            firstRunCommittedPerSessionRatio: 0,
          });
        }
        return new Response("n", { status: 404 });
      },
    );
    vi.stubGlobal("fetch", fetchMock);
    const page = await AdminHealthPage();

    render(page);
    expect(await screen.findByTestId("admin-health-circuit-note")).toHaveTextContent(/authenticated administrator session/i);
    vi.unstubAllGlobals();
  });

  it("renders operator task success rates table", async () => {
    const fetchMock = vi.fn(
      async (url: string | URL) => {
        const s = String(url);
        if (s.includes("/health/ready")) {
          return jsonResponse({ status: "Healthy", entries: [] });
        }
        if (s.includes("/version")) {
          return jsonResponse({});
        }
        if (s.includes("/api/proxy/health/diagnostics")) {
          return jsonResponse({
            status: "Healthy",
            totalDurationMs: 1,
            entries: [
              {
                name: "circuit_breakers",
                status: "Healthy",
                data: { gates: [{ name: "g1", state: "Closed", breakDurationSeconds: 20 }] },
              },
            ],
          });
        }
        if (s.includes("operator-task-success-rates")) {
          return jsonResponse({
            windowNote: "Process lifetime",
            firstRunCommittedTotal: 2,
            firstSessionCompletedTotal: 4,
            firstRunCommittedPerSessionRatio: 0.5,
          });
        }
        return new Response("n", { status: 404 });
      },
    );
    vi.stubGlobal("fetch", fetchMock);
    const page = await AdminHealthPage();

    render(page);
    const rates = await screen.findByTestId("admin-health-rates-table");
    expect(rates).toBeInTheDocument();
    expect(rates).toHaveTextContent("2");
    expect(rates).toHaveTextContent("4");
    vi.unstubAllGlobals();
  });

  it("hides raw version strings for internal e2e-style builds", async () => {
    const fetchMock = vi.fn(
      async (url: string | URL) => {
        const s = String(url);
        if (s.includes("health/ready")) {
          return jsonResponse({ status: "Healthy", entries: [] });
        }
        if (s.includes("/version")) {
          return jsonResponse({ informationalVersion: "e2e-screenshots", commitSha: "e2e000abc" });
        }
        if (s.includes("/api/proxy/health/diagnostics")) {
          return jsonResponse({ status: "Healthy", entries: [] });
        }
        if (s.includes("operator-task-success-rates")) {
          return jsonResponse({
            windowNote: "n",
            firstRunCommittedTotal: 0,
            firstSessionCompletedTotal: 0,
            firstRunCommittedPerSessionRatio: 0,
          });
        }
        return new Response("n", { status: 404 });
      },
    );
    vi.stubGlobal("fetch", fetchMock);
    const page = await AdminHealthPage();

    render(page);
    expect(await screen.findByTestId("admin-health-build-identity")).toHaveTextContent(/internal test identifiers/i);
    expect(screen.queryByText("e2e-screenshots")).toBeNull();
    vi.unstubAllGlobals();
  });

  it("refresh re-fetches", async () => {
    const fetchMock = vi.fn(
      async (url: string | URL) => {
        const s = String(url);
        if (s.includes("/health/ready")) {
          return jsonResponse({ status: "Healthy", entries: [] });
        }
        if (s.includes("/version")) {
          return jsonResponse({});
        }
        if (s.includes("/api/proxy/health/diagnostics")) {
          return jsonResponse({ status: "Healthy", entries: [] });
        }
        if (s.includes("operator-task-success-rates")) {
          return jsonResponse({
            windowNote: "n",
            firstRunCommittedTotal: 0,
            firstSessionCompletedTotal: 0,
            firstRunCommittedPerSessionRatio: 0,
          });
        }
        if (s.includes("config-lint")) {
          return jsonResponse({ checks: [] });
        }
        if (s.includes("configuration-health")) {
          return jsonResponse({ probes: [] });
        }
        return new Response("n", { status: 404 });
      },
    );
    vi.stubGlobal("fetch", fetchMock);
    const page = await AdminHealthPage();

    render(page);
    await waitFor(() => {
      expect(fetchMock.mock.calls.length).toBeGreaterThanOrEqual(6);
    });
    await waitFor(() => {
      expect(screen.getByTestId("admin-health-refresh")).not.toHaveAttribute("aria-busy", "true");
    });
    const before = fetchMock.mock.calls.length;
    fireEvent.click(await screen.findByTestId("admin-health-refresh"));
    await waitFor(
      () => {
        expect(fetchMock.mock.calls.length).toBeGreaterThan(before);
      },
      { timeout: 5000 },
    );
    vi.unstubAllGlobals();
  });
});
