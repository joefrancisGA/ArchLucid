import { fireEvent, render, screen, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { CloudPlatformScopePanel } from "@/components/preferences/CloudPlatformScopePanel";
import { PREFERENCES_CLOUD_PLATFORMS_EMPTY_SELECTION_MESSAGE } from "@/lib/cloud-platform-scope-copy";
import { DEFAULT_CLOUD_PLATFORM_SCOPE } from "@/lib/cloud-platform-scope-storage";

describe("CloudPlatformScopePanel", () => {
  it("blocks hiding the last visible provider", () => {
    const onScopeChange = vi.fn();

    render(
      <CloudPlatformScopePanel
        scope={{ ...DEFAULT_CLOUD_PLATFORM_SCOPE, aws: false, azure: false }}
        onScopeChange={onScopeChange}
        labelledById="preferences-cloud-platforms-heading"
      />,
    );

    fireEvent.click(screen.getByTestId("cloud-platform-scope-gcp"));
    expect(onScopeChange).not.toHaveBeenCalled();
    expect(screen.getByTestId("cloud-platform-scope-empty-selection")).toHaveTextContent(
      PREFERENCES_CLOUD_PLATFORMS_EMPTY_SELECTION_MESSAGE,
    );
    expect(screen.queryByTestId("cloud-platform-scope-show-all")).not.toBeInTheDocument();
  });

  it("renders scope panel chrome with labelled group for checkboxes", () => {
    render(
      <>
        <h2 id="preferences-cloud-platforms-heading">Cloud platforms</h2>
        <CloudPlatformScopePanel
          scope={DEFAULT_CLOUD_PLATFORM_SCOPE}
          onScopeChange={vi.fn()}
          labelledById="preferences-cloud-platforms-heading"
        />
      </>,
    );

    const panel = screen.getByTestId("cloud-platform-scope-panel");

    expect(panel).toHaveAttribute("aria-labelledby", "preferences-cloud-platforms-heading");
    expect(within(panel).getByRole("group", { name: "Cloud platforms" })).toBeInTheDocument();
  });
});
