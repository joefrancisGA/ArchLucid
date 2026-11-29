import type { SecureNowQuestion } from "@/lib/infra-evidence/securenow-question-queue-api";
import { secureNowListedQuestionRowCountsAsReviewableQueueRow } from "@/lib/infra-evidence/securenow-question-queue-api";
import { secureNowQuestionDispositionIsOpen } from "@/lib/infra-evidence/securenow-question-disposition-status";

/** Open diagram questions on the active snapshot — not a usage or engagement count. */
export function countSecureNowOpenDiagramQuestions(
  questions: readonly SecureNowQuestion[],
): number {
  return questions.filter(
    (question) =>
      secureNowListedQuestionRowCountsAsReviewableQueueRow(question)
      && secureNowQuestionDispositionIsOpen(question.status),
  ).length;
}