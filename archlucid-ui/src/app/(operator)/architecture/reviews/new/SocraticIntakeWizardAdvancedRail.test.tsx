import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("@/components/draft-intake/DraftIntakeAdvancedSection", () => ({
  DraftIntakeAdvancedSection: ({ children }: { children?: React.ReactNode }) => (
    <div>{children}</div>
  ),
}));

const reasoningPanel = vi.fn((_props: { disabled?: boolean }) => (
  <div data-testid="reasoning-panel" />
));
const whatIfPanel = vi.fn((_props: { disabled?: boolean }) => <div data-testid="what-if-panel" />);

vi.mock("@/components/draft-intake/DraftIntakeReasoningPanel", () => ({
  DraftIntakeReasoningPanel: (props: { disabled?: boolean }) => reasoningPanel(props),
}));

vi.mock("@/components/draft-intake/DraftIntakeWhatIfBranchPanel", () => ({
  DraftIntakeWhatIfBranchPanel: (props: { disabled?: boolean }) => whatIfPanel(props),
}));

import { SocraticIntakeWizardAdvancedRail } from "./SocraticIntakeWizardAdvancedRail";

const baseProps = {
  draftId: "draft-1",
  draftStatus: "Admitted" as const,
  busy: false,
  blocksLlmExecution: false,
  freeTextIntent: "intent",
  businessOutcome: "outcome",
  systemName: "system",
  allQuestions: [],
  pendingQuestions: [],
  onBranched: vi.fn(),
};

describe("SocraticIntakeWizardAdvancedRail", () => {
  it("disables LLM panels when the monthly budget gate blocks execution", () => {
    render(<SocraticIntakeWizardAdvancedRail {...baseProps} blocksLlmExecution />);

    expect(reasoningPanel).toHaveBeenCalledWith(expect.objectContaining({ disabled: true }));
    expect(whatIfPanel).toHaveBeenCalledWith(expect.objectContaining({ disabled: true }));
    expect(screen.getByTestId("what-if-panel")).toBeInTheDocument();
  });
});