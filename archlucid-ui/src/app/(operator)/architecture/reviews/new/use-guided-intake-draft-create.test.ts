import { act, renderHook, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

const { getDraftRequest, getDraftQuestions, initializeArchitectureCreation } = vi.hoisted(() => ({
  getDraftRequest: vi.fn(),
  getDraftQuestions: vi.fn(),
  initializeArchitectureCreation: vi.fn(),
}));

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/new",
  useSearchParams: () => new URLSearchParams(),
}));

vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => ({ isWorkingMode: false }),
}));

vi.mock("@/lib/api/draft-intake-api", () => ({
  createDraftRequest: vi.fn(),
  getDraftQuestions,
  getDraftRequest,
  patchDraftRequest: vi.fn(),
}));

vi.mock("@/lib/architecture/architecture-creation-init", () => ({
  architectureCreationDefaultActorSet: vi.fn(() => ({ actors: [] })),
  applyArchitectureCreationDraftToFormState: vi.fn(),
  initializeArchitectureCreation,
}));

vi.mock("@/lib/architecture/architecture-draft-structured-brief", () => ({
  structuredBriefToPatchPayload: vi.fn(),
}));

vi.mock("@/lib/architecture/architecture-draft-blocked-reason", () => ({
  architectureDraftBlockedReason: vi.fn(() => null),
  architectureDraftCreateMutationBlockedReason: vi.fn(() => null),
}));

vi.mock("@/lib/api-load-failure", () => ({
  toApiLoadFailure: vi.fn((error: unknown) => error),
}));

vi.mock("@/lib/architecture/architecture-creation-session", () => ({
  writeArchitectureCreationDraftId: vi.fn(),
}));

vi.mock("@/lib/architecture/architecture-workflow-intent", () => ({
  CREATE_ARCHITECTURE_INTENT: "create-architecture",
  START_REVIEW_INTENT: "start-review",
}));

vi.mock("@/lib/architecture/architecture-draft-handoff-gate", () => ({
  architectureDraftSpawnedRunId: vi.fn(() => null),
}));

vi.mock("@/lib/architecture/architecture-draft-intake-mode", () => ({
  isGuidedIntakeAccessBlocked: vi.fn(() => false),
  resolveGuidedIntakeBlockedRedirectHref: vi.fn(() => "/architecture/reviews/new"),
}));

vi.mock("@/lib/guided-intake-clarification-progress", () => ({
  mergeAdmittedRequiredMustQuestionKeys: vi.fn(),
}));


import { applyArchitectureCreationDraftToFormState } from "@/lib/architecture/architecture-creation-init";
import { useGuidedIntakeDraftCreate } from "./use-guided-intake-draft-create";

