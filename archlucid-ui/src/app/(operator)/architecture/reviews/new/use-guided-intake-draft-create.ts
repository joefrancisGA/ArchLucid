"use client";

import { useCallback, useEffect, useRef } from "react";

import { useWorkspaceMode } from "@/components/WorkspaceModeProvider";

import {
  createDraftRequest,
  getDraftQuestions,
  getDraftRequest,
  patchDraftRequest,
} from "@/lib/api/draft-intake-api";
import {
  architectureCreationDefaultActorSet,
  applyArchitectureCreationDraftToFormState,
  initializeArchitectureCreation,
} from "@/lib/architecture/architecture-creation-init";
import { structuredBriefToPatchPayload } from "@/lib/architecture/architecture-draft-structured-brief";
import {
  architectureDraftBlockedReason,
  architectureDraftCreateMutationBlockedReason,
} from "@/lib/architecture/architecture-draft-blocked-reason";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { writeArchitectureCreationDraftId } from "@/lib/architecture/architecture-creation-session";
import {
  CREATE_ARCHITECTURE_INTENT,
  START_REVIEW_INTENT,
} from "@/lib/architecture/architecture-workflow-intent";
import { architectureDraftSpawnedRunId } from "@/lib/architecture/architecture-draft-handoff-gate";
import { isGuidedIntakeAccessBlocked, resolveGuidedIntakeBlockedRedirectHref } from "@/lib/architecture/architecture-draft-intake-mode";
import { mergeAdmittedRequiredMustQuestionKeys } from "@/lib/guided-intake-clarification-progress";
import { normalizeActorSetForAdmission } from "@/lib/draft-intake-actor-suggestions";
import type { BranchDraftResponse, DraftElicitationQuestion, DraftRequestStatus } from "@/types/draft-intake";

import type { GuidedIntakeBriefForm } from "./use-guided-intake-brief-form";
import type { GuidedIntakeDraftCoreState } from "./use-guided-intake-draft-workflow";

type Options = {
  readonly form: GuidedIntakeBriefForm;
  readonly isCreateArchitectureFlow: boolean;
  readonly sourceArchitectureId: string;
  readonly priorRunId?: string | null;
  readonly setStep: (stepIndex: number) => void;
  readonly navigate: (href: string) => void;
  readonly core: GuidedIntakeDraftCoreState;
};

function resolveDraftCreateError(error: unknown): unknown {
  const failure = toApiLoadFailure(error);
  const blocked = architectureDraftCreateMutationBlockedReason(failure);

  return blocked !== null ? new Error(blocked) : error;
}

function resolveDraftLoadError(error: unknown): unknown {
  const failure = toApiLoadFailure(error);
  const blocked = architectureDraftBlockedReason(failure);

  return blocked !== null ? new Error(blocked) : error;
}

