import { beforeEach, describe, expect, it, vi } from "vitest";
import { renderHook, act } from "@testing-library/react";

import { useArchitectureIntelligenceActions } from "./use-architecture-intelligence-actions";
import type { UseArchitectureIntelligenceProductContextResult } from "./use-architecture-intelligence-product-context";

vi.mock("./architecture-intelligence-client-api", async (importOriginal) => {
  const actual = await importOriginal<typeof import("./architecture-intelligence-client-api")>();
  return {
    ...actual,
    postJson: vi.fn(),
    getJson: vi.fn(),
  };
});

import { getJson, postJson } from "./architecture-intelligence-client-api";


function createContextWithLiveGeneration(
  overrides: Partial<UseArchitectureIntelligenceProductContextResult> = {},
): UseArchitectureIntelligenceProductContextResult {
  const actionGenerationRef = { current: 0 };
  const invalidateInFlightActions = () => {
    actionGenerationRef.current += 1;
  };

  return createContext({
    actionGenerationRef,
    invalidateInFlightActions,
    ...overrides,
  });
}

function createContext(
  overrides: Partial<UseArchitectureIntelligenceProductContextResult> = {},
): UseArchitectureIntelligenceProductContextResult {
  return {
    architectureDescription: "",
    prioritiesRaw: "",
    interviewAnswers: {},
    publishToProduct: false,
    activeRunId: null,
    hydratedSourceTexts: [
      {
        fileName: "network-diagram.png",
        contentType: "image/png",
        content: "attachment body",
      },
    ],
    reviewTier: "Standard",
    canAnalyzeHydratedReview: false,
    setLoadingAction: vi.fn(),
    setError: vi.fn(),
    setPublishToProduct: vi.fn(),
    setRunState: vi.fn(),
    setInterviewAnswers: vi.fn(),
    setActiveRunId: vi.fn(),
    setHydratedSourceTexts: vi.fn(),
    setArchitectureDescription: vi.fn(),
    setPrioritiesRaw: vi.fn(),
    markProductContextLoaded: vi.fn(),
    loadingAction: null,
    actionGenerationRef: { current: 0 },
    invalidateInFlightActions: vi.fn(),
    ...overrides,
  } as UseArchitectureIntelligenceProductContextResult;
}

