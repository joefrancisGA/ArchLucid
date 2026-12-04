import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import type { ClosedLoopReasoningResult } from "./architecture-intelligence-types";
import { ArchitectureIntelligenceReasoningResults } from "./ArchitectureIntelligenceReasoningResults";

vi.mock("next/link", () => ({
  default: ({
    children,
    href,
    ...rest
  }: {
    children: React.ReactNode;
    href: string;
    "data-testid"?: string;
  }) => (
    <a href={href} {...rest}>
      {children}
    </a>
  ),
}));

function minimalResult(overrides: Partial<ClosedLoopReasoningResult> = {}): ClosedLoopReasoningResult {
  return {
    model: { elements: [] },
    specialistReviews: [],
    recommendations: [],
    mustNotFailViolations: [],
    ...overrides,
  };
}

describe("ArchitectureIntelligenceReasoningResults", () => {

  it.each([
    { passList: [], expected: "This finding id was not in the integrity-passed list." },
    { passList: undefined, expected: "passed" },
  ])("distinguishes a stored pass list from an omitted one (%o)", ({ passList, expected }) => {
    const finding = { findingId: "f-1", title: "Backup configuration", severity: "Medium", conclusion: "Check backup settings." };
    const result = minimalResult({
      validationResults: [{ findingId: finding.findingId, overallPassedIntegrity: true, escalated: false }],
      ...(passList === undefined ? {} : { integrityPassedFindingIds: passList }),
    });

    render(
      <ArchitectureIntelligenceReasoningResults
        result={result}
        findings={[finding]}
        interviewQuestions={[]}
        interviewAnswers={{}}
        onInterviewAnswerChange={vi.fn()}
        onResubmitAnswers={vi.fn()}
        isBusy={false}
      />,
    );

    expect(screen.getByText(`Integrity: ${expected}`)).toBeInTheDocument();
  });

  it("links adversarial challenges to the verify-hypotheses findings lane when runId is present (TB-2315)", () => {
    const result = minimalResult({
      runId: "run-adv",
      adversarial: {
        challenges: [{ hypothesis: "Backup may fail", falsificationEvidenceNeeded: "DR test logs" }],
      },
    });

    render(
      <ArchitectureIntelligenceReasoningResults
        result={result}
        findings={[]}
        interviewQuestions={[]}
        interviewAnswers={{}}
        onInterviewAnswerChange={vi.fn()}
        onResubmitAnswers={vi.fn()}
        isBusy={false}
      />,
    );

    const link = screen.getByTestId("architecture-intelligence-adversarial-verify-lane-link");
    expect(link).toHaveAttribute(
      "href",
      "/architecture/reviews/run-adv?reviewTab=findings&findingJobView=verify-hypotheses",
    );
  });

  it("shows the recorded inventory probe outcome and coverage in the challenge lane", () => {
    const result = minimalResult({
      adversarial: {
        challenges: [{
          hypothesis: "Public network access is disabled.",
          falsificationEvidenceNeeded: "Check the property.",
          inventoryProbe: { outcome: "Refuted", coverage: "The explicit Azure property only." },
        }],
      },
    });

    render(
      <ArchitectureIntelligenceReasoningResults
        result={result}
        findings={[]}
        interviewQuestions={[]}
        interviewAnswers={{}}
        onInterviewAnswerChange={vi.fn()}
        onResubmitAnswers={vi.fn()}
        isBusy={false}
      />,
    );

    expect(screen.getByText(/refuted\. the explicit azure property only/i)).toBeInTheDocument();
    expect(screen.queryByText(/check the property/i)).not.toBeInTheDocument();
  });

  it("omits verify-hypotheses lane link when adversarial challenges are absent", () => {
    const result = minimalResult({ runId: "run-adv", adversarial: { challenges: [] } });

    render(
      <ArchitectureIntelligenceReasoningResults
        result={result}
        findings={[]}
        interviewQuestions={[]}
        interviewAnswers={{}}
        onInterviewAnswerChange={vi.fn()}
        onResubmitAnswers={vi.fn()}
        isBusy={false}
      />,
    );

    expect(screen.queryByTestId("architecture-intelligence-adversarial-verify-lane-link")).not.toBeInTheDocument();
  });
});
