"use client";

import { useCallback } from "react";

import { toApiLoadFailure } from "@/lib/api-load-failure";
import {
  admitDraftRequest,
  answerDraftQuestion,
  createDraftRequest,
  getDraftRequest,
  patchDraftRequest,
  skipDraftQuestion,
} from "@/lib/api/draft-intake-api";
import { structuredBriefToPatchPayload } from "@/lib/architecture/architecture-draft-structured-brief";
import {
  buildArchitectureDraftRegistryEntry,
  upsertArchitectureDraftRegistryEntry,
} from "@/lib/architecture/architecture-draft-registry";
import { architectureDraftIntakeMutationBlockedReason } from "@/lib/architecture/architecture-draft-blocked-reason";
import {
  CREATE_ARCHITECTURE_INTENT,
  START_REVIEW_INTENT,
} from "@/lib/architecture/architecture-workflow-intent";
import { normalizeActorSetForAdmission } from "@/lib/draft-intake-actor-suggestions";

import type { DraftElicitationQuestion } from "@/types/draft-intake";

import type { GuidedIntakeBriefForm } from "./use-guided-intake-brief-form";
import type { GuidedIntakeDraftCoreState } from "./use-guided-intake-draft-workflow";

type Options = {
  readonly form: GuidedIntakeBriefForm;
  readonly isCreateArchitectureFlow: boolean;
  readonly priorRunId?: string | null;
  readonly setStep: (stepIndex: number) => void;
  readonly core: GuidedIntakeDraftCoreState;
  readonly refreshQuestions: (id: string) => Promise<DraftElicitationQuestion[]>;
  readonly applyAdmittedRequiredMustQuestionKeysFromDocument: (
    document: { requiredMustQuestionKeys?: string[] } | undefined,
  ) => void;
};

function resolveIntakeMutationSubmitError(error: unknown): unknown {
  const failure = toApiLoadFailure(error);
  const blocked = architectureDraftIntakeMutationBlockedReason(failure);

  if (blocked !== null) {
    return new Error(blocked);
  }

  return error;
}