describe("useArchitectureIntelligenceActions", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("runReasoning posts attachment-only hydrated intake when the textarea is empty", async () => {
    const postJsonMock = vi.mocked(postJson);
    postJsonMock.mockResolvedValue({
      runId: "run-1",
      specialistReviews: [],
    });

    const ctx = createContext();
    const { result } = renderHook(() => useArchitectureIntelligenceActions(ctx));

    await act(async () => {
      await result.current.runReasoning();
    });

    expect(postJsonMock).toHaveBeenCalledOnce();
    expect(
      vi
        .mocked(ctx.setError)
        .mock.calls.some((call) => typeof call[0] === "string" && call[0].length > 0),
    ).toBe(false);
  });

  it("analyzeThisReview posts when attachment-only hydrated intake can analyze", async () => {
    const postJsonMock = vi.mocked(postJson);
    postJsonMock.mockResolvedValue({
      runId: "run-1",
      specialistReviews: [],
    });

    const ctx = createContext({
      activeRunId: "run-1",
      canAnalyzeHydratedReview: true,
    });
    const { result } = renderHook(() => useArchitectureIntelligenceActions(ctx));

    await act(async () => {
      await result.current.analyzeThisReview();
    });

    expect(postJsonMock).toHaveBeenCalledOnce();
    const body = postJsonMock.mock.calls[0]?.[1] as { publishToProduct?: boolean };
    expect(body.publishToProduct).toBe(true);
  });

  it("clears prior reasoning output before a golden test POST", async () => {
    const postJsonMock = vi.mocked(postJson);
    let resolvePost: (value: unknown) => void;
    const postPromise = new Promise((resolve) => {
      resolvePost = resolve;
    });
    postJsonMock.mockReturnValue(postPromise as Promise<unknown>);

    const ctx = createContext({
      architectureDescription: "Brief",
    });
    const { result } = renderHook(() => useArchitectureIntelligenceActions(ctx));

    let runPromise: Promise<void>;
    act(() => {
      runPromise = result.current.runGoldenTest();
    });

    expect(vi.mocked(ctx.setRunState).mock.calls.some((call) => call[0] === null)).toBe(true);

    await act(async () => {
      resolvePost!({ specialistReviews: [] });
      await runPromise!;
    });
  });
  it("clears prior reasoning output before golden fixture GET returns", async () => {
    const getJsonMock = vi.mocked(getJson);
    let resolveGet: (value: unknown) => void;
    const getPromise = new Promise((resolve) => {
      resolveGet = resolve;
    });
    getJsonMock.mockReturnValue(getPromise as Promise<unknown>);

    const ctx = createContext();
    const { result } = renderHook(() => useArchitectureIntelligenceActions(ctx));

    let loadPromise: Promise<void>;
    act(() => {
      loadPromise = result.current.loadGoldenFixture();
    });

    expect(vi.mocked(ctx.setRunState).mock.calls.some((call) => call[0] === null)).toBe(true);

    await act(async () => {
      resolveGet!({ sourceTexts: [], declaredPriorities: [] });
      await loadPromise!;
    });
  });

  it("clears prior output before continue-with-answers POST returns", async () => {
    const postJsonMock = vi.mocked(postJson);
    let resolvePost;
    const postPromise = new Promise((resolve) => {
      resolvePost = resolve;
    });
    postJsonMock.mockReturnValue(postPromise);

    const ctx = createContext({
      architectureDescription: "Brief",
      activeRunId: "run-1",
    });
    const { result } = renderHook(() => useArchitectureIntelligenceActions(ctx));

    let continuePromise;
    act(() => {
      continuePromise = result.current.continueWithAnswers();
    });

    expect(vi.mocked(ctx.setRunState).mock.calls.some((call) => call[0] === null)).toBe(true);

    await act(async () => {
      resolvePost({ runId: "run-1", specialistReviews: [] });
      await continuePromise;
    });
  });

  it("clears prior output before publish POST returns", async () => {
    const postJsonMock = vi.mocked(postJson);
    let resolvePost;
    const postPromise = new Promise((resolve) => {
      resolvePost = resolve;
    });
    postJsonMock.mockReturnValue(postPromise);

    const ctx = createContext({
      architectureDescription: "Brief",
      activeRunId: "run-1",
    });
    const { result } = renderHook(() => useArchitectureIntelligenceActions(ctx));

    let publishPromise;
    act(() => {
      publishPromise = result.current.publishRun();
    });

    expect(vi.mocked(ctx.setRunState).mock.calls.some((call) => call[0] === null)).toBe(true);

    await act(async () => {
      resolvePost({ runId: "run-1", specialistReviews: [] });
      await publishPromise;
    });
  });

  it("continueWithAnswers sends publishToProduct false when the publish toggle is off", async () => {
    const postJsonMock = vi.mocked(postJson);
    postJsonMock.mockResolvedValue({ runId: "run-1", specialistReviews: [] });
    const ctx = createContext({ architectureDescription: "Brief", activeRunId: "run-1", publishToProduct: false });
    const { result } = renderHook(() => useArchitectureIntelligenceActions(ctx));
    await act(async () => { await result.current.continueWithAnswers(); });
    const body = postJsonMock.mock.calls[0]?.[1] as { publishToProduct?: boolean };
    expect(body.publishToProduct).toBe(false);
  });
  it("analyzeThisReview requests publish even when the publish toggle is off", async () => {
    const postJsonMock = vi.mocked(postJson);
    postJsonMock.mockResolvedValue({ runId: "run-1", specialistReviews: [] });
    const ctx = createContext({ activeRunId: "run-1", canAnalyzeHydratedReview: true, publishToProduct: false });
    const { result } = renderHook(() => useArchitectureIntelligenceActions(ctx));
    await act(async () => { await result.current.analyzeThisReview(); });
    const body = postJsonMock.mock.calls[0]?.[1] as { publishToProduct?: boolean };
    expect(body.publishToProduct).toBe(true);
  });
  it("runGoldenTest uses golden fixture when textarea is whitespace-only and intake is empty", async () => {
    const postJsonMock = vi.mocked(postJson);
    postJsonMock.mockResolvedValue({ specialistReviews: [] });
    const ctx = createContext({ architectureDescription: "   ", hydratedSourceTexts: [] });
    const { result } = renderHook(() => useArchitectureIntelligenceActions(ctx));
    await act(async () => { await result.current.runGoldenTest(); });
    const body = postJsonMock.mock.calls[0]?.[1] as { useGoldenFixture?: boolean };
    expect(body.useGoldenFixture).toBe(true);
  });
  it("drops stale continue output when reasoning starts and continue finishes last", async () => {
    const postJsonMock = vi.mocked(postJson);
    const pending = new Map<string, (value: unknown) => void>();
    postJsonMock.mockImplementation((path: string) => {
      return new Promise((resolve) => {
        pending.set(path, resolve);
      });
    });

    const ctx = createContextWithLiveGeneration({
      architectureDescription: "Brief",
      activeRunId: "run-1",
    });
    const { result } = renderHook(() => useArchitectureIntelligenceActions(ctx));

    let continuePromise: Promise<void>;
    act(() => {
      continuePromise = result.current.continueWithAnswers();
    });

    act(() => {
      void result.current.runReasoning();
    });

    await act(async () => {
      const resolveRun = pending.get("/api/proxy/v1/architecture-intelligence/run");
      resolveRun?.({
        runId: "run-reasoning",
        specialistReviews: [{ specialistId: "reasoning", findings: [{ id: "f-reasoning" }] }],
      });
    });

    await act(async () => {
      const resolveContinue = pending.get(
        "/api/proxy/v1/architecture-intelligence/runs/run-1/continue",
      );
      resolveContinue?.({
        runId: "run-1",
        specialistReviews: [{ specialistId: "continue", findings: [{ id: "f-continue" }] }],
      });
      await continuePromise;
    });

    const reasoningCalls = vi
      .mocked(ctx.setRunState)
      .mock.calls.filter((call) => call[0]?.kind === "reasoning");
    const lastReasoning = reasoningCalls.at(-1)?.[0];
    expect(lastReasoning?.result.specialistReviews[0]?.specialistId).toBe("reasoning");
  });

});
