import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { SecureNowScenarioWalksPageView } from "./SecureNowScenarioWalksPageView";

vi.mock("@/hooks/use-securenow-collection-setup-input", () => ({
  useSecureNowCollectionSetupInput: () => ({
    collectionInput: {
      hasConfiguredProvider: true,
      azureSubscriptionIdsPresent: true,
      hasSuccessfulPull: true,
    },
    isPending: false,
    isError: false,
  }),
  resolveSecureNowHomeCollectionSetupFallbackInput: () => ({
    hasConfiguredProvider: true,
    azureSubscriptionIdsPresent: true,
    hasSuccessfulPull: true,
  }),
}));

vi.mock("@/hooks/use-securenow-successful-capture-count", () => ({
  useSecureNowSuccessfulCaptureCount: () => 1,
}));

vi.mock("@/hooks/use-latest-snapshot-capture-partial", () => ({
  useLatestSnapshotCaptureIsPartial: () => false,
}));

vi.mock("@/hooks/use-latest-partial-capture-snapshot-id", () => ({
  useLatestPartialCaptureSnapshotId: () => null,
}));

vi.mock("@/hooks/use-securenow-partial-capture-return-path", () => ({
  useSecureNowPartialCaptureReturnPath: () => "/administration/securenow-scenario-walks",
}));

describe("SecureNowScenarioWalksPageView", () => {
  it("lists eight scenarios and links fixture paths to the public sample", () => {
    render(<SecureNowScenarioWalksPageView />);

    expect(screen.getByTestId("securenow-scenario-walks-page")).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "Eight scenarios" })).toBeInTheDocument();
    expect(screen.getByText("fixture-path-02")).toBeInTheDocument();
    expect(screen.getByText("fixture-path-03")).toBeInTheDocument();
    expect(screen.getByText("fixture-path-04")).toBeInTheDocument();
    expect(screen.getByTestId("securenow-scenario-walks-time-to-value-next-step")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Open fixture-path-02 on the public sample" })).toHaveAttribute(
      "href",
      "/securenow-sample#fixture-path-02",
    );
    expect(screen.getByRole("link", { name: "Open fixture-path-03 on the public sample" })).toHaveAttribute(
      "href",
      "/securenow-sample#fixture-path-03",
    );
    expect(screen.getByRole("link", { name: "Open fixture-path-04 on the public sample" })).toHaveAttribute(
      "href",
      "/securenow-sample#fixture-path-04",
    );
  });
});
