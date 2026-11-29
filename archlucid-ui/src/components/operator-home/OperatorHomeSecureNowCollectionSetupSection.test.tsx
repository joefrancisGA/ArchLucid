import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { OperatorHomeSecureNowCollectionSetupSection } from "./OperatorHomeSecureNowCollectionSetupSection";

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: "security" as const }),
}));

const mockUseSecureNowCollectionSetupInput = vi.fn(() => ({
  collectionInput: {
    hasConfiguredProvider: true,
    azureSubscriptionIdsPresent: true,
    hasSuccessfulPull: false,
  },
  isPending: false,
  isError: false,
}));

vi.mock("@/hooks/use-securenow-collection-setup-input", () => ({
  useSecureNowCollectionSetupInput: () => mockUseSecureNowCollectionSetupInput(),
}));

describe("OperatorHomeSecureNowCollectionSetupSection", () => {
  it("renders collection setup when incomplete", () => {
    render(<OperatorHomeSecureNowCollectionSetupSection />);

    expect(screen.getByTestId("operator-home-securenow-collection-setup")).toBeInTheDocument();
    expect(screen.getByTestId("operator-home-collection-setup")).toBeInTheDocument();
    expect(screen.getByTestId("securenow-beta-sku-contents-section")).toBeInTheDocument();
  });

  it.each([
    { isPending: true, isError: false, statusTestId: "operator-home-collection-setup-loading" },
    { isPending: false, isError: true, statusTestId: "operator-home-collection-setup-unreachable" },
  ])("names the collection setup region without the status heading (%j)", ({ isPending, isError, statusTestId }) => {
    mockUseSecureNowCollectionSetupInput.mockReturnValueOnce({
      ...mockUseSecureNowCollectionSetupInput(),
      isPending,
      isError,
    });

    render(<OperatorHomeSecureNowCollectionSetupSection />);

    const region = screen.getByRole("region", { name: "Collection setup" });
    expect(region).toHaveAttribute("data-testid", "operator-home-securenow-collection-setup");
    expect(screen.getByTestId(statusTestId)).toBeInTheDocument();
  });

  it("renders nothing when collection setup is complete", () => {
    mockUseSecureNowCollectionSetupInput.mockReturnValueOnce({
      collectionInput: {
        hasConfiguredProvider: true,
        azureSubscriptionIdsPresent: true,
        hasSuccessfulPull: true,
      },
      isPending: false,
      isError: false,
    });

    render(<OperatorHomeSecureNowCollectionSetupSection />);

    expect(screen.queryByTestId("operator-home-securenow-collection-setup")).not.toBeInTheDocument();
  });
});
