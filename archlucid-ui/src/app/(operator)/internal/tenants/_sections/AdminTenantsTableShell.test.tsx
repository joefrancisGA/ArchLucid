import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { AdminTenantsTableShell } from "./AdminTenantsTableShell";

describe("AdminTenantsTableShell (ASPECTS-FE-D-44165)", () => {
  it("shows skeleton rows during initial load when the tenant list is empty", () => {
    render(
      <AdminTenantsTableShell
        sortedItems={[]}
        loading
        mutatingId={null}
        onShutOff={vi.fn()}
        onTurnOn={vi.fn()}
      />,
    );

    expect(screen.getByText("Loading tenants…")).toBeInTheDocument();
    expect(screen.getAllByTestId("admin-tenants-table-skeleton-row").length).toBeGreaterThan(0);
    expect(screen.queryByText("No tenants registered yet.")).not.toBeInTheDocument();
  });
});