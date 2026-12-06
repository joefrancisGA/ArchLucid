import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { OperatorHomeFeaturedSamplePickerDialog } from "./OperatorHomeFeaturedSamplePickerDialog";

const api = vi.hoisted(() => ({ list: vi.fn(), save: vi.fn() }));
vi.mock("@/lib/fetch-tenant-homepage-settings-client", () => ({
  fetchFeaturedCompletedSampleCandidatesClient: api.list,
  putTenantHomepageSettingsClient: api.save,
}));

function renderPicker() {
  const onOpenChange = vi.fn();
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } });
  render(<QueryClientProvider client={client}>
    <OperatorHomeFeaturedSamplePickerDialog open onOpenChange={onOpenChange} />
  </QueryClientProvider>);
  return onOpenChange;
}

describe("Home featured sample picker", () => {
  beforeEach(() => {
    api.list.mockReset();
    api.save.mockReset();
    api.list.mockResolvedValue(["one", "two"].map((id) => ({
      runId: id,
      reviewTitle: `Review ${id}`,
      architectureName: "Preview project",
      completedUtc: "2026-01-01T00:00:00Z",
    })));
  });

  it("locks all choice buttons while a save is pending", async () => {
    let finish!: (value: unknown) => void;
    api.save.mockReturnValue(new Promise((resolve) => { finish = resolve; }));
    const onOpenChange = renderPicker();
    const first = await screen.findByTestId("operator-home-featured-sample-option-one");
    const second = screen.getByTestId("operator-home-featured-sample-option-two");
    fireEvent.click(first);

    expect(first).toBeDisabled();
    expect(second).toBeDisabled();
    fireEvent.click(second);
    await waitFor(() => expect(api.save).toHaveBeenCalledExactlyOnceWith({ selectedRunId: "one" }));

    await act(async () => finish({ selectedRunId: "one" }));
    await waitFor(() => expect(onOpenChange).toHaveBeenCalledWith(false));
  });

  it("shows a save failure and lets the operator retry the same choice", async () => {
    api.save.mockRejectedValueOnce(new Error("Save unavailable")).mockResolvedValueOnce({ selectedRunId: "one" });
    const onOpenChange = renderPicker();
    const first = await screen.findByTestId("operator-home-featured-sample-option-one");
    fireEvent.click(first);

    expect(await screen.findByRole("alert")).toHaveTextContent(/could not save/i);
    expect(first).toBeEnabled();
    expect(onOpenChange).not.toHaveBeenCalledWith(false);

    fireEvent.click(first);
    await waitFor(() => expect(onOpenChange).toHaveBeenCalledWith(false));
    expect(api.save).toHaveBeenCalledTimes(2);
  });
});
