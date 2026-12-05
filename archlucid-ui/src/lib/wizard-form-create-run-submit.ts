import type { UseFormGetValues, UseFormTrigger } from "react-hook-form";

import type { ReviewCreationProgressBeginInput } from "@/hooks/use-review-creation-progress";
import { createArchitectureRun } from "@/lib/api";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { architectureRequestCreateMutationBlockedReason } from "@/lib/runs/architecture-request-create-mutation-blocked-reason";
import { runCoverageAcknowledgementMutationBlockedReason } from "@/lib/runs/run-coverage-acknowledgement-mutation-blocked-reason";
import { isArchitectureRequestCreateUnresolvedError } from "@/lib/api/architecture-request-create-unresolved-error";
import { isApiRequestError } from "@/lib/api-request-error";
import {
  getSessionCoveragePackOverrides,
  validateCoveragePackOverrides,
} from "@/lib/coverage-pack-overrides";
import { recordFirstTenantFunnelEvent } from "@/lib/first-tenant-funnel-telemetry";
import {
  reviewPipelineOperationId,
  trackReviewPipelineInFlight,
} from "@/lib/operations/review-pipeline-in-flight";
import { persistSessionRunCoverageAcknowledgement } from "@/lib/persist-run-coverage-acknowledgement";
import {
  REVIEW_START_CREATION_FAILED_MESSAGE,
  REVIEW_START_LLM_BUDGET_EXCEEDED_MESSAGE,
  REVIEW_START_POLICY_CLOUD_MISMATCH_MESSAGE,
  REVIEW_START_SUBMIT_VALIDATION_MESSAGE,
} from "@/lib/review-start-progress-copy";
import { recheckUnresolvedArchitectureReviewCreate } from "@/lib/review-start-unresolved-recheck";
import { trackWizardCompleted } from "@/lib/telemetry";
import type { WizardFormValues } from "@/lib/wizard-schema";
import {
  deriveWizardPolicyPackCloudMismatch,
  wizardValuesToCreateRunPayload,
  type WizardCreateRunPayloadOptions,
} from "@/lib/wizard-payload";

export type WizardFormCreateRunGateFailure = "validation" | "llm-budget" | "policy-cloud-mismatch";

export type WizardFormCreateRunExecuteResult =
  | { readonly ok: true; readonly runId: string }
  | { readonly ok: false; readonly reason: "no-run-id" }
  | { readonly ok: false; readonly reason: "error"; readonly error: unknown };

export type WizardFormCreateRunResult =
  | { readonly ok: true; readonly runId: string }
  | {
      readonly ok: false;
      readonly reason: WizardFormCreateRunGateFailure | "no-run-id" | "error";
      readonly error?: unknown;
    };

type GateArgs = {
  readonly trigger: UseFormTrigger<WizardFormValues>;
  readonly blocksLlmExecution: boolean;
  readonly getValues?: UseFormGetValues<WizardFormValues>;
  readonly payloadOptions?: WizardCreateRunPayloadOptions;
};

type ExecuteArgs = {
  readonly getValues: UseFormGetValues<WizardFormValues>;
  readonly payloadOptions: WizardCreateRunPayloadOptions;
  /** Telemetry `wizardType` passed to {@link trackWizardCompleted}. */
  readonly wizardCompletedName: string;
};

/** RHF + monthly LLM budget gates shared by every WizardFormValues create-run path. */
export async function evaluateWizardFormCreateRunGates(
  args: GateArgs,
): Promise<WizardFormCreateRunGateFailure | null> {
  const ok = await args.trigger(undefined, { shouldFocus: true });

  if (!ok) {
    return "validation";
  }

  if (args.blocksLlmExecution) {
    return "llm-budget";
  }

  if (args.getValues !== undefined && args.payloadOptions !== undefined) {
    const mismatch = deriveWizardPolicyPackCloudMismatch(args.getValues(), args.payloadOptions);

    if (mismatch !== null) {
      return "policy-cloud-mismatch";
    }
  }

  return null;
}

