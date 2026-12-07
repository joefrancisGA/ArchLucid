import { render, screen, waitFor, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { AzureCloudConnectionRolesTable } from "@/components/help/AzureCloudConnectionRolesTable";
import { formatAzurePermissionRequirementLabel } from "@/lib/azure-cloud-connection-permissions-manifest";

const navigation = vi.hoisted(() => ({
  search: new URLSearchParams(),
  router: { replace: vi.fn() },
}));

vi.mock("next/navigation", () => ({
  usePathname: () => "/help/azure-permissions",
  useRouter: () => navigation.router,
  useSearchParams: () => navigation.search,
}));

describe("AzureCloudConnectionRolesTable", () => {
  it("renders summary rows without expanded details when expandedDetails is false", () => {
    render(<AzureCloudConnectionRolesTable expandedDetails={false} testId="azure-roles-table-test" />);

    const table = screen.getByTestId("azure-roles-table-test");
    expect(within(table).getByText(formatAzurePermissionRequirementLabel("required"))).toBeInTheDocument();
    expect(within(table).queryByText(/Capabilities enabled/i)).toBeNull();
  });

  it("renders expandable role details when expandedDetails is true", () => {
    render(<AzureCloudConnectionRolesTable expandedDetails testId="azure-roles-table-expanded-test" />);

    const table = screen.getByTestId("azure-roles-table-expanded-test");
    expect(within(table).getAllByText(/Capabilities enabled/i).length).toBeGreaterThan(0);
  });

  it("ignores invalid helpAzureRoleDetailsKey values and clears them from the URL (ASPECTS-FE-D-46027)", async () => {
    navigation.search = new URLSearchParams("helpAzureRoleDetailsKey=contributor");
    navigation.router.replace.mockClear();

    render(<AzureCloudConnectionRolesTable expandedDetails testId="azure-roles-invalid-key-test" />);

    await waitFor(() => {
      expect(navigation.router.replace).toHaveBeenCalledWith("/help/azure-permissions", { scroll: false });
    });
  });
});
