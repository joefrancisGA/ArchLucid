import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { recordAuditRecentSavedView } from "@/lib/audit-recent-saved-views";
import { AuditRecentSavedViewsChips } from "./AuditRecentSavedViewsChips";

const listOperatorSavedViewsMock = vi.fn();

vi.mock("@/lib/api/operator-saved-views", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/api/operator-saved-views")>();

  return {
    ...actual,
    listOperatorSavedViews: (...args: unknown[]) => listOperatorSavedViewsMock(...args),
  };
});

describe("AuditRecentSavedViewsChips", () => {
  it("omits chips when the saved view id no longer exists", async () => {
    recordAuditRecentSavedView({ viewId: "deleted-view", name: "Deleted filters" });
    recordAuditRecentSavedView({ viewId: "live-view", name: "Live filters" });

    listOperatorSavedViewsMock.mockResolvedValue([
      { id: "live-view", name: "Live filters", surface: "audit", payload: {} },
    ]);

    const onLoadView = vi.fn();
    render(<AuditRecentSavedViewsChips onLoadView={onLoadView} />);

    await waitFor(() => {
      expect(screen.getByTestId("audit-recent-saved-view-live-view")).toBeInTheDocument();
    });

    expect(screen.queryByTestId("audit-recent-saved-view-deleted-view")).toBeNull();

    fireEvent.click(screen.getByTestId("audit-recent-saved-view-live-view"));

    expect(onLoadView).toHaveBeenCalledWith(
      expect.objectContaining({ id: "live-view", name: "Live filters" }),
    );
  });
});