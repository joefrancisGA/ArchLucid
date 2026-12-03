import { zodResolver } from "@hookform/resolvers/zod";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { FormProvider, useForm } from "react-hook-form";
import { describe, expect, it, vi } from "vitest";

import { ApiRequestError } from "@/lib/api-request-error";
import { BUYER_START_ARCHITECTURE_REVIEW_CTA } from "@/lib/buyer/buyer-polish-copy";
import { GUIDED_INTAKE_CREATION_SYSTEM_NAME_LABEL } from "@/lib/guided-intake-copy";
import { buildDefaultWizardValues, wizardFormSchema, type WizardFormValues } from "@/lib/wizard-schema";

const createRun = vi.fn();

vi.mock("@/lib/api", () => ({
  createArchitectureRun: (...args: unknown[]) => createRun(...args),
}));

vi.mock("@/lib/first-tenant-funnel-telemetry", () => ({
  recordFirstTenantFunnelEvent: vi.fn(),
}));

vi.mock("@/lib/toast", () => ({
  showSuccess: vi.fn(),
  showError: vi.fn(),
}));

import { REVIEW_START_STEP_VALIDATION_MESSAGE } from "@/lib/review-start-progress-copy";

import { showError } from "@/lib/toast";

import { QuickStartWizard } from "./QuickStartWizard";

function Harness() {
  const form = useForm<WizardFormValues>({
    resolver: zodResolver(wizardFormSchema),
    defaultValues: buildDefaultWizardValues(),
    mode: "onBlur",
  });

  return (
    <FormProvider {...form}>
      <QuickStartWizard
        llmBudgetStatus={null}
        blocksLlmExecution={false}
        onRunCreated={() => {
          /* test double */
        }}
      />
    </FormProvider>
  );
}

