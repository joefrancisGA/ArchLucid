"use client";

import { usePathname, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";

import { CLOUD_TARGET_QUESTION_KEY } from "@/components/draft-intake/DraftIntakeRequiredClarificationField";
import { commitHrefIfChanged } from "@/lib/navigation/replace-if-href-changed";
import {
  searchParamFromRouterSearchParams,
  searchParamsQueryStringForHrefWrite,
} from "@/lib/navigation/search-params-query-string";
import { mapNormalizedCloudProvider } from "@/lib/coverage-preview";
import { useLlmMonthlyBudgetExecutionGate } from "@/hooks/use-llm-monthly-budget-execution-gate";
import { useAgentExecutionMode } from "@/hooks/use-agent-execution-mode";
import { useInferredUniversalIntakeAnswers } from "@/hooks/use-inferred-universal-intake-answers";
import { useReviewsNewSuppressWizardResumePrompt } from "@/hooks/use-reviews-new-suppress-wizard-resume-prompt";
import { useWizardSessionPersistence } from "@/hooks/use-wizard-session-persistence";
import { useReviewCreationProgress } from "@/hooks/use-review-creation-progress";
import { useWorkspaceSystemNameAvailability } from "@/hooks/use-workspace-system-name-availability";
import { type CreateArchitectureRunRequestPayload } from "@/lib/api";
import { getPriorPackageSemanticCounts } from "@/lib/api/draft-intake-api-crud";
import { useRunSummaryQuery } from "@/hooks/use-run-summary-query";
import { ARCHITECTURE_REQUEST_DESCRIPTION_MAX_LENGTH } from "@/lib/architecture/architecture-request-limits";
import {
  mergeScopeBulletsIntoBrief,
  type ScopeUnderstandingBullet,
} from "@/lib/architecture/architecture-scope-understanding-check";
import { ARCHITECTURE_DRAFT_UNKNOWN_CONFIRM_LABEL } from "@/lib/architecture/architecture-draft-structured-brief";
import { deriveEvidencePresenceFromFileNames } from "@/lib/evidence-gap-forecast";
import { evidenceFilesIncludeBinaryArchitectureDocument } from "@/lib/evidence-readable-text";
import { applyFocusedPilotModePolicyReferences } from "@/lib/focused-pilot-mode-policy-packs";
import { readIncrementalRereviewFromSearch } from "@/lib/review-quality/incremental-rereview-handoff";
import { resolveScopeGateOpenTransition } from "@/lib/architecture/scope-gate-open-setter";
import { parseScopeGateOpenFromSearch, scopeGateHrefFromSearch } from "@/lib/architecture/scope-gate-url";
import { evaluatePolicyPackCloudMismatch } from "@/lib/review-quality/review-intake-quality-gates";
import {
  priorPackageInheritedSemanticSummary,
  priorPackageInheritedTitle,
  readPriorRunIdFromSearch,
} from "@/lib/second-review-prior-package";
import { readActiveTenantContext } from "@/lib/active-tenant-context-display";
import {
  buildEvidenceBackedIntakeBrief,
  describeFirstPilotStartBlocker,
  FIRST_PILOT_MIN_BRIEF_CHARS,
  FIRST_PILOT_MIN_TITLE_CHARS,
  formatFirstPilotIntakeWriteDestination,
  normalizeFirstPilotReviewTitle,
} from "@/lib/first-pilot-intake";
import {
  needsQuickStartLimitedEvidenceAcknowledgment,
  type QuickStartAnalyzableEvidenceInput,
} from "@/lib/first-pilot-analyzable-evidence";
import { resolveReviewIntakeExampleTemplateFromSearchParams } from "@/lib/operator/operator-home-example-request";
import { ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT } from "@/lib/operator/operator-scope-storage";
import { projectUniversalIntakeAnswersOntoCreateRunPayload } from "@/lib/universal-intake-answer-projection";
import { buildIntakeTransparencyTrail } from "@/lib/universal-intake-must-completeness";
import { WIZARD_SESSION_IDS, wizardSessionHasTextContent } from "@/lib/wizard-session-persistence";

import { buildFirstPilotPayload, FIRST_PILOT_REQUIRED_CAPABILITIES } from "./first-pilot-intake-payload";
import { useFirstPilotIntakeSubmit } from "./use-first-pilot-intake-submit";

type FirstPilotIntakeSessionState = {
  readonly runTitle: string;
  readonly briefText: string;
  readonly focusedPilotModeEnabled: boolean;
  readonly l0Answers: Readonly<Record<string, string>>;
  readonly l0SkippedQuestionKeys: readonly string[];
  readonly scopeGateOpen: boolean;
  readonly scopeBullets: readonly ScopeUnderstandingBullet[];
};

export type FirstPilotIntakeWizardProps = {
  readonly onRunCreatedNavigate?: (runId: string) => void;
};

export function useFirstPilotIntakeWizard(props: FirstPilotIntakeWizardProps) {
  const { onRunCreatedNavigate } = props;
  const pathname = usePathname() ?? "/architecture/reviews/new";
  const searchParams = useSearchParams();
  const searchParamsRef = useRef(searchParams);
  searchParamsRef.current = searchParams;
  const urlScopeGateOpen = parseScopeGateOpenFromSearch(searchParams.get("scopeGate"));
  const { status: llmBudgetStatus, blocksLlmExecution } = useLlmMonthlyBudgetExecutionGate();
  const { isSimulator } = useAgentExecutionMode();
  const exampleTemplatePrefillAppliedIdRef = useRef<string | null>(null);
  const priorTitlePrefilledForRunIdRef = useRef<string | null>(null);
  const priorTitlePrefilledValueRef = useRef<string | null>(null);
  const priorRunIdFromSearch = useMemo(() => readPriorRunIdFromSearch(searchParams), [searchParams]);
  const isSecondReviewContinuation = searchParams?.get("intent")?.trim() === "revised-clone";
  const priorRunIdForTitlePrefill = isSecondReviewContinuation ? priorRunIdFromSearch : null;
  const priorRunId = priorRunIdFromSearch;
  const incrementalRereview = useMemo(
    () => readIncrementalRereviewFromSearch(new URLSearchParams(searchParams?.toString() ?? "")),
    [searchParams],
  );
  const [inheritedPriorTitle, setInheritedPriorTitle] = useState<string | null>(null);
  const [inheritedSemanticSummary, setInheritedSemanticSummary] = useState<string | null>(null);

  const exampleTemplate = useMemo(
    () =>
      resolveReviewIntakeExampleTemplateFromSearchParams((key) => searchParams?.get(key) ?? null).template,
    [searchParams],
  );

  const [runTitle, setRunTitle] = useState("");
  const [briefText, setBriefText] = useState("");
  const [evidenceFiles, setEvidenceFiles] = useState<File[]>([]);
  const [limitedEvidenceAnalysisAcknowledged, setLimitedEvidenceAnalysisAcknowledged] = useState(false);
  const [focusedPilotModeEnabled, setFocusedPilotModeEnabled] = useState(true);
  const [l0Answers, setL0Answers] = useState<Readonly<Record<string, string>>>({});
  const [l0SkippedQuestionKeys, setL0SkippedQuestionKeys] = useState<ReadonlySet<string>>(() => new Set());
  const {
    inferredQuestionKeys: inferredL0QuestionKeys,
    rephrasedQuestionKeys: rephrasedL0QuestionKeys,
    isExtractingEvidenceText,
    clarificationSuggestionsUnavailable,
    canSuggestFromEvidence,
    suggestAnswersFromEvidence,
    markQuestionEdited: markL0QuestionEdited,
    evidenceExtractionProgress,
  } = useInferredUniversalIntakeAnswers({
    briefText,
    evidenceFiles,
    answers: l0Answers,
    onAnswersChange: setL0Answers,
    blocksLlmRephrase: blocksLlmExecution,
    isSimulator,
  });
  const [scopeGateOpen, setScopeGateOpenState] = useState(urlScopeGateOpen);
  const scopeGateOpenRef = useRef(scopeGateOpen);
  scopeGateOpenRef.current = scopeGateOpen;
  const [scopeBullets, setScopeBullets] = useState<ScopeUnderstandingBullet[]>([]);

  const setScopeGateOpen = useCallback(
    (next: boolean | ((open: boolean) => boolean)) => {
      setScopeGateOpenState((current) => {
        const { resolved, shouldSyncUrl } = resolveScopeGateOpenTransition(current, next);

        if (shouldSyncUrl) {
          scopeGateOpenRef.current = resolved;
          commitHrefIfChanged(
            scopeGateHrefFromSearch(
              searchParamsQueryStringForHrefWrite(searchParamsRef.current),
              resolved,
              pathname,
            ),
            {
            notify: false,
          });
        }

        return resolved;
      });
    },
    [pathname],
  );

  useEffect(() => {
    if (scopeGateOpenRef.current !== urlScopeGateOpen) {
      scopeGateOpenRef.current = urlScopeGateOpen;
      setScopeGateOpenState(urlScopeGateOpen);
    }
  }, [urlScopeGateOpen]);

  useEffect(() => {
    const syncScopeGateFromUrl = (): void => {
      const next = parseScopeGateOpenFromSearch(
        searchParamFromRouterSearchParams(searchParamsRef.current, "scopeGate"),
      );

      if (scopeGateOpenRef.current === next) {
        return;
      }

      scopeGateOpenRef.current = next;
      setScopeGateOpenState(next);
    };

    syncScopeGateFromUrl();
    window.addEventListener("popstate", syncScopeGateFromUrl);

    return () => {
      window.removeEventListener("popstate", syncScopeGateFromUrl);
    };
  }, []);

  const [writeDestination, setWriteDestination] = useState(() =>
    formatFirstPilotIntakeWriteDestination(readActiveTenantContext()),
  );
  const creationProgress = useReviewCreationProgress();
  const sessionState = useMemo<FirstPilotIntakeSessionState>(
    () => ({
      runTitle,
      briefText,
      focusedPilotModeEnabled,
      l0Answers,
      l0SkippedQuestionKeys: [...l0SkippedQuestionKeys],
      scopeGateOpen,
      scopeBullets,
    }),
    [
      briefText,
      focusedPilotModeEnabled,
      l0Answers,
      l0SkippedQuestionKeys,
      runTitle,
      scopeBullets,
      scopeGateOpen,
    ],
  );
  const handleSessionRestore = useCallback(
    (snapshot: { state: FirstPilotIntakeSessionState }) => {
      if (
        wizardSessionHasTextContent(snapshot.state.runTitle) ||
        wizardSessionHasTextContent(snapshot.state.briefText)
      ) {
        exampleTemplatePrefillAppliedIdRef.current = exampleTemplate?.id ?? "__session_restored__";
      }

      setRunTitle(snapshot.state.runTitle);
      setBriefText(snapshot.state.briefText);
      setFocusedPilotModeEnabled(snapshot.state.focusedPilotModeEnabled);
      setL0Answers(snapshot.state.l0Answers);
      setL0SkippedQuestionKeys(new Set(snapshot.state.l0SkippedQuestionKeys));
      setScopeBullets([...(snapshot.state.scopeBullets ?? [])]);
      setScopeGateOpen(snapshot.state.scopeGateOpen === true);
    },
    [exampleTemplate?.id, setScopeGateOpen],
  );
  const wizardSession = useWizardSessionPersistence({
    wizardId: WIZARD_SESSION_IDS.reviewsNewQuickStart,
    stepIndex: 0,
    state: sessionState,
    hasSaveableContent: (state) =>
      wizardSessionHasTextContent(state.runTitle) || wizardSessionHasTextContent(state.briefText),
    onRestore: handleSessionRestore,
  });
  const suppressWizardResumePrompt = useReviewsNewSuppressWizardResumePrompt();

  useEffect(() => {
    const refreshWriteDestination = () => {
      setWriteDestination(formatFirstPilotIntakeWriteDestination(readActiveTenantContext()));
    };

    refreshWriteDestination();
    window.addEventListener(ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT, refreshWriteDestination);

    return () => {
      window.removeEventListener(ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT, refreshWriteDestination);
    };
  }, []);

  useEffect(() => {
    if (exampleTemplate === null) {
      return;
    }

    if (exampleTemplatePrefillAppliedIdRef.current === exampleTemplate.id) {
      return;
    }

    const hasContent =
      wizardSessionHasTextContent(runTitle) ||
      wizardSessionHasTextContent(briefText);
    const appliedTemplateId = exampleTemplatePrefillAppliedIdRef.current;

    if (hasContent && appliedTemplateId === null) {
      exampleTemplatePrefillAppliedIdRef.current = exampleTemplate.id;

      return;
    }

    if (hasContent && appliedTemplateId === "__session_restored__") {
      return;
    }

    exampleTemplatePrefillAppliedIdRef.current = exampleTemplate.id;
    setRunTitle(exampleTemplate.title);
    setBriefText(exampleTemplate.briefText);
  }, [briefText, exampleTemplate, runTitle]);

  const priorSummaryQuery = useRunSummaryQuery(priorRunIdForTitlePrefill ?? "", {
    enabled: priorRunIdForTitlePrefill !== null,
  });

  useEffect(() => {
    if (priorRunIdForTitlePrefill === null) {
      setInheritedPriorTitle(null);
      priorTitlePrefilledForRunIdRef.current = null;
      priorTitlePrefilledValueRef.current = null;

      return;
    }

    if (!priorSummaryQuery.isFetched || priorSummaryQuery.data === undefined) {
      return;
    }

    const inheritedTitle = priorPackageInheritedTitle(priorSummaryQuery.data);

    if (inheritedTitle.length === 0) {
      return;
    }

    const previousPrefilledRunId = priorTitlePrefilledForRunIdRef.current;
    const previousPrefilledTitle = priorTitlePrefilledValueRef.current;

    priorTitlePrefilledForRunIdRef.current = priorRunIdForTitlePrefill;
    priorTitlePrefilledValueRef.current = inheritedTitle;

    setInheritedPriorTitle(inheritedTitle);
    setRunTitle((current) => {
      if (current.trim().length === 0) {
        return inheritedTitle;
      }

      if (
        previousPrefilledRunId !== null &&
        previousPrefilledRunId !== priorRunIdForTitlePrefill &&
        previousPrefilledTitle !== null &&
        current === previousPrefilledTitle
      ) {
        return inheritedTitle;
      }

      return current;
    });
  }, [priorRunIdForTitlePrefill, priorSummaryQuery.data, priorSummaryQuery.isFetched]);

  useEffect(() => {
    if (priorRunIdForTitlePrefill === null) {
      setInheritedSemanticSummary(null);

      return;
    }

    setInheritedSemanticSummary(null);

    const priorRunIdForCounts = priorRunIdForTitlePrefill;
    let cancelled = false;

    void getPriorPackageSemanticCounts(priorRunIdForCounts)
      .then((counts) => {
        if (cancelled || counts === null) {
          return;
        }

        setInheritedSemanticSummary(priorPackageInheritedSemanticSummary(counts));
      })
      .catch(() => {
        if (!cancelled) {
          setInheritedSemanticSummary(null);
        }
      });

    return () => {
      cancelled = true;
    };
  }, [priorRunIdForTitlePrefill]);

  const resolvedBrief = useMemo(
    () => buildEvidenceBackedIntakeBrief(runTitle, evidenceFiles, briefText),
    [briefText, evidenceFiles, runTitle],
  );
  const scopeUnderstandingInput = useMemo(
    () => ({
      architectureName: normalizeFirstPilotReviewTitle(runTitle),
      businessOutcome: briefText,
      architectureOverview: briefText,
    }),
    [briefText, runTitle],
  );
  const evidencePresence = useMemo(() => {
    const fileNames = evidenceFiles.map((file) => file.name);
    const base = deriveEvidencePresenceFromFileNames(fileNames);

    if (briefText.trim().length >= FIRST_PILOT_MIN_BRIEF_CHARS) {
      return { ...base, hasArchitectureBrief: true };
    }

    return base;
  }, [briefText, evidenceFiles]);

  const evidenceFileNames = useMemo(() => evidenceFiles.map((file) => file.name), [evidenceFiles]);
  const showBinaryDocumentReadAfterUploadHelper = useMemo(
    () => evidenceFilesIncludeBinaryArchitectureDocument(evidenceFiles),
    [evidenceFiles],
  );
  const analyzableEvidenceInput = useMemo<QuickStartAnalyzableEvidenceInput>(
    () => ({
      operatorBrief: briefText,
      evidenceFileNames,
      limitedEvidenceAnalysisAcknowledged,
    }),
    [briefText, evidenceFileNames, limitedEvidenceAnalysisAcknowledged],
  );
  const showLimitedEvidenceAcknowledgment = useMemo(
    () => needsQuickStartLimitedEvidenceAcknowledgment(analyzableEvidenceInput),
    [analyzableEvidenceInput],
  );

  const intakeReadiness = {
    title: runTitle,
    brief: briefText,
    evidenceFileCount: evidenceFiles.length,
    evidenceFileNames,
    limitedEvidenceAnalysisAcknowledged,
    l0Must: {
      answers: l0Answers,
      skippedQuestionKeys: l0SkippedQuestionKeys,
    },
  };

  const policyReferences = useMemo(
    () => applyFocusedPilotModePolicyReferences([], focusedPilotModeEnabled),
    [focusedPilotModeEnabled],
  );
  const cloudTargetAnswer = l0Answers[CLOUD_TARGET_QUESTION_KEY]?.trim() ?? "";
  const cloudTargetForMismatch =
    cloudTargetAnswer === ARCHITECTURE_DRAFT_UNKNOWN_CONFIRM_LABEL || cloudTargetAnswer.length === 0
      ? "none"
      : cloudTargetAnswer.toLowerCase();
  const policyPackCloudMismatch = evaluatePolicyPackCloudMismatch(cloudTargetForMismatch, policyReferences);

  const startBlockerInput = useMemo(
    () => ({
      intake: intakeReadiness,
      policyPackCloudMismatch,
      scopeGateOpen,
      briefExceedsMaxLength: resolvedBrief.length > ARCHITECTURE_REQUEST_DESCRIPTION_MAX_LENGTH,
      maxBriefLength: ARCHITECTURE_REQUEST_DESCRIPTION_MAX_LENGTH,
    }),
    [intakeReadiness, policyPackCloudMismatch, resolvedBrief.length, scopeGateOpen],
  );

  const startBlocker = describeFirstPilotStartBlocker(startBlockerInput);

  const systemNameAvailability = useWorkspaceSystemNameAvailability({
    systemName: runTitle,
    excludeRunId: priorRunId,
    minTrimmedLength: FIRST_PILOT_MIN_TITLE_CHARS,
    enabled: !creationProgress.isActive,
  });

  const canStart =
    startBlocker === null &&
    !creationProgress.isActive &&
    !blocksLlmExecution &&
    !systemNameAvailability.blocksSubmit &&
    !systemNameAvailability.validating;

  const buildSubmitBody = useCallback(
    (filesToUpload: readonly File[]): CreateArchitectureRunRequestPayload => {
      const briefWithScope = mergeScopeBulletsIntoBrief(scopeBullets, resolvedBrief);
      const intakeTransparencyTrail = buildIntakeTransparencyTrail(l0SkippedQuestionKeys);
      const basePayload = buildFirstPilotPayload(
        runTitle,
        briefWithScope,
        FIRST_PILOT_REQUIRED_CAPABILITIES,
        focusedPilotModeEnabled,
        priorRunId,
      );

      return projectUniversalIntakeAnswersOntoCreateRunPayload(
        basePayload,
        l0Answers,
        l0SkippedQuestionKeys,
        intakeTransparencyTrail,
        {
          pendingEvidenceFileNames: filesToUpload.map((file) => file.name),
          limitedEvidenceAnalysisAcknowledged,
          operatorBriefCharacterCount: briefText.trim().length,
        },
      );
    },
    [
      briefText,
      focusedPilotModeEnabled,
      l0Answers,
      l0SkippedQuestionKeys,
      limitedEvidenceAnalysisAcknowledged,
      priorRunId,
      resolvedBrief,
      runTitle,
      scopeBullets,
    ],
  );

  const { clientValidationMessage, setClientValidationMessage, submitRun, recheckUnresolvedRun } =
    useFirstPilotIntakeSubmit({
      startBlockerInput,
      canStart,
      resolvedBrief,
      evidenceFiles,
      setEvidenceFiles,
      exampleTemplate,
      buildSubmitBody,
      onRunCreatedNavigate,
      clearWizardSession: wizardSession.clearSession,
      creationProgress,
    });

  return {
    llmBudgetStatus,
    blocksLlmExecution,
    exampleTemplate,
    incrementalRereview,
    inheritedPriorTitle,
    inheritedSemanticSummary,
    runTitle,
    setRunTitle,
    briefText,
    setBriefText,
    evidenceFiles,
    setEvidenceFiles,
    limitedEvidenceAnalysisAcknowledged,
    setLimitedEvidenceAnalysisAcknowledged,
    focusedPilotModeEnabled,
    setFocusedPilotModeEnabled,
    l0Answers,
    setL0Answers,
    l0SkippedQuestionKeys,
    setL0SkippedQuestionKeys,
    inferredL0QuestionKeys,
    rephrasedL0QuestionKeys,
    isSimulator,
    isExtractingEvidenceText,
    clarificationSuggestionsUnavailable,
    canSuggestFromEvidence,
    suggestAnswersFromEvidence,
    markL0QuestionEdited,
    evidenceExtractionProgress,
    scopeGateOpen,
    setScopeGateOpen,
    scopeBullets,
    setScopeBullets,
    scopeUnderstandingInput,
    writeDestination,
    creationProgress,
    wizardSession,
    suppressWizardResumePrompt,
    evidencePresence,
    evidenceFileNames,
    showBinaryDocumentReadAfterUploadHelper,
    showLimitedEvidenceAcknowledgment,
    policyPackCloudMismatch,
    coveragePreviewCloudProvider: mapNormalizedCloudProvider(cloudTargetForMismatch),
    coveragePreviewDescriptionText: resolvedBrief,
    coveragePreviewSecurityIntakeAnswer: l0Answers["l0.pillar.security"]?.trim() ?? "",
    startBlocker,
    systemNameAvailability,
    clientValidationMessage,
    setClientValidationMessage,
    submitRun,
    recheckUnresolvedRun,
  };
}

export type FirstPilotIntakeWizardState = ReturnType<typeof useFirstPilotIntakeWizard>;