/** Returns a validation message when wizard session exclusions are incomplete. */
export function describeCoveragePackOverrideBlocker(): string | null {
  return validateCoveragePackOverrides(getSessionCoveragePackOverrides());
}

/** POST create-run after gates have already passed. Records funnel + wizard-completed telemetry. */
export async function executeWizardFormCreateRun(
  args: ExecuteArgs & { readonly progress?: WizardCreateRunProgressBridge },
): Promise<WizardFormCreateRunExecuteResult> {
  try {
    const body = wizardValuesToCreateRunPayload(args.getValues(), args.payloadOptions);
    const res = await createArchitectureRun(body);
    const runId = res.run?.runId ?? null;

    if (runId === null || runId.length === 0) {
      return { ok: false, reason: "no-run-id" };
    }

    try {
      await persistSessionRunCoverageAcknowledgement(runId);
    } catch (error: unknown) {
      const failure = toApiLoadFailure(error);
      const blocked = runCoverageAcknowledgementMutationBlockedReason(failure);

      return { ok: false, reason: "error", error: blocked !== null ? new Error(blocked) : error };
    }

    trackReviewPipelineInFlight(runId);
    args.progress?.bindOperation?.(reviewPipelineOperationId(runId));

    trackWizardCompleted(args.wizardCompletedName);
    recordFirstTenantFunnelEvent("first_run_started");

    return { ok: true, runId };
  } catch (error: unknown) {
    return { ok: false, reason: "error", error };
  }
}

/**
 * Shared RHF create-run submit path for QuickStart, SimplifiedPilot, and the full NewRun shell.
 * Callers that need submitting=true only around the network call should use the gate + execute pair.
 */
export async function submitWizardFormCreateRun(
  args: GateArgs & ExecuteArgs,
): Promise<WizardFormCreateRunResult> {
  const gateFailure = await evaluateWizardFormCreateRunGates(args);

  if (gateFailure !== null) {
    return { ok: false, reason: gateFailure };
  }

  const overrideBlocker = describeCoveragePackOverrideBlocker();

  if (overrideBlocker !== null) {
    return { ok: false, reason: "validation" };
  }

  return executeWizardFormCreateRun(args);
}

/**
 * Subset of `useReviewCreationProgress` needed by the shared submit path. The hook owns a
 * watchdog that reports `unresolved` when the browser stops waiting, which is distinct from
 * a server-reported failure — recheck replays the wizard-session idempotent create instead of
 * calling {@link begin}.
 */
export type WizardCreateRunProgressBridge = {
  readonly begin: (input?: ReviewCreationProgressBeginInput) => void;
  readonly succeed: () => void;
  readonly fail: (message?: string) => void;
  readonly markUnresolved: () => void;
  readonly bindOperation: (operationId: string | null) => void;
  readonly beginRecheck?: () => void;
  readonly endRecheck?: () => void;
  readonly markResumed?: () => void;
};

export function resolveCreateRunFailureMessage(error: unknown): string {
  const failure = toApiLoadFailure(error);
  const blocked = architectureRequestCreateMutationBlockedReason(failure);

  if (blocked !== null) {
    return blocked;
  }

  if (isApiRequestError(error) && error.message.trim().length > 0) {
    return error.message;
  }

  return REVIEW_START_CREATION_FAILED_MESSAGE;
}

export type SubmitQuickFamilyWizardCreateRunArgs = GateArgs &
  ExecuteArgs & {
    readonly setSubmitting: (value: boolean) => void;
    readonly setSubmitError: (error: unknown | null) => void;
    readonly setStepValidationMessage: (message: string | null) => void;
    readonly onRunCreated: (runId: string) => void;
    /** Optional preparation after validation and before an idempotent create is started. */
    readonly preparePayloadOptions?: () => Promise<WizardCreateRunPayloadOptions>;
    /** When supplied, drives staged-progress chrome and the unresolved-not-failed recovery notice. */
    readonly progress?: WizardCreateRunProgressBridge;
    /** Stage hints for {@link WizardCreateRunProgressBridge.begin} (e.g. a template stage). */
    readonly progressBeginInput?: ReviewCreationProgressBeginInput;
  };