describe("QuickStartWizard", () => {
  it("shows three steps and submits createArchitectureRun with valid payload", async () => {
    createRun.mockResolvedValue({ run: { runId: "quick-run-1" } });

    render(<Harness />);

    expect(screen.getByTestId("quick-start-progress")).toHaveTextContent(/step 1 of 3/i);

    const system = screen.getByLabelText(GUIDED_INTAKE_CREATION_SYSTEM_NAME_LABEL);
    fireEvent.change(system, { target: { value: "MyRetailApp" } });

    fireEvent.click(screen.getByRole("button", { name: "Next" }));

    await waitFor(() => {
      expect(screen.getByTestId("quick-start-progress")).toHaveTextContent(/step 2 of 3/i);
    });

    const desc = screen.getByLabelText("Description");
    fireEvent.change(desc, {
      target: {
        value:
          "Ten char min: design a secure retail API on Azure with SQL, Redis, and App Service for the pilot scope.",
      },
    });

    fireEvent.click(screen.getByRole("button", { name: "Next" }));

    await waitFor(() => {
      expect(screen.getByTestId("quick-start-progress")).toHaveTextContent(/step 3 of 3/i);
      expect(screen.getByText("Confirm defaults and create the request")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole("button", { name: BUYER_START_ARCHITECTURE_REVIEW_CTA }));

    await waitFor(() => {
      expect(createRun).toHaveBeenCalled();
    });

    const body = createRun.mock.calls[0][0] as { systemName: string; description: string };
    expect(body.systemName).toBe("MyRetailApp");
    expect(body.description.length).toBeGreaterThanOrEqual(10);
  });

  it("applies a review template to description and system name on step 2", async () => {
    createRun.mockResolvedValue({ run: { runId: "quick-run-2" } });

    render(<Harness />);

    fireEvent.change(screen.getByLabelText(GUIDED_INTAKE_CREATION_SYSTEM_NAME_LABEL), { target: { value: "IgnoredAfterTemplate" } });
    fireEvent.click(screen.getByRole("button", { name: "Next" }));

    await waitFor(() => {
      expect(screen.getByTestId("quick-start-progress")).toHaveTextContent(/step 2 of 3/i);
    });

    fireEvent.click(screen.getByTestId("quick-start-template-cloud-migration-assessment"));

    const desc = screen.getByLabelText("Description") as HTMLTextAreaElement;
    expect(desc.value).toContain("brownfield .NET monolith");

    fireEvent.click(screen.getByRole("button", { name: "Next" }));

    await waitFor(() => {
      expect(screen.getByTestId("quick-start-progress")).toHaveTextContent(/step 3 of 3/i);
      expect(screen.getByText("Confirm defaults and create the request")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole("button", { name: BUYER_START_ARCHITECTURE_REVIEW_CTA }));

    await waitFor(() => {
      expect(createRun).toHaveBeenCalled();
    });

    const body = createRun.mock.calls[0][0] as { systemName: string; description: string };
    expect(body.systemName).toBe("CloudMigrationAssessment");
    expect(body.description).toContain("brownfield .NET monolith");
  });

  it("keeps the system name editable after switching presets with the identity step mounted", async () => {
    render(<Harness />);

    const getNameInput = () => screen.getByLabelText(GUIDED_INTAKE_CREATION_SYSTEM_NAME_LABEL);

    expect(getNameInput()).toHaveValue("CustomerWebApp");

    fireEvent.click(screen.getByRole("combobox", { name: "Starter profile" }));
    fireEvent.click(screen.getByRole("option", { name: "Modernize legacy system" }));

    await waitFor(() => {
      expect(getNameInput()).toHaveValue("LegacyModernization");
    });

    const editedName = "CustomLegacyBillingService";
    fireEvent.input(getNameInput(), { target: { value: editedName } });
    expect(getNameInput()).toHaveValue(editedName);
    expect(screen.getByText(`${editedName.length} characters (minimum 2)`)).toBeVisible();
  });

  it("shows OperatorApiProblem on submit when API returns structured failure", async () => {
    createRun.mockRejectedValue(
      new ApiRequestError("Not permitted", {
        problem: {
          title: "Forbidden",
          detail: "Role cannot create runs",
          errorCode: "VALIDATION_FAILED",
        },
        correlationId: "corr-quick-1",
        httpStatus: 403,
      }),
    );

    render(<Harness />);

    fireEvent.change(screen.getByLabelText(GUIDED_INTAKE_CREATION_SYSTEM_NAME_LABEL), { target: { value: "MyRetailApp" } });
    fireEvent.click(screen.getByRole("button", { name: "Next" }));

    await waitFor(() => {
      expect(screen.getByTestId("quick-start-progress")).toHaveTextContent(/step 2 of 3/i);
    });

    fireEvent.change(screen.getByLabelText("Description"), {
      target: { value: "Ten char min: long enough brief for validation." },
    });
    fireEvent.click(screen.getByRole("button", { name: "Next" }));

    await waitFor(() => {
      expect(screen.getByTestId("quick-start-progress")).toHaveTextContent(/step 3 of 3/i);
      expect(screen.getByText("Confirm defaults and create the request")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole("button", { name: BUYER_START_ARCHITECTURE_REVIEW_CTA }));

    await waitFor(() => {
      expect(screen.getByTestId("quick-start-submit-error")).toBeInTheDocument();
    });

    expect(screen.getByText("Role cannot create reviews")).toBeInTheDocument();
    expect(screen.getByText(/corr-quick-1/)).toBeInTheDocument();
  });

  it("surfaces step validation inline without toast (TB-2113)", async () => {
    render(<Harness />);

    fireEvent.change(screen.getByLabelText(GUIDED_INTAKE_CREATION_SYSTEM_NAME_LABEL), { target: { value: "" } });
    fireEvent.click(screen.getByRole("button", { name: "Next" }));

    await waitFor(() => {
      expect(screen.getByTestId("quick-start-validation-error")).toHaveTextContent(
        REVIEW_START_STEP_VALIDATION_MESSAGE,
      );
    });

    expect(vi.mocked(showError)).not.toHaveBeenCalled();
  });
});
