import { renderHook, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import type { UseFormReset } from "react-hook-form";

import {
  restoreWizardFormWithDeeplinkPolicy,
  useNewRunWizardQueryPrefill,
} from "@/app/(operator)/architecture/reviews/new/use-new-run-wizard-query-prefill";
import { REVIEW_INTAKE_EXAMPLE_TEMPLATES } from "@/lib/operator/operator-home-example-request";
import type { WizardFormValues } from "@/lib/wizard-schema";

function buildParams(acceleratorPackId: string | null) {
  return {
    acceleratorPackId,
    baselineFirst: false,
    deeplinkPolicyPackId: null,
    exampleTemplate: null,
    presetDeeplinkPresetId: null,
    presetDeeplinkToken: null,
    reviewIntakeCloudProvider: null,
    zeroConfigDemo: false,
    zeroConfigSelection: { platform: "aws" as const, tier: "tier1" as const },
    featuredSampleRunId: null,
    followUpSourceRunId: null,
  };
}

describe("useNewRunWizardQueryPrefill", () => {
  it("applies accelerator prefill only once when goToStep identity changes", async () => {
    const reset = vi.fn<UseFormReset<WizardFormValues>>();
    const persistWizardMode = vi.fn();
    let goToStep = vi.fn();

    const { rerender } = renderHook(
      ({ stepGoTo }: { stepGoTo: (index: number) => void }) =>
        useNewRunWizardQueryPrefill({
          params: buildParams("ai-llm-workload"),
          stepIndex: 0,
          wizardMode: "full",
          reset,
          setValue: vi.fn(),
          goToStep: stepGoTo,
          persistWizardMode,
          onPendingEvidenceFileChange: vi.fn(),
          showToast: vi.fn(),
        }),
      {
        initialProps: { stepGoTo: goToStep },
      },
    );

    await waitFor(() => {
      expect(reset).toHaveBeenCalledTimes(1);
    });

    goToStep = vi.fn();
    rerender({ stepGoTo: goToStep });

    await waitFor(() => {
      expect(reset).toHaveBeenCalledTimes(1);
    });

    expect(goToStep).not.toHaveBeenCalled();
    expect(persistWizardMode).toHaveBeenCalledTimes(1);
  });

  it("resets the form when a second accelerator pack arrives on the same mount", async () => {
    const reset = vi.fn<UseFormReset<WizardFormValues>>();

    const { rerender } = renderHook(
      ({ packId }: { packId: string }) =>
        useNewRunWizardQueryPrefill({
          params: buildParams(packId),
          stepIndex: 0,
          wizardMode: "full",
          reset,
          setValue: vi.fn(),
          goToStep: vi.fn(),
          persistWizardMode: vi.fn(),
          onPendingEvidenceFileChange: vi.fn(),
          showToast: vi.fn(),
        }),
      { initialProps: { packId: "ai-llm-workload" } },
    );

    await waitFor(() => {
      expect(reset).toHaveBeenCalledWith(
        expect.objectContaining({ systemName: "Enterprise.Copilot.RagPlatform" }),
      );
    });

    reset.mockClear();
    rerender({ packId: "healthcare-data-workflow" });

    await waitFor(() => {
      expect(reset).toHaveBeenCalledWith(
        expect.objectContaining({ systemName: "Clinical.DataHub" }),
      );
    });
  });

  it("applies example template prefill once after full wizard reaches step 2", async () => {
    const exampleTemplate = REVIEW_INTAKE_EXAMPLE_TEMPLATES[0]!;
    const setValue = vi.fn();

    const { rerender } = renderHook(
      ({ stepIndex }: { stepIndex: number }) =>
        useNewRunWizardQueryPrefill({
          params: {
            ...buildParams(null),
            exampleTemplate,
          },
          stepIndex,
          wizardMode: "full",
          reset: vi.fn(),
          setValue,
          goToStep: vi.fn(),
          persistWizardMode: vi.fn(),
          onPendingEvidenceFileChange: vi.fn(),
          showToast: vi.fn(),
        }),
      { initialProps: { stepIndex: 0 } },
    );

    await waitFor(() => {
      expect(setValue).not.toHaveBeenCalled();
    });

    rerender({ stepIndex: 2 });

    await waitFor(() => {
      expect(setValue).toHaveBeenCalledWith("systemName", exampleTemplate.systemName, {
        shouldValidate: true,
        shouldDirty: true,
      });
      expect(setValue).toHaveBeenCalledWith("description", exampleTemplate.briefText, {
        shouldValidate: true,
        shouldDirty: true,
      });
    });

    rerender({ stepIndex: 2 });

    await waitFor(() => {
      expect(setValue).toHaveBeenCalledTimes(2);
    });
  });

  it("rewrites system name and description when a second example template arrives on step 2", async () => {
    const firstTemplate = REVIEW_INTAKE_EXAMPLE_TEMPLATES[0]!;
    const secondTemplate = REVIEW_INTAKE_EXAMPLE_TEMPLATES[1]!;
    const setValue = vi.fn();

    const { rerender } = renderHook(
      ({ exampleTemplate }) =>
        useNewRunWizardQueryPrefill({
          params: {
            ...buildParams(null),
            exampleTemplate,
          },
          stepIndex: 2,
          wizardMode: "full",
          reset: vi.fn(),
          setValue,
          goToStep: vi.fn(),
          persistWizardMode: vi.fn(),
          onPendingEvidenceFileChange: vi.fn(),
          showToast: vi.fn(),
        }),
      { initialProps: { exampleTemplate: firstTemplate } },
    );

    await waitFor(() => {
      expect(setValue).toHaveBeenCalledWith("systemName", firstTemplate.systemName, {
        shouldValidate: true,
        shouldDirty: true,
      });
    });

    setValue.mockClear();
    rerender({ exampleTemplate: secondTemplate });

    await waitFor(() => {
      expect(setValue).toHaveBeenCalledWith("systemName", secondTemplate.systemName, {
        shouldValidate: true,
        shouldDirty: true,
      });
      expect(setValue).toHaveBeenCalledWith("description", secondTemplate.briefText, {
        shouldValidate: true,
        shouldDirty: true,
      });
    });
  });

  it("applies zero-config demo prefill while wizard mode is still quick", async () => {
    const persistWizardMode = vi.fn();
    const onPendingEvidenceFileChange = vi.fn();
    const showToast = vi.fn();

    renderHook(() =>
      useNewRunWizardQueryPrefill({
        params: {
          ...buildParams(null),
          zeroConfigDemo: true,
          zeroConfigSelection: { platform: "aws", tier: "tier1" },
        },
        stepIndex: 0,
        wizardMode: "quick",
        reset: vi.fn(),
        setValue: vi.fn(),
        goToStep: vi.fn(),
        persistWizardMode,
        onPendingEvidenceFileChange,
        showToast,
      }),
    );

    await waitFor(() => {
      expect(persistWizardMode).toHaveBeenCalledWith("full");
      expect(onPendingEvidenceFileChange).toHaveBeenCalled();
    });
  });

  it("prefills policyReferences from deeplink policyPackId without client-side catalog validation", async () => {
    const setValue = vi.fn();

    renderHook(() =>
      useNewRunWizardQueryPrefill({
        params: {
          ...buildParams(null),
          deeplinkPolicyPackId: "retired-pack-typo",
        },
        stepIndex: 0,
        wizardMode: "full",
        reset: vi.fn(),
        setValue,
        goToStep: vi.fn(),
        persistWizardMode: vi.fn(),
        onPendingEvidenceFileChange: vi.fn(),
        showToast: vi.fn(),
      }),
    );

    await waitFor(() => {
      expect(setValue).toHaveBeenCalledWith("policyReferences", ["retired-pack-typo"], {
        shouldValidate: true,
        shouldDirty: true,
      });
    });
  });

  it("rewrites policyReferences when packId changes without remounting", async () => {
    const setValue = vi.fn();

    const { rerender } = renderHook(
      ({ packId }: { packId: string }) =>
        useNewRunWizardQueryPrefill({
          params: {
            ...buildParams(null),
            deeplinkPolicyPackId: packId,
          },
          stepIndex: 0,
          wizardMode: "full",
          reset: vi.fn(),
          setValue,
          goToStep: vi.fn(),
          persistWizardMode: vi.fn(),
          onPendingEvidenceFileChange: vi.fn(),
          showToast: vi.fn(),
        }),
      { initialProps: { packId: "pack-a" } },
    );

    await waitFor(() => {
      expect(setValue).toHaveBeenCalledWith("policyReferences", ["pack-a"], {
        shouldValidate: true,
        shouldDirty: true,
      });
    });

    setValue.mockClear();
    rerender({ packId: "pack-b" });

    await waitFor(() => {
      expect(setValue).toHaveBeenCalledWith("policyReferences", ["pack-b"], {
        shouldValidate: true,
        shouldDirty: true,
      });
    });
  });

  it("does not apply specialty cloud query on mount when only packId and cloud are present", async () => {
    const setValue = vi.fn();

    renderHook(() =>
      useNewRunWizardQueryPrefill({
        params: {
          ...buildParams(null),
          deeplinkPolicyPackId: "aws-baseline-pack",
          reviewIntakeCloudProvider: "Aws",
        },
        stepIndex: 0,
        wizardMode: "full",
        reset: vi.fn(),
        setValue,
        goToStep: vi.fn(),
        persistWizardMode: vi.fn(),
        onPendingEvidenceFileChange: vi.fn(),
        showToast: vi.fn(),
      }),
    );

    await waitFor(() => {
      expect(setValue).toHaveBeenCalledWith("policyReferences", ["aws-baseline-pack"], {
        shouldValidate: true,
        shouldDirty: true,
      });
    });

    expect(setValue).not.toHaveBeenCalledWith(
      "cloudProvider",
      "Aws",
      expect.anything(),
    );
  });

  it("does not re-apply specialty cloud when example template prefill already ran in the same session", async () => {
    const exampleTemplate = REVIEW_INTAKE_EXAMPLE_TEMPLATES[0]!;
    const setValue = vi.fn();

    const { rerender } = renderHook(
      ({ cloud }) =>
        useNewRunWizardQueryPrefill({
          params: {
            ...buildParams(null),
            exampleTemplate,
            reviewIntakeCloudProvider: cloud,
          },
          stepIndex: 2,
          wizardMode: "full",
          reset: vi.fn(),
          setValue,
          goToStep: vi.fn(),
          persistWizardMode: vi.fn(),
          onPendingEvidenceFileChange: vi.fn(),
          showToast: vi.fn(),
        }),
      { initialProps: { cloud: "Aws" as const } },
    );

    await waitFor(() => {
      expect(setValue).toHaveBeenCalledWith("cloudProvider", "Aws", {
        shouldValidate: true,
        shouldDirty: true,
      });
    });

    setValue.mockClear();
    rerender({ cloud: "Gcp" });

    await waitFor(() => {
      expect(setValue).not.toHaveBeenCalled();
    });
  });

  it("applies specialty cloud with example template prefill at step 2", async () => {
    const exampleTemplate = REVIEW_INTAKE_EXAMPLE_TEMPLATES[0]!;
    const setValue = vi.fn();

    renderHook(() =>
      useNewRunWizardQueryPrefill({
        params: {
          ...buildParams(null),
          exampleTemplate,
          reviewIntakeCloudProvider: "Aws",
        },
        stepIndex: 2,
        wizardMode: "full",
        reset: vi.fn(),
        setValue,
        goToStep: vi.fn(),
        persistWizardMode: vi.fn(),
        onPendingEvidenceFileChange: vi.fn(),
        showToast: vi.fn(),
      }),
    );

    await waitFor(() => {
      expect(setValue).toHaveBeenCalledWith("cloudProvider", "Aws", {
        shouldValidate: true,
        shouldDirty: true,
      });
    });
  });

  it("applies accelerator prefill and skips preset when both query params are present", async () => {
    const reset = vi.fn<UseFormReset<WizardFormValues>>();

    renderHook(() =>
      useNewRunWizardQueryPrefill({
        params: {
          ...buildParams("ai-llm-workload"),
          presetDeeplinkPresetId: "greenfield",
          presetDeeplinkToken: "greenfield",
        },
        stepIndex: 0,
        wizardMode: "full",
        reset,
        setValue: vi.fn(),
        goToStep: vi.fn(),
        persistWizardMode: vi.fn(),
        onPendingEvidenceFileChange: vi.fn(),
        showToast: vi.fn(),
      }),
    );

    await waitFor(() => {
      expect(reset).toHaveBeenCalledTimes(1);
    });
  });

  it("retains policy-pack prefill when an accelerator reset runs on the same mount", async () => {
    const values = { policyReferences: [] as string[] };
    const reset = vi.fn((nextValues: WizardFormValues) => {
      values.policyReferences = nextValues.policyReferences;
    });
    const setValue = vi.fn((field: keyof WizardFormValues, value: unknown) => {
      if (field === "policyReferences") {
        values.policyReferences = value as string[];
      }
    });

    renderHook(() =>
      useNewRunWizardQueryPrefill({
        params: {
          ...buildParams("ai-llm-workload"),
          deeplinkPolicyPackId: "cis-azure-baseline",
        },
        stepIndex: 0,
        wizardMode: "full",
        reset,
        setValue,
        goToStep: vi.fn(),
        persistWizardMode: vi.fn(),
        onPendingEvidenceFileChange: vi.fn(),
        showToast: vi.fn(),
      }),
    );

    await waitFor(() => {
      expect(reset).toHaveBeenCalledTimes(1);
    });

    expect(values.policyReferences).toEqual(["cis-azure-baseline"]);
  });

  it("reapplies policy-pack deeplink after wholesale session restore reset", () => {
    const reset = vi.fn<UseFormReset<WizardFormValues>>();
    const setValue = vi.fn();

    const restoredState = { policyReferences: [] as string[] } as WizardFormValues;

    restoreWizardFormWithDeeplinkPolicy("cis-azure-baseline", reset, setValue, restoredState);

    expect(reset).toHaveBeenCalledWith(restoredState);
    expect(setValue).toHaveBeenCalledWith("policyReferences", ["cis-azure-baseline"], {
      shouldValidate: true,
      shouldDirty: true,
    });
  });

  it("resets the form when a second preset deeplink arrives on the same mount", async () => {
    const reset = vi.fn<UseFormReset<WizardFormValues>>();

    const { rerender } = renderHook(
      ({ token }: { token: "greenfield" | "modernize" }) =>
        useNewRunWizardQueryPrefill({
          params: {
            ...buildParams(null),
            presetDeeplinkPresetId: token,
            presetDeeplinkToken: token,
          },
          stepIndex: 0,
          wizardMode: "full",
          reset,
          setValue: vi.fn(),
          goToStep: vi.fn(),
          persistWizardMode: vi.fn(),
          onPendingEvidenceFileChange: vi.fn(),
          showToast: vi.fn(),
        }),
      { initialProps: { token: "greenfield" } },
    );

    await waitFor(() => {
      expect(reset).toHaveBeenCalledWith(
        expect.objectContaining({ systemName: "CustomerWebApp" }),
      );
    });

    reset.mockClear();
    rerender({ token: "modernize" });

    await waitFor(() => {
      expect(reset).toHaveBeenCalledWith(
        expect.objectContaining({ systemName: "LegacyModernization" }),
      );
    });
  });
  it("does not apply preset when accelerator is cleared after accelerator prefill on the same mount", async () => {
    const reset = vi.fn<UseFormReset<WizardFormValues>>();

    const { rerender } = renderHook(
      ({
        acceleratorPackId,
      }: {
        acceleratorPackId: string | null;
      }) =>
        useNewRunWizardQueryPrefill({
          params: {
            ...buildParams(acceleratorPackId),
            presetDeeplinkPresetId: "greenfield",
            presetDeeplinkToken: "greenfield",
          },
          stepIndex: 0,
          wizardMode: "full",
          reset,
          setValue: vi.fn(),
          goToStep: vi.fn(),
          persistWizardMode: vi.fn(),
          onPendingEvidenceFileChange: vi.fn(),
          showToast: vi.fn(),
        }),
      { initialProps: { acceleratorPackId: "ai-llm-workload" } },
    );

    await waitFor(() => {
      expect(reset).toHaveBeenCalledTimes(1);
    });

    reset.mockClear();
    rerender({ acceleratorPackId: null });

    await waitFor(() => {
      expect(reset).not.toHaveBeenCalled();
    });
  });
});
