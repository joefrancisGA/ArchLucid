import { render, screen } from "@testing-library/react";
import { FormProvider, useForm } from "react-hook-form";
import { describe, expect, it } from "vitest";

import { WizardStepCloudInventoryContext } from "@/components/wizard/steps/WizardStepCloudInventoryContext";
import { buildDefaultWizardValues, type WizardFormValues } from "@/lib/wizard-schema";

function Harness(): React.JSX.Element {
  const form = useForm<WizardFormValues>({ defaultValues: buildDefaultWizardValues() });

  return (
    <FormProvider {...form}>
      <WizardStepCloudInventoryContext pendingFile={null} onPendingFileChange={() => undefined} />
    </FormProvider>
  );
}

describe("WizardStepCloudInventoryContext", () => {
  it("is clearly optional and cloud-neutral before a target is selected", () => {
    render(<Harness />);

    expect(screen.getByTestId("wizard-cloud-inventory-context")).toBeInTheDocument();
    expect(screen.getByTestId("wizard-cloud-inventory-toggle")).toHaveTextContent("optional");
    expect(screen.getByTestId("wizard-cloud-inventory-toggle")).toHaveTextContent("Add cloud inventory ZIP");
  });
});