import { useCallback, useEffect, useRef, useState } from "react";

import {
  buildClarificationRephraseItems,
  buildClarificationRephraseItemsForEmptyKeys,
  mergeRephrasedClarificationAnswers,
  rephraseClarificationAnswersFromExtractedText,
} from "@/lib/api/clarification-answer-rephrase-api";
import { ARCHITECTURE_CREATION_UNIVERSAL_QUESTIONS } from "@/lib/architecture/architecture-creation-question-definition";
import { useEvidenceExtractionProgress, type EvidenceExtractionProgress } from "@/hooks/use-evidence-extraction-progress";
import {
  buildArchitectureIntakeInferenceCorpus,
  clearFailedBinaryDocumentTextExtractions,
  evidenceFilesIncludeBinaryArchitectureDocument,
  evidenceFilesNeedDocumentTextExtraction,
} from "@/lib/evidence-readable-text";
import { filterQualityGatedInferredAnswers, isReadableInferredClarificationAnswer } from "@/lib/inferred-clarification-answer-quality";
import {
  formatDroppedClarificationExtractsSummary,
  listDroppedClarificationExtracts,
} from "@/lib/dropped-clarification-extracts";
import {
  UNIVERSAL_INTAKE_INFERENCE_MIN_CORPUS_CHARS,
  canSuggestUniversalIntakeAnswersFromEvidence,
  inferUniversalIntakeAnswerCandidatesFromCorpus,
  inferUniversalIntakeAnswersFromCorpus,
  mergeInferredUniversalIntakeAnswers,
} from "@/lib/universal-intake-answer-inference";

type UseInferredUniversalIntakeAnswersInput = {
  readonly briefText: string;
  readonly evidenceFiles: readonly File[];
  readonly answers: Readonly<Record<string, string>>;
  readonly onAnswersChange: (answers: Readonly<Record<string, string>>) => void;
  readonly blocksLlmRephrase?: boolean;
  readonly isSimulator?: boolean;
  /** When false, skips automatic and manual suggestion runs (for example before clarifications step). */
  readonly enabled?: boolean;
};

type UseInferredUniversalIntakeAnswersResult = {
  readonly inferredQuestionKeys: ReadonlySet<string>;
  readonly rephrasedQuestionKeys: ReadonlySet<string>;
  readonly isExtractingEvidenceText: boolean;
  readonly clarificationSuggestionsUnavailable: boolean;
  readonly canSuggestFromEvidence: boolean;
  readonly suggestAnswersFromEvidence: () => void;
  readonly markQuestionEdited: (questionKey: string) => void;
  readonly evidenceExtractionProgress: EvidenceExtractionProgress;
  readonly droppedClarificationExtractSummary: string | null;
};

/** Prefills empty L0 clarification answers from brief/evidence text without overwriting operator edits. */
export function useInferredUniversalIntakeAnswers(
  input: UseInferredUniversalIntakeAnswersInput,
): UseInferredUniversalIntakeAnswersResult {
  const [inferredQuestionKeys, setInferredQuestionKeys] = useState<ReadonlySet<string>>(() => new Set());
  const [rephrasedQuestionKeys, setRephrasedQuestionKeys] = useState<ReadonlySet<string>>(() => new Set());
  const [isExtractingEvidenceText, setIsExtractingEvidenceText] = useState(false);
  const [clarificationSuggestionsUnavailable, setClarificationSuggestionsUnavailable] = useState(false);
  const [droppedClarificationExtractSummary, setDroppedClarificationExtractSummary] = useState<string | null>(null);
  const lockedQuestionKeysRef = useRef(new Set<string>());
  const onAnswersChangeRef = useRef(input.onAnswersChange);
  const answersRef = useRef(input.answers);
  const inputRef = useRef(input);
  const evidenceExtractionProgress = useEvidenceExtractionProgress();
  const evidenceExtractionProgressRef = useRef(evidenceExtractionProgress);
  // Vitest tears down jsdom before late evidence extraction settles — skip setState then.
  const mountedRef = useRef(true);
  const inferenceGeneration = useRef(0);

  useEffect(() => {
    mountedRef.current = true;

    return () => {
      mountedRef.current = false;
    };
  }, []);

  onAnswersChangeRef.current = input.onAnswersChange;
  answersRef.current = input.answers;
  inputRef.current = input;
  evidenceExtractionProgressRef.current = evidenceExtractionProgress;

  const enabled = input.enabled !== false;

  const canSuggestFromEvidence =
    enabled
    && canSuggestUniversalIntakeAnswersFromEvidence({
      briefText: input.briefText,
      evidenceFiles: input.evidenceFiles,
    });

  const applyInference = useCallback(async (): Promise<void> => {
    const currentInput = inputRef.current;
    const generation = ++inferenceGeneration.current;

    const getEvidenceFilesSelectionKey = (files: readonly File[]) =>
      files
        .map((file) => `${file.name}::${file.size}::${file.lastModified}`)
        .join("||");

    const currentEvidenceFilesKey = getEvidenceFilesSelectionKey(currentInput.evidenceFiles);

    const isCurrentInference = () => {
      const latest = inputRef.current;
      const latestEvidenceFilesKey = getEvidenceFilesSelectionKey(latest.evidenceFiles);
      return mountedRef.current
        && generation === inferenceGeneration.current
        && latest.enabled !== false
        && latest.briefText === currentInput.briefText
        && latestEvidenceFilesKey === currentEvidenceFilesKey
        && latest.blocksLlmRephrase === currentInput.blocksLlmRephrase;
    };
    const progress = evidenceExtractionProgressRef.current;
    const needsDocumentExtraction = evidenceFilesNeedDocumentTextExtraction(currentInput.evidenceFiles);
    const hasBinaryDocuments = evidenceFilesIncludeBinaryArchitectureDocument(currentInput.evidenceFiles);
    const canDraftClarificationAnswers = currentInput.blocksLlmRephrase !== true;

    setIsExtractingEvidenceText(true);

    if (needsDocumentExtraction) {
      progress.begin({
        documentNames: currentInput.evidenceFiles.map((file) => file.name),
        hasBinaryDocuments,
        canDraftClarificationAnswers,
      });
    } else {
      progress.dismiss();
    }

    let suggestedAnswerCount = 0;

    try {
      const corpus = await buildArchitectureIntakeInferenceCorpus(
        {
          briefText: currentInput.briefText,
          evidenceFiles: currentInput.evidenceFiles,
        },
        {
          onStage: (stageId) => {
            if (needsDocumentExtraction && isCurrentInference()) {
              progress.reportStage(stageId);
            }
          },
          onDocumentTextExtracted: ({ characterCount }) => {
            if (needsDocumentExtraction && isCurrentInference()) {
              progress.reportExtractedCharacters(characterCount);
            }
          },
        },
      );

      if (!isCurrentInference()) {
        return;
      }

      const hasInferenceSource =
        currentInput.evidenceFiles.length > 0
        || currentInput.briefText.trim().length >= UNIVERSAL_INTAKE_INFERENCE_MIN_CORPUS_CHARS;

      if (needsDocumentExtraction) {
        progress.reportStage("identifying-architecture-content");
      }

      const inferenceCandidates = inferUniversalIntakeAnswerCandidatesFromCorpus(corpus);

      setDroppedClarificationExtractSummary(
        formatDroppedClarificationExtractsSummary(listDroppedClarificationExtracts(inferenceCandidates)),
      );

      const inferredAnswers = inferUniversalIntakeAnswersFromCorpus(corpus);
      let answersToApply = inferredAnswers;
      let appliedRephrasedKeys: readonly string[] = [];

      if (canDraftClarificationAnswers && corpus.trim().length >= UNIVERSAL_INTAKE_INFERENCE_MIN_CORPUS_CHARS) {
        if (needsDocumentExtraction) {
          progress.reportStage("drafting-clarification-answers");
        }

        const rephraseItems = [
          ...buildClarificationRephraseItems({
            inferredAnswers,
            questions: ARCHITECTURE_CREATION_UNIVERSAL_QUESTIONS,
          }),
          ...buildClarificationRephraseItemsForEmptyKeys({
            corpus,
            inferredAnswers,
            questions: ARCHITECTURE_CREATION_UNIVERSAL_QUESTIONS,
            currentAnswers: answersRef.current,
            lockedQuestionKeys: lockedQuestionKeysRef.current,
          }),
        ];

        if (rephraseItems.length > 0) {
          try {
            const rephrased = await rephraseClarificationAnswersFromExtractedText({ items: rephraseItems });

            if (!isCurrentInference()) {
              return;
            }

            const merged = mergeRephrasedClarificationAnswers({
              currentAnswers: answersRef.current,
              inferredAnswers,
              rephrasedAnswers: rephrased.rephrasedAnswers,
              lockedQuestionKeys: lockedQuestionKeysRef.current,
            });
            const suggestedAnswers: Record<string, string> = {};

            for (const [questionKey, answer] of Object.entries(merged.mergedAnswers)) {
              if (lockedQuestionKeysRef.current.has(questionKey)) {
                continue;
              }

              const existingAnswer = answersRef.current[questionKey]?.trim() ?? "";

              if (existingAnswer.length > 0) {
                continue;
              }

              const trimmedAnswer = answer.trim();

              if (isReadableInferredClarificationAnswer(trimmedAnswer)) {
                suggestedAnswers[questionKey] = trimmedAnswer;
              }
            }

            answersToApply = suggestedAnswers;
            appliedRephrasedKeys = merged.rephrasedQuestionKeys;
          }
          catch {
            answersToApply = filterQualityGatedInferredAnswers(inferredAnswers);
          }
        }
      }
      else {
        answersToApply = filterQualityGatedInferredAnswers(inferredAnswers);
      }

      if (!isCurrentInference()) {
        return;
      }

      const { mergedAnswers, newlyInferredQuestionKeys } = mergeInferredUniversalIntakeAnswers({
        currentAnswers: answersRef.current,
        inferredAnswers: answersToApply,
        lockedQuestionKeys: lockedQuestionKeysRef.current,
      });

      suggestedAnswerCount = newlyInferredQuestionKeys.length;

      setClarificationSuggestionsUnavailable(
        hasInferenceSource
          && corpus.trim().length >= UNIVERSAL_INTAKE_INFERENCE_MIN_CORPUS_CHARS
          && Object.keys(answersToApply).length === 0,
      );

      if (newlyInferredQuestionKeys.length === 0) {
        return;
      }

      onAnswersChangeRef.current(mergedAnswers);
      setInferredQuestionKeys((current) => {
        const next = new Set(current);

        for (const questionKey of newlyInferredQuestionKeys) {
          next.add(questionKey);
        }

        return next;
      });
      setRephrasedQuestionKeys(new Set(appliedRephrasedKeys));
    }
    finally {
      if (needsDocumentExtraction && isCurrentInference()) {
        progress.complete({ suggestedAnswerCount });
      }

      if (isCurrentInference()) {
        setIsExtractingEvidenceText(false);
      }
    }
  }, []);

  useEffect(() => {
    if (!canSuggestFromEvidence) {
      inferenceGeneration.current += 1;
      if (mountedRef.current) {
        setIsExtractingEvidenceText(false);
        evidenceExtractionProgressRef.current.dismiss();
        setClarificationSuggestionsUnavailable(false);
        setDroppedClarificationExtractSummary(null);
      }

      return;
    }

    void applyInference();
  }, [applyInference, canSuggestFromEvidence, enabled, input.briefText, input.blocksLlmRephrase, input.evidenceFiles]);

  const suggestAnswersFromEvidence = useCallback(() => {
    if (!canSuggestFromEvidence || isExtractingEvidenceText) {
      return;
    }

    clearFailedBinaryDocumentTextExtractions(inputRef.current.evidenceFiles);
    void applyInference();
  }, [applyInference, canSuggestFromEvidence, isExtractingEvidenceText]);

  const markQuestionEdited = useCallback((questionKey: string) => {
    lockedQuestionKeysRef.current.add(questionKey);
    setInferredQuestionKeys((current) => {
      if (!current.has(questionKey)) {
        return current;
      }

      const next = new Set(current);
      next.delete(questionKey);

      return next;
    });
    setRephrasedQuestionKeys((current) => {
      if (!current.has(questionKey)) {
        return current;
      }

      const next = new Set(current);
      next.delete(questionKey);

      return next;
    });
  }, []);

  return {
    inferredQuestionKeys,
    rephrasedQuestionKeys,
    isExtractingEvidenceText,
    clarificationSuggestionsUnavailable,
    canSuggestFromEvidence,
    suggestAnswersFromEvidence,
    markQuestionEdited,
    evidenceExtractionProgress,
    droppedClarificationExtractSummary,
  };
}
