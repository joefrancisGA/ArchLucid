import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { AcceleratorCostGovernanceCloudPicker } from "@/components/accelerator/AcceleratorCostGovernanceCloudPicker";
import { ACCELERATOR_COST_GOVERNANCE_CLOUD_OPTIONS } from "@/lib/accelerator-chooser";

describe("AcceleratorCostGovernanceCloudPicker", () => {
  it("applies visible focus ring classes to cloud option labels", () => {
    render(
      <AcceleratorCostGovernanceCloudPicker
        selectedPackId="azure-cost-governance"
        onSelectedPackIdChange={() => undefined}
        optionTestIdPrefix="test-cloud"
      />,
    );

    const azureOption = screen.getByTestId("test-cloud-azure-cost-governance");

    expect(azureOption.className).toContain("has-[:focus-visible]:outline");
    expect(azureOption.className).toContain("has-[:focus-visible]:outline-[var(--al-accent-border-focus)]");
  });

  it("renders all cloud pack options and marks the selected pack", () => {
    render(
      <AcceleratorCostGovernanceCloudPicker
        selectedPackId="azure-cost-governance"
        onSelectedPackIdChange={() => undefined}
        optionTestIdPrefix="test-cloud"
        pickerTestId="test-picker"
      />,
    );

    expect(screen.getByTestId("test-picker")).toBeInTheDocument();
    for (const option of ACCELERATOR_COST_GOVERNANCE_CLOUD_OPTIONS) {
      expect(screen.getByTestId(`test-cloud-${option.packId}`)).toHaveTextContent(option.cloudLabel);
    }

    const azureRadio = screen.getByRole("radio", { name: "Azure" });
    expect(azureRadio).toBeChecked();
    expect(screen.getByTestId("test-cloud-azure-cost-governance").querySelector("svg")).not.toBeNull();
  });

  it("notifies parent when a different cloud pack is chosen", () => {
    const onSelectedPackIdChange = vi.fn();

    render(
      <AcceleratorCostGovernanceCloudPicker
        selectedPackId="azure-cost-governance"
        onSelectedPackIdChange={onSelectedPackIdChange}
        optionTestIdPrefix="test-cloud"
      />,
    );

    fireEvent.click(screen.getByRole("radio", { name: "AWS" }));

    expect(onSelectedPackIdChange).toHaveBeenCalledWith("aws-cost-governance");
  });
});