export function useGuidedIntakeDraftCreate(options: Options) {
  const { core, form, isCreateArchitectureFlow, navigate, priorRunId, setStep, sourceArchitectureId } = options;
  const { isWorkingMode } = useWorkspaceMode();
  const creationInitStartedRef = useRef(false);
  const sourceArchitecturePrefillAppliedIdRef = useRef<string | null>(null);

  const {
    actorSet,
    briefTextForAdmission,
    businessOutcome,
    focusedPilotModeEnabled,
    freeTextIntent,
    setActorSet,
    setBusinessOutcome,
    setFreeTextIntent,
    setSystemName,
    systemName,
  } = form;

  const applyAdmittedRequiredMustQuestionKeysFromDocument = useCallback(
    (document: { requiredMustQuestionKeys?: string[] } | undefined) => {
      core.setAdmittedRequiredMustQuestionKeys((current) =>
        mergeAdmittedRequiredMustQuestionKeys(current, document?.requiredMustQuestionKeys),
      );
    },
    [core],
  );

  useEffect(() => {
    if (!isCreateArchitectureFlow) {
      creationInitStartedRef.current = false;

      return;
    }

    if (creationInitStartedRef.current) {
      return;
    }

    creationInitStartedRef.current = true;

    void initializeArchitectureCreation()
      .then(async (result) => {
        if (result.draftId !== null) {
          core.setDraftId(result.draftId);
          core.setDraftStatus(result.draft?.status ?? null);
          await patchDraftRequest(result.draftId, {
            workflowIntent: CREATE_ARCHITECTURE_INTENT,
            expectedUpdatedUtc:
              result.draft?.updatedUtc?.trim()
              || (await getDraftRequest(result.draftId)).updatedUtc,
          });
        }

        const formState = applyArchitectureCreationDraftToFormState(result.draft);
        setFreeTextIntent(formState.freeTextIntent);
        setBusinessOutcome(formState.businessOutcome);
        setSystemName(formState.systemName);
        core.setStructuredBrief(formState.structuredBrief);
        core.setAllQuestions([...result.questionSelection.allQuestions]);
        core.setRequiredMustQuestionKeys([...result.questionSelection.requiredMustQuestionKeys]);
        core.setPendingQuestions([...result.questionSelection.pendingMustQuestions]);
        applyAdmittedRequiredMustQuestionKeysFromDocument(result.draft?.document);
        core.setClarificationSelectionHydrated(true);
      })
      .catch((error: unknown) => {
        core.setSubmitError(resolveDraftCreateError(error));
      });
  }, [
    applyAdmittedRequiredMustQuestionKeysFromDocument,
    core,
    isCreateArchitectureFlow,
    setBusinessOutcome,
    setFreeTextIntent,
    setSystemName,
  ]);

  useEffect(() => {
    if (sourceArchitectureId.length === 0 || isCreateArchitectureFlow) {
      return;
    }

    // A boolean latch keeps the first architecture after the operator opens another sourceArchitectureId link.
    if (sourceArchitecturePrefillAppliedIdRef.current === sourceArchitectureId) {
      return;
    }

    sourceArchitecturePrefillAppliedIdRef.current = sourceArchitectureId;

    void getDraftRequest(sourceArchitectureId)
      .then(async (draft) => {
        core.setDraftId(draft.draftId);
        core.setDraftStatus(draft.status);
        core.setLinkedSpawnedRunId(architectureDraftSpawnedRunId(draft));
        applyAdmittedRequiredMustQuestionKeysFromDocument(draft.document);
        const formState = applyArchitectureCreationDraftToFormState(draft);
        setFreeTextIntent(formState.freeTextIntent);
        setBusinessOutcome(formState.businessOutcome);
        setSystemName(formState.systemName);
        core.setStructuredBrief(formState.structuredBrief);
        setActorSet(
          draft.document.actorSet.actors.length > 0
            ? draft.document.actorSet
            : architectureCreationDefaultActorSet(),
        );

        const spawnedRunId = architectureDraftSpawnedRunId(draft);

        if (isGuidedIntakeAccessBlocked(draft.status)) {
          const linkedReviewId = spawnedRunId?.trim() ?? "";

          if (linkedReviewId.length > 0) {
            // Linked review exists — keep the wizard mounted and show the submitted callout
            // instead of auto-navigating away (buyer can open the review when ready).
            return;
          }

          core.setSourceArchitectureAccessBlocked(true);
          navigate(
            resolveGuidedIntakeBlockedRedirectHref(sourceArchitectureId, spawnedRunId, {
              workingMode: isWorkingMode,
            }),
          );

          return;
        }

        if (draft.status === "Admitted") {
          const questions = await getDraftQuestions(draft.draftId);
          core.setAllQuestions(questions.selection.allQuestions);
          core.setRequiredMustQuestionKeys(questions.selection.requiredMustQuestionKeys);
          core.setPendingQuestions(questions.selection.pendingMustQuestions);
          core.setClarificationSelectionHydrated(true);
          setStep(questions.selection.pendingMustQuestions.length === 0 ? 2 : 1);

          return;
        }
      })
      .catch((error: unknown) => {
        core.setSubmitError(resolveDraftLoadError(error));
      });
  }, [
    applyAdmittedRequiredMustQuestionKeysFromDocument,
    core,
    isCreateArchitectureFlow,
    navigate,
    setActorSet,
    setBusinessOutcome,
    setFreeTextIntent,
    setStep,
    setSystemName,
    sourceArchitectureId,
  ]);

  useEffect(() => {
    if (core.draftId === null || core.draftStatus !== null) {
      return;
    }

    void getDraftRequest(core.draftId).then((draft) => {
      core.setDraftStatus(draft.status);
    });
  }, [core]);

  const refreshQuestions = useCallback(async (id: string): Promise<DraftElicitationQuestion[]> => {
    const questions = await getDraftQuestions(id);
    core.setAllQuestions(questions.selection.allQuestions);
    core.setRequiredMustQuestionKeys(questions.selection.requiredMustQuestionKeys);
    core.setPendingQuestions(questions.selection.pendingMustQuestions);
    core.setClarificationSelectionHydrated(true);

    return questions.selection.pendingMustQuestions;
  }, [core]);

  const hydrateClarificationsFromDraft = useCallback(
    async (id: string) => {
      core.setClarificationSelectionHydrated(false);

      try {
        await refreshQuestions(id);
      } catch (error) {
        core.setSubmitError(resolveDraftLoadError(error));
      }
    },
    [core, refreshQuestions],
  );

  const applyBranchDraft = useCallback(
    async (response: BranchDraftResponse) => {
      const branch = response.branch;
      core.setDraftId(branch.draftId);
      core.setDraftStatus(branch.status);
      core.setParentDraftId(response.parentDraftId);
      core.setParentSpawnedRunId(response.parentSpawnedRunId ?? null);
      setFreeTextIntent(branch.document.freeTextIntent);
      setBusinessOutcome(branch.document.businessOutcome ?? "");
      setSystemName(branch.document.systemName ?? "");
      setActorSet(
        branch.document.actorSet.actors.length > 0
          ? branch.document.actorSet
          : { actors: [] },
      );
      core.setAnswers({});
      core.setSavedLocallyQuestionKeys(new Set());
      applyAdmittedRequiredMustQuestionKeysFromDocument(branch.document);

      try {
        await refreshQuestions(branch.draftId);
      } catch (error) {
        core.setSubmitError(resolveDraftLoadError(error));
      }
    },
    [applyAdmittedRequiredMustQuestionKeysFromDocument, core, refreshQuestions, setActorSet, setBusinessOutcome, setFreeTextIntent, setSystemName],
  );

  const runCreateArchitectureContinuation = useCallback(async () => {
    core.setBusy(true);
    core.setSubmitError(null);

    try {
      let id = core.draftId;
      let expectedUpdatedUtc: string | null = null;

      if (id === null) {
        const created = await createDraftRequest(
          freeTextIntent.trim(),
          isCreateArchitectureFlow ? CREATE_ARCHITECTURE_INTENT : START_REVIEW_INTENT,
          priorRunId,
        );
        id = created.draftId;
        expectedUpdatedUtc = created.updatedUtc;
        core.setDraftId(id);
        core.setDraftStatus(created.status);
        writeArchitectureCreationDraftId(id);
      }

      await patchDraftRequest(id, {
        freeTextIntent: briefTextForAdmission(),
        businessOutcome: businessOutcome.trim(),
        systemName: systemName.trim() || undefined,
        actorSet: normalizeActorSetForAdmission(actorSet),
        focusedPilotModeEnabled,
        workflowIntent: CREATE_ARCHITECTURE_INTENT,
        structuredBrief: structuredBriefToPatchPayload(core.structuredBrief),
        expectedUpdatedUtc:
          expectedUpdatedUtc?.trim() || (await getDraftRequest(id)).updatedUtc,
      });

      const questions = await getDraftQuestions(id);
      core.setAllQuestions(questions.selection.allQuestions);
      core.setRequiredMustQuestionKeys(questions.selection.requiredMustQuestionKeys);
      core.setPendingQuestions(questions.selection.pendingMustQuestions);
      core.setSavedLocallyQuestionKeys(new Set());
      core.setViewAllClarifications(false);
      core.setClarificationSelectionHydrated(true);
      setStep(1);
    } catch (error) {
      core.setSubmitError(resolveDraftCreateError(error));
    } finally {
      core.setBusy(false);
    }
  }, [
    actorSet,
    briefTextForAdmission,
    businessOutcome,
    core,
    focusedPilotModeEnabled,
    freeTextIntent,
    isCreateArchitectureFlow,
    priorRunId,
    setStep,
    systemName,
  ]);

  return {
    refreshQuestions,
    hydrateClarificationsFromDraft,
    applyBranchDraft,
    runCreateArchitectureContinuation,
    applyAdmittedRequiredMustQuestionKeysFromDocument,
  };
}