export function useGuidedIntakeDraftAdmit(options: Options) {
  const {
    applyAdmittedRequiredMustQuestionKeysFromDocument,
    core,
    form,
    isCreateArchitectureFlow,
    priorRunId,
    refreshQuestions,
    setStep,
  } = options;

  const {
    actorSet,
    briefTextForAdmission,
    businessOutcome,
    focusedPilotModeEnabled,
    freeTextIntent,
    systemName,
  } = form;

  const runAdmission = useCallback(async () => {
    core.setBusy(true);
    core.setSubmitError(null);
    core.setRedirectReason(null);
    core.setRedirectVerdict(null);

    try {
      let id = core.draftId;
      let expectedUpdatedUtc: string | null = null;

      if (id === null) {
        // Pass the system name at creation so the identity is named after it: the server names a
        // new identity from the draft document at create time, and the later patch only upgrades
        // identities that are still "Untitled".
        const created = await createDraftRequest(
          freeTextIntent.trim(),
          isCreateArchitectureFlow ? CREATE_ARCHITECTURE_INTENT : START_REVIEW_INTENT,
          priorRunId,
          systemName,
        );
        id = created.draftId;
        expectedUpdatedUtc = created.updatedUtc;
        core.setDraftId(id);
        core.setDraftStatus(created.status);
      }

      await patchDraftRequest(id, {
        freeTextIntent: briefTextForAdmission(),
        businessOutcome: businessOutcome.trim(),
        systemName: systemName.trim() || undefined,
        actorSet: normalizeActorSetForAdmission(actorSet),
        focusedPilotModeEnabled,
        workflowIntent: isCreateArchitectureFlow ? CREATE_ARCHITECTURE_INTENT : START_REVIEW_INTENT,
        structuredBrief: structuredBriefToPatchPayload(core.structuredBrief),
        expectedUpdatedUtc:
          expectedUpdatedUtc?.trim() || (await getDraftRequest(id)).updatedUtc,
      });

      const admission = await admitDraftRequest(id);

      if (!admission.admitted) {
        core.setRedirectReason(admission.redirectReason ?? admission.verdict.summary);
        core.setRedirectVerdict(admission.verdict);

        return;
      }

      core.setPendingQuestions(admission.pendingMustQuestions);
      core.setRequiredMustQuestionKeys(admission.requiredMustQuestionKeys);
      core.setDraftStatus(admission.status);
      applyAdmittedRequiredMustQuestionKeysFromDocument(admission.draft.document);
      core.setSavedLocallyQuestionKeys(new Set());
      core.setClarificationSelectionHydrated(true);
      await refreshQuestions(id);
      core.setViewAllClarifications(false);
      setStep(1);
      const admittedDraft = await getDraftRequest(id);
      applyAdmittedRequiredMustQuestionKeysFromDocument(admittedDraft.document);
      upsertArchitectureDraftRegistryEntry(buildArchitectureDraftRegistryEntry(admittedDraft));
    } catch (error) {
      core.setSubmitError(resolveIntakeMutationSubmitError(error));
    } finally {
      core.setBusy(false);
    }
  }, [
    actorSet,
    applyAdmittedRequiredMustQuestionKeysFromDocument,
    briefTextForAdmission,
    businessOutcome,
    core,
    focusedPilotModeEnabled,
    freeTextIntent,
    isCreateArchitectureFlow,
    priorRunId,
    refreshQuestions,
    setStep,
    systemName,
  ]);

  const reviewAnswers = useCallback(async () => {
    if (core.draftId === null) {
      return;
    }

    const unresolvedQuestions = core.pendingQuestions.filter(
      (question) => !core.savedLocallyQuestionKeys.has(question.questionKey),
    );

    if (unresolvedQuestions.length > 0) {
      return;
    }

    core.setBusy(true);
    core.setSubmitError(null);

    try {
      for (const question of core.pendingQuestions) {
        if (!core.savedLocallyQuestionKeys.has(question.questionKey)) {
          continue;
        }

        const answer = core.answers[question.questionKey]?.trim() ?? "";

        if (answer.length === 0) {
          continue;
        }

        await answerDraftQuestion(core.draftId, question.questionKey, answer);
      }

      const pendingMustQuestions = await refreshQuestions(core.draftId);
      core.setSavedLocallyQuestionKeys(new Set());

      if (pendingMustQuestions.length === 0) {
        setStep(2);
      }
    } catch (error) {
      core.setSubmitError(resolveIntakeMutationSubmitError(error));
    } finally {
      core.setBusy(false);
    }
  }, [core, refreshQuestions, setStep]);

  const saveAndContinue = useCallback(
    (questionKey: string) => {
      const answer = core.answers[questionKey]?.trim() ?? "";

      if (answer.length === 0) {
        return;
      }

      core.setSavedLocallyQuestionKeys((current) => {
        const next = new Set(current);
        next.add(questionKey);

        return next;
      });
    },
    [core],
  );

  const skipQuestion = useCallback(
    async (questionKey: string) => {
      if (core.draftId === null) {
        core.setSubmitError(new Error("Architecture draft is not ready yet. Go back and continue from the brief step."));

        return;
      }

      core.setBusy(true);
      core.setSubmitError(null);

      try {
        await skipDraftQuestion(core.draftId, questionKey);
        core.setSavedLocallyQuestionKeys((current) => {
          const next = new Set(current);
          next.add(questionKey);

          return next;
        });
        await refreshQuestions(core.draftId);
      } catch (error) {
        core.setSubmitError(resolveIntakeMutationSubmitError(error));
      } finally {
        core.setBusy(false);
      }
    },
    [core, refreshQuestions],
  );

  return {
    runAdmission,
    reviewAnswers,
    saveAndContinue,
    skipQuestion,
  };
}