describe("useGuidedIntakeDraftCreate", () => {  it("reloads guided intake when sourceArchitectureId changes without remounting", async () => {
    const setSystemName = vi.fn();
    const setFreeTextIntent = vi.fn();
    const setBusinessOutcome = vi.fn();
    const setActorSet = vi.fn();
    const core = {
      setDraftId: vi.fn(),
      setDraftStatus: vi.fn(),
      setLinkedSpawnedRunId: vi.fn(),
      setStructuredBrief: vi.fn(),
      setSubmitError: vi.fn(),
      setAdmittedRequiredMustQuestionKeys: vi.fn((updater: (current: string[]) => string[]) => updater([])),
    };

    vi.mocked(applyArchitectureCreationDraftToFormState).mockImplementation((draft: { document?: { freeTextIntent?: string; businessOutcome?: string; systemName?: string } }) => ({
      freeTextIntent: draft?.document?.freeTextIntent ?? "",
      businessOutcome: draft?.document?.businessOutcome ?? "",
      systemName: draft?.document?.systemName ?? "",
      structuredBrief: {},
    }));

    getDraftRequest.mockImplementation(async (id: string) => ({
      draftId: id,
      status: "Draft",
      document: {
        freeTextIntent: `intent-${id}`,
        businessOutcome: `outcome-${id}`,
        systemName: id === "architecture-a" ? "System A" : "System B",
        actorSet: { actors: [] },
      },
    }));

    const { rerender } = renderHook(
      ({ sourceArchitectureId }: { sourceArchitectureId: string }) =>
        useGuidedIntakeDraftCreate({
          core: core as never,
          form: { setFreeTextIntent, setBusinessOutcome, setSystemName, setActorSet } as never,
          isCreateArchitectureFlow: false,
          navigate: vi.fn(),
          priorRunId: null,
          setStep: vi.fn(),
          sourceArchitectureId,
        }),
      { initialProps: { sourceArchitectureId: "architecture-a" } },
    );

    await waitFor(() => {
      expect(setSystemName).toHaveBeenCalledWith("System A");
    });

    setSystemName.mockClear();
    rerender({ sourceArchitectureId: "architecture-b" });

    await waitFor(() => {
      expect(getDraftRequest).toHaveBeenCalledWith("architecture-b");
      expect(setSystemName).toHaveBeenCalledWith("System B");
    });
  });

  it("reports a source-architecture load failure instead of leaving an unhandled rejection", async () => {
    const failure = new Error("source architecture unavailable");
    getDraftRequest.mockRejectedValueOnce(failure);
    const setSubmitError = vi.fn();

    renderHook(() =>
      useGuidedIntakeDraftCreate({
        core: { setSubmitError } as never,
        form: {} as never,
        isCreateArchitectureFlow: false,
        navigate: vi.fn(),
        priorRunId: null,
        setStep: vi.fn(),
        sourceArchitectureId: "architecture-123",
      }),
    );

    await waitFor(() => {
      expect(setSubmitError).toHaveBeenCalledWith(failure);
    });
  });

  it("reports create-architecture initialization failure instead of leaving an unhandled rejection", async () => {
    const failure = new Error("create architecture unavailable");
    initializeArchitectureCreation.mockRejectedValueOnce(failure);
    const setSubmitError = vi.fn();

    renderHook(() =>
      useGuidedIntakeDraftCreate({
        core: { setSubmitError } as never,
        form: {} as never,
        isCreateArchitectureFlow: true,
        navigate: vi.fn(),
        priorRunId: null,
        setStep: vi.fn(),
        sourceArchitectureId: "",
      }),
    );

    await waitFor(() => {
      expect(setSubmitError).toHaveBeenCalledWith(failure);
    });
  });

  it("reports clarification hydration failure instead of rejecting session restore", async () => {
    const failure = new Error("clarifications unavailable");
    getDraftQuestions.mockRejectedValueOnce(failure);
    const setSubmitError = vi.fn();
    const core = {
      setClarificationSelectionHydrated: vi.fn(),
      setAllQuestions: vi.fn(),
      setRequiredMustQuestionKeys: vi.fn(),
      setPendingQuestions: vi.fn(),
      setSubmitError,
    } as never;
    const { result } = renderHook(() =>
      useGuidedIntakeDraftCreate({
        core,
        form: {
          setFreeTextIntent: vi.fn(),
          setBusinessOutcome: vi.fn(),
          setSystemName: vi.fn(),
          setActorSet: vi.fn(),
        } as never,
        isCreateArchitectureFlow: false,
        navigate: vi.fn(),
        priorRunId: null,
        setStep: vi.fn(),
        sourceArchitectureId: "",
      }),
    );

    await act(async () => {
      await result.current.hydrateClarificationsFromDraft("draft-1");
    });

    expect(setSubmitError).toHaveBeenCalledWith(failure);
  });

  it("reports branch clarification refresh failure instead of rejecting branch selection", async () => {
    const failure = new Error("branch clarifications unavailable");
    getDraftQuestions.mockRejectedValueOnce(failure);
    const setSubmitError = vi.fn();
    const core = {
      setDraftId: vi.fn(),
      setDraftStatus: vi.fn(),
      setParentDraftId: vi.fn(),
      setParentSpawnedRunId: vi.fn(),
      setAnswers: vi.fn(),
      setSavedLocallyQuestionKeys: vi.fn(),
      setAdmittedRequiredMustQuestionKeys: vi.fn(),
      setSubmitError,
    } as never;
    const { result } = renderHook(() =>
      useGuidedIntakeDraftCreate({
        core,
        form: {
          setFreeTextIntent: vi.fn(),
          setBusinessOutcome: vi.fn(),
          setSystemName: vi.fn(),
          setActorSet: vi.fn(),
        } as never,
        isCreateArchitectureFlow: false,
        navigate: vi.fn(),
        priorRunId: null,
        setStep: vi.fn(),
        sourceArchitectureId: "",
      }),
    );

    await act(async () => {
      await result.current.applyBranchDraft({
        parentDraftId: "parent-draft",
        parentSpawnedRunId: null,
        branch: {
          draftId: "branch-draft",
          status: "Draft",
          document: {
            freeTextIntent: "Review the branch.",
            businessOutcome: "Reduce operational risk.",
            systemName: "Branch architecture",
            actorSet: { actors: [] },
          },
        },
      } as never);
    });

    expect(setSubmitError).toHaveBeenCalledWith(failure);
  });
});
