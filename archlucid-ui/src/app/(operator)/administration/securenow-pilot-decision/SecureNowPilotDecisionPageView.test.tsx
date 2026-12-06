import { act, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { SECURENOW_DECISION_CYCLE_LOG_PATH } from "@/lib/product-line/securenow-pilot-decision-copy";

import { SecureNowPilotDecisionPageView } from "./SecureNowPilotDecisionPageView";

const { load, persist } = vi.hoisted(() => ({ load: vi.fn(), persist: vi.fn() }));
let searchParams = new URLSearchParams();
vi.mock("@/lib/product-line/securenow-pilot-disposition-sync", () => ({
  loadSecureNowPilotDispositionForPath: load,
  persistSecureNowPilotDispositionForPath: persist,
}));

vi.mock("next/navigation", () => ({
  usePathname: () => "/administration/securenow-pilot-decision",
  useSearchParams: () => searchParams,
}));

describe("SecureNow pilot decision preparation page", () => {
  afterEach(() => {
    searchParams = new URLSearchParams();
    load.mockReset();
    persist.mockReset();
  });

  it("blocks another audited save until the current submission settles", async () => {
    const pending = Promise.withResolvers<
      import("@/lib/product-line/securenow-pilot-disposition-sync").SecureNowPilotDispositionPersistOutcome
    >();
    searchParams = new URLSearchParams("pathId=test-path");
    load.mockResolvedValue(null);
    persist
      .mockReturnValueOnce(pending.promise)
      .mockResolvedValue({ status: "saved", tenantAuditRecorded: true, recordedUtc: null });
    await act(async () => { render(<SecureNowPilotDecisionPageView />); });
    fireEvent.change(screen.getByLabelText("Path disposition outcome"), { target: { value: "Proceed" } });
    fireEvent.change(screen.getByLabelText("Path disposition rationale"), { target: { value: "Decision recorded." } });

    const button = screen.getByRole("button", { name: "Save path disposition" });
    fireEvent.click(button);
    fireEvent.click(button);
    expect(persist).toHaveBeenCalledTimes(1);
    expect(button).toBeDisabled();

    await act(async () => { pending.resolve({ status: "saved", tenantAuditRecorded: true, recordedUtc: "2026-12-06T12:00:00Z" }); });
    expect(button).toBeEnabled();

    await act(async () => { fireEvent.click(button); });
    expect(persist).toHaveBeenCalledTimes(2);
    expect(persist).toHaveBeenLastCalledWith("test-path", { outcome: "Proceed", rationale: "Decision recorded." });
  });

  it("does not carry a different path's disposition or delayed save receipt into a new path", async () => {
    const pendingSave = Promise.withResolvers<{ status: string; recordedUtc: string }>();
    load.mockResolvedValue(null);
    persist.mockReturnValue(pendingSave.promise);
    searchParams = new URLSearchParams("pathId=first-path");
    const { rerender } = render(<SecureNowPilotDecisionPageView />);
    await waitFor(() => expect(load).toHaveBeenCalledWith("first-path"));

    fireEvent.change(screen.getByLabelText("Path disposition outcome"), { target: { value: "Proceed" } });
    fireEvent.change(screen.getByLabelText("Path disposition rationale"), { target: { value: "First path rationale" } });
    fireEvent.click(screen.getByRole("button", { name: "Save path disposition" }));
    expect(persist).toHaveBeenCalledWith("first-path", { outcome: "Proceed", rationale: "First path rationale" });

    searchParams = new URLSearchParams("pathId=second-path");
    rerender(<SecureNowPilotDecisionPageView />);
    await act(async () => {
      pendingSave.resolve({ status: "saved", recordedUtc: "2026-12-05T13:00:00Z" });
    });

    await waitFor(() => {
      expect(screen.getByLabelText("Path disposition outcome")).toHaveValue("");
      expect(screen.getByLabelText("Path disposition rationale")).toHaveValue("");
      expect(screen.queryByTestId("securenow-pilot-decision-saved-disposition")).not.toBeInTheDocument();
      expect(screen.queryByTestId("securenow-pilot-decision-tenant-audit-saved")).not.toBeInTheDocument();
    });
  });

  it("renders the human close path and all three outcomes", () => {
    render(<SecureNowPilotDecisionPageView />);

    expect(screen.getByTestId("securenow-pilot-decision-page")).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "Pilot decision preparation" })).toBeInTheDocument();
    expect(screen.getByText(/Confirm the sponsor/)).toBeInTheDocument();
    expect(screen.getByText(/Proceed to commercial discussion is a human decision/)).toBeInTheDocument();
    expect(screen.getByText(/Extend with bounded scope names/)).toBeInTheDocument();
    expect(screen.getByText(/Stop preserves the evidence/)).toBeInTheDocument();
    expect(screen.getByTestId("securenow-decision-cycle")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Qualify" })).toHaveAttribute(
      "href",
      "/administration/securenow-first-hour",
    );
    expect(screen.getByRole("link", { name: "Scope" })).toHaveAttribute(
      "href",
      "/integrations/cloud-connections",
    );
    expect(screen.getByRole("link", { name: "Review" })).toHaveAttribute(
      "href",
      "/security/remediation-factory",
    );
    expect(screen.getByRole("link", { name: "Decide change" })).toHaveAttribute(
      "href",
      "/administration/securenow-pilot-decision#securenow-pilot-decision-outcomes-heading",
    );
    expect(screen.getByRole("link", { name: "Verify" })).toHaveAttribute(
      "href",
      "/security/remediation-instances",
    );
    expect(screen.getByRole("link", { name: "Close" })).toHaveAttribute(
      "href",
      SECURENOW_DECISION_CYCLE_LOG_PATH,
    );
    expect(screen.getByRole("link", { name: "Decision cycle log" })).toHaveAttribute(
      "href",
      SECURENOW_DECISION_CYCLE_LOG_PATH,
    );
    expect(screen.getByRole("link", { name: "Read the sponsor-facing decision path" })).toHaveAttribute(
      "href",
      "/why-securenow#pilot-decision",
    );
    expect(screen.getByTestId("securenow-beta-sku-contents-section")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Signed-in quote packet" })).toHaveAttribute(
      "href",
      "/administration/securenow-quote-packet",
    );
  });

  it("shows commercial index when Proceed is selected", () => {
    render(<SecureNowPilotDecisionPageView />);

    fireEvent.change(screen.getByLabelText("Path disposition outcome"), { target: { value: "Proceed" } });

    const commercial = screen.getByTestId("securenow-pilot-decision-proceed-commercial");
    expect(commercial).toBeInTheDocument();
    expect(within(commercial).getByRole("link", { name: "Open quote packet (SN-EVAL)" })).toHaveAttribute(
      "href",
      "/administration/securenow-quote-packet",
    );
    expect(within(commercial).getByRole("link", { name: "Reviewer packet procurement index" })).toHaveAttribute(
      "href",
      "/administration/securenow-reviewer-packet#procurement-index",
    );
    expect(within(screen.getByTestId("securenow-pilot-decision-quote-packet-static")).getByRole("link")).toHaveAttribute(
      "href",
      "/administration/securenow-quote-packet",
    );
  });

  it("shows synthetic ROI rehearsal when Extend is selected", () => {
    render(<SecureNowPilotDecisionPageView />);

    fireEvent.change(screen.getByLabelText("Path disposition outcome"), { target: { value: "Extend" } });

    expect(screen.getByTestId("securenow-pilot-decision-extend-roi")).toBeInTheDocument();
    expect(screen.getByTestId("securenow-pilot-decision-synthetic-roi")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Open investigation effort worksheet" })).toHaveAttribute(
      "href",
      "/administration/securenow-investigation-effort",
    );
  });

  it("keeps billing, beta and ROI claims out of the preparation page", () => {
    const { container } = render(<SecureNowPilotDecisionPageView />);
    const text = container.textContent ?? "";

    expect(text).toMatch(/NO_GO/);
    expect(text).not.toMatch(/\$/);
    expect(text).not.toMatch(/calculates ROI/i);
    expect(text).not.toMatch(/guaranteed savings/i);
    expect(text).not.toMatch(/SOC 2 certified/i);
  });
});