/**
 * QuickStart / SimplifiedPilot share the same inline-validation UX around the shared create-run path.
 * NewRun uses the same inline pattern via {@link useNewRunWizardSubmit} and keeps post-create evidence upload in the shell.
 */
export async function submitQuickFamilyWizardCreateRun(
  args: SubmitQuickFamilyWizardCreateRunArgs,
): Promise<void> {
  const gateFailure = await evaluateWizardFormCreateRunGates(args);

  if (gateFailure === "validation") {
    args.setStepValidationMessage(REVIEW_START_SUBMIT_VALIDATION_MESSAGE);

    return;
  }

  if (gateFailure === "llm-budget") {
    args.setStepValidationMessage(REVIEW_START_LLM_BUDGET_EXCEEDED_MESSAGE);

    return;
  }

  if (gateFailure === "policy-cloud-mismatch") {
    const mismatch = deriveWizardPolicyPackCloudMismatch(args.getValues(), args.payloadOptions);
    args.setStepValidationMessage(
      mismatch !== null
        ? `${REVIEW_START_POLICY_CLOUD_MISMATCH_MESSAGE} ${mismatch}`
        : REVIEW_START_POLICY_CLOUD_MISMATCH_MESSAGE,
    );

    return;
  }

  const overrideBlocker = describeCoveragePackOverrideBlocker();

  if (overrideBlocker !== null) {
    args.setStepValidationMessage(overrideBlocker);

    return;
  }

  args.setSubmitting(true);
  args.setSubmitError(null);
  args.setStepValidationMessage(null);

  try {
    let payloadOptions = args.payloadOptions;
    if (args.preparePayloadOptions !== undefined) {
      try {
        payloadOptions = await args.preparePayloadOptions();
      } catch (error) {
        args.setStepValidationMessage(error instanceof Error ? error.message : "Evidence upload failed.");
        return;
      }
    }

    // The create watchdog must not offer a recheck while the ZIP is still uploading.
    args.progress?.begin(args.progressBeginInput ?? { hasTemplate: false });
    const result = await executeWizardFormCreateRun({ ...args, payloadOptions, progress: args.progress });

    if (result.ok) {
      args.progress?.succeed();
      args.onRunCreated(result.runId);

      return;
    }

    if (result.reason === "no-run-id") {
      args.progress?.fail(REVIEW_START_CREATION_FAILED_MESSAGE);
      args.setSubmitError(new Error(REVIEW_START_CREATION_FAILED_MESSAGE));

      return;
    }

    if (isArchitectureRequestCreateUnresolvedError(result.error)) {
      args.progress?.markUnresolved?.();

      return;
    }

    args.progress?.fail(resolveCreateRunFailureMessage(result.error));
    args.setSubmitError(result.error ?? new Error(REVIEW_START_CREATION_FAILED_MESSAGE));
  } finally {
    args.setSubmitting(false);
  }
}

export type RecheckQuickFamilyWizardCreateRunArgs = {
  readonly getValues: UseFormGetValues<WizardFormValues>;
  readonly payloadOptions: WizardCreateRunPayloadOptions;
  readonly onRunFound: (runId: string) => void;
  readonly progress?: WizardCreateRunProgressBridge;
};

/** Idempotent replay for the unresolved-not-failed recovery notice — does not call {@link begin}. */
export async function recheckQuickFamilyWizardCreateRun(
  args: RecheckQuickFamilyWizardCreateRunArgs,
): Promise<void> {
  args.progress?.beginRecheck?.();

  try {
    const body = wizardValuesToCreateRunPayload(args.getValues(), args.payloadOptions);
    const result = await recheckUnresolvedArchitectureReviewCreate(body);

    if (result.status === "found") {
      args.progress?.markResumed?.();
      args.onRunFound(result.runId);

      return;
    }

    if (result.status === "still-unresolved") {
      args.progress?.endRecheck?.();

      return;
    }

    args.progress?.fail(result.message);
    args.progress?.endRecheck?.();
  } catch {
    args.progress?.fail(REVIEW_START_CREATION_FAILED_MESSAGE);
    args.progress?.endRecheck?.();
  }
}
