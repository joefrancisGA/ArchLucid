import { act, renderHook, waitFor } from "@testing-library/react";
import type { FormEvent } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import type { QuickScanStatusResponse } from "@/lib/quick-scan/quick-scan-types";

const useQuickScanStatusQueryMock = vi.fn();

vi.mock("@/hooks/use-quick-scan-status-query", () => ({
  useQuickScanStatusQuery: () => useQuickScanStatusQueryMock(),
}));

vi.mock("@/lib/quick-scan/quick-scan-telemetry", () => ({
  trackQuickScanConversionClick: vi.fn(),
  trackQuickScanSampleViewed: vi.fn(),
}));

import { trackQuickScanSampleViewed } from "@/lib/quick-scan/quick-scan-telemetry";

vi.mock("@/lib/auth/turnstile-config", () => ({
  isTurnstileBotChallengeConfigured: vi.fn(() => false),
  readTurnstileSiteKey: vi.fn(() => null),
}));

import { useQuickScanClient } from "@/app/(marketing)/quick-scan/use-quick-scan-client";
import { isTurnstileBotChallengeConfigured } from "@/lib/auth/turnstile-config";

const REAL_ANALYSIS = {
  systemName: "Contoso",
  primaryEnvironment: "Azure",
  summary: "Real AI analysis result.",
};

const SAMPLE_ANALYSIS = {
  systemName: "Sample",
  primaryEnvironment: "Azure",
  summary: "Sample-only illustrative result.",
};

describe("useQuickScanClient", () => {
  beforeEach(() => {
    useQuickScanStatusQueryMock.mockReturnValue({ data: null });
    vi.mocked(isTurnstileBotChallengeConfigured).mockReturnValue(false);
  });

  it("clears stale capacity banner when status recovers to Available", async () => {
    const busyStatus: QuickScanStatusResponse = {
      enabled: true,
      capacityAvailable: false,
      requireSignIn: false,
      sampleResultAvailable: true,
      capacityState: "Busy",
    };

    useQuickScanStatusQueryMock.mockReturnValue({ data: busyStatus });

    const { result, rerender } = renderHook(() => useQuickScanClient());

    await waitFor(() => {
      expect(result.current.capacityMessage).toBe(
        "Quick Scan is busy right now. View the sample result or try again in a moment.",
      );
    });

    const availableStatus: QuickScanStatusResponse = {
      enabled: true,
      capacityAvailable: true,
      requireSignIn: false,
      sampleResultAvailable: true,
      capacityState: "Available",
    };

    useQuickScanStatusQueryMock.mockReturnValue({ data: availableStatus });
    rerender();

    await waitFor(() => {
      expect(result.current.capacityMessage).toBeNull();
      expect(result.current.aiSubmitBlocked).toBe(false);
    });
  });

  it("requires captcha challenge and sends botChallengeToken after QUICK_SCAN_CAPTCHA_REQUIRED", async () => {
    vi.mocked(isTurnstileBotChallengeConfigured).mockReturnValue(true);

    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce({
        ok: false,
        status: 403,
        text: async () =>
          JSON.stringify({
            detail: "Complete the security check to continue with Quick Scan.",
            extensions: { errorCode: "QUICK_SCAN_CAPTCHA_REQUIRED" },
          }),
      })
      .mockResolvedValueOnce({
        ok: true,
        text: async () => JSON.stringify(REAL_ANALYSIS),
      });

    vi.stubGlobal("fetch", fetchMock);

    const { result } = renderHook(() => useQuickScanClient());

    act(() => {
      result.current.setFormValues({
        systemName: "Contoso",
        primaryEnvironment: "Azure",
        primaryEnvironmentOther: "",
        description: "A multi-region workflow with audit logging.",
        architectureConcerns: [],
      });
      result.current.markFieldTouched("systemName");
      result.current.markFieldTouched("primaryEnvironment");
      result.current.markFieldTouched("description");
    });

    await act(async () => {
      await result.current.handleFormSubmit({
        preventDefault: vi.fn(),
      } as unknown as FormEvent<HTMLFormElement>);
    });

    await waitFor(() => {
      expect(result.current.captchaChallengeRequired).toBe(true);
      expect(result.current.canSubmit).toBe(false);
    });

    act(() => {
      result.current.handleBotChallengeTokenChange("turnstile-token");
    });

    await waitFor(() => {
      expect(result.current.canSubmit).toBe(true);
    });

    await act(async () => {
      await result.current.handleFormSubmit({
        preventDefault: vi.fn(),
      } as unknown as FormEvent<HTMLFormElement>);
    });

    await waitFor(() => {
      expect(result.current.result).toEqual(REAL_ANALYSIS);
    });

    expect(fetchMock).toHaveBeenCalledTimes(2);
    const secondRequest = fetchMock.mock.calls[1]?.[1] as RequestInit;
    expect(JSON.parse(String(secondRequest.body))).toMatchObject({
      botChallengeToken: "turnstile-token",
    });
  });

  it("does not auto-load sample when SampleOnly status arrives after a real analysis result exists", async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce({
        ok: true,
        text: async () => JSON.stringify(REAL_ANALYSIS),
      })
      .mockResolvedValue({
        ok: true,
        json: async () => SAMPLE_ANALYSIS,
      });

    vi.stubGlobal("fetch", fetchMock);

    const { result, rerender } = renderHook(() => useQuickScanClient());

    act(() => {
      result.current.setFormValues({
        systemName: "Contoso",
        primaryEnvironment: "Azure",
        primaryEnvironmentOther: "",
        description: "A multi-region workflow with audit logging.",
        architectureConcerns: [],
      });
      result.current.markFieldTouched("systemName");
      result.current.markFieldTouched("primaryEnvironment");
      result.current.markFieldTouched("description");
    });

    await act(async () => {
      await result.current.handleFormSubmit({
        preventDefault: vi.fn(),
      } as unknown as FormEvent<HTMLFormElement>);
    });

    await waitFor(() => {
      expect(result.current.result).toEqual(REAL_ANALYSIS);
    });

    const sampleOnlyStatus: QuickScanStatusResponse = {
      enabled: true,
      capacityAvailable: false,
      requireSignIn: false,
      sampleResultAvailable: true,
      capacityState: "SampleOnly",
    };

    useQuickScanStatusQueryMock.mockReturnValue({ data: sampleOnlyStatus });
    rerender();

    await waitFor(() => {
      expect(result.current.status?.capacityState).toBe("SampleOnly");
    });

    expect(result.current.result).toEqual(REAL_ANALYSIS);
    expect(fetchMock).toHaveBeenCalledTimes(1);
  });

  it("does not start a sample while a live analysis is pending", async () => {
    let resolveAnalysis!: (response: Response) => void;
    const pendingAnalysis = new Promise<Response>((resolve) => { resolveAnalysis = resolve; });
    const fetchMock = vi.fn()
      .mockReturnValueOnce(pendingAnalysis)
      .mockResolvedValue({ ok: true, json: async () => SAMPLE_ANALYSIS });
    vi.stubGlobal("fetch", fetchMock);

    const { result } = renderHook(() => useQuickScanClient());
    act(() => result.current.setFormValues({
      systemName: "Contoso",
      primaryEnvironment: "Azure",
      primaryEnvironmentOther: "",
      description: "A multi-region workflow with audit logging.",
      architectureConcerns: [],
    }));
    act(() => result.current.handleFormSubmit({
      preventDefault: vi.fn(),
    } as unknown as FormEvent<HTMLFormElement>));
    expect(result.current.submitting).toBe(true);

    await act(async () => result.current.showSampleResult("Available"));

    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(result.current.result).toBeNull();
    await act(async () => {
      resolveAnalysis({ ok: true, text: async () => JSON.stringify(REAL_ANALYSIS) } as Response);
    });
    expect(result.current.result).toEqual(REAL_ANALYSIS);

    await act(async () => result.current.showSampleResult("Available"));
    expect(fetchMock).toHaveBeenCalledTimes(2);
    expect(result.current.result).toEqual(SAMPLE_ANALYSIS);
  });

  it("waits for a failed live analysis before automatically loading a SampleOnly fallback", async () => {
    let resolveAnalysis!: (response: Response) => void;
    const pendingAnalysis = new Promise<Response>((resolve) => { resolveAnalysis = resolve; });
    const fetchMock = vi.fn()
      .mockReturnValueOnce(pendingAnalysis)
      .mockResolvedValue({ ok: true, json: async () => SAMPLE_ANALYSIS });
    vi.stubGlobal("fetch", fetchMock);

    const { result, rerender } = renderHook(() => useQuickScanClient());
    act(() => result.current.setFormValues({
      systemName: "Contoso",
      primaryEnvironment: "Azure",
      primaryEnvironmentOther: "",
      description: "A multi-region workflow with audit logging.",
      architectureConcerns: [],
    }));
    act(() => result.current.handleFormSubmit({
      preventDefault: vi.fn(),
    } as unknown as FormEvent<HTMLFormElement>));
    useQuickScanStatusQueryMock.mockReturnValue({ data: {
      enabled: true,
      capacityAvailable: false,
      requireSignIn: false,
      sampleResultAvailable: true,
      capacityState: "SampleOnly",
    } satisfies QuickScanStatusResponse });
    rerender();

    expect(fetchMock).toHaveBeenCalledTimes(1);
    await act(async () => {
      resolveAnalysis({ ok: false, status: 503, text: async () => "" } as Response);
    });

    expect(result.current.submitting).toBe(false);
    expect(fetchMock).toHaveBeenCalledTimes(2);
    expect(result.current.result).toEqual(SAMPLE_ANALYSIS);
  });

  it("ignores stale sample responses when a newer sample request was started", async () => {
    let resolveFirst: ((value: Response) => void) | undefined;
    const firstSamplePromise = new Promise<Response>((resolve) => {
      resolveFirst = resolve;
    });

    const fetchMock = vi.fn().mockImplementation((url: string) => {
      const sourceState = new URL(url, "http://localhost").searchParams.get("sourceState");

      if (sourceState === "Busy") {
        return firstSamplePromise;
      }

      return Promise.resolve({
        ok: true,
        json: async () => SAMPLE_ANALYSIS,
      });
    });

    vi.stubGlobal("fetch", fetchMock);

    const { result } = renderHook(() => useQuickScanClient());

    act(() => {
      result.current.showSampleResult("Busy");
      result.current.showSampleResult("SampleOnly");
    });

    await waitFor(() => {
      expect(result.current.result).toEqual(SAMPLE_ANALYSIS);
    });

    await act(async () => {
      resolveFirst?.({
        ok: true,
        json: async () => ({
          systemName: "Stale",
          primaryEnvironment: "Azure",
          summary: "Should not replace the newer sample.",
        }),
      } as Response);
    });

    expect(result.current.result).toEqual(SAMPLE_ANALYSIS);
  });

  it("records sample viewed telemetry once when showSampleResult is invoked twice before the first fetch settles", async () => {
    let resolveSample: ((value: Response) => void) | undefined;
    const samplePromise = new Promise<Response>((resolve) => {
      resolveSample = resolve;
    });

    vi.mocked(trackQuickScanSampleViewed).mockClear();

    const fetchMock = vi.fn().mockImplementation((url: string) => {
      if (url.includes("/marketing/quick-scan/sample")) {
        return samplePromise;
      }

      return Promise.reject(new Error(`Unexpected fetch: ${url}`));
    });

    vi.stubGlobal("fetch", fetchMock);

    const { result } = renderHook(() => useQuickScanClient());

    act(() => {
      result.current.showSampleResult("SampleOnly");
      result.current.showSampleResult("SampleOnly");
    });

    await act(async () => {
      resolveSample?.({
        ok: true,
        json: async () => SAMPLE_ANALYSIS,
      } as Response);
    });

    await waitFor(() => {
      expect(result.current.result).toEqual(SAMPLE_ANALYSIS);
    });

    expect(trackQuickScanSampleViewed).toHaveBeenCalledTimes(1);
    expect(trackQuickScanSampleViewed).toHaveBeenCalledWith("SampleOnly");
    expect(fetchMock).toHaveBeenCalledTimes(2);
  });

  it("does not let a stale sample response overwrite a completed AI analysis", async () => {
    let resolveSample: ((value: Response) => void) | undefined;
    const samplePromise = new Promise<Response>((resolve) => {
      resolveSample = resolve;
    });

    const fetchMock = vi.fn().mockImplementation((url: string, init?: RequestInit) => {
      if (url.includes("/marketing/quick-scan/sample")) {
        return samplePromise;
      }

      if (url.includes("/marketing/quick-scan") && init?.method === "POST") {
        return Promise.resolve({
          ok: true,
          text: async () => JSON.stringify(REAL_ANALYSIS),
        });
      }

      return Promise.reject(new Error(`Unexpected fetch: ${url}`));
    });

    vi.stubGlobal("fetch", fetchMock);

    const { result } = renderHook(() => useQuickScanClient());

    act(() => {
      result.current.showSampleResult("Busy");
      result.current.setFormValues({
        systemName: "Contoso",
        primaryEnvironment: "Azure",
        primaryEnvironmentOther: "",
        description: "A multi-region workflow with audit logging.",
        architectureConcerns: [],
      });
      result.current.markFieldTouched("systemName");
      result.current.markFieldTouched("primaryEnvironment");
      result.current.markFieldTouched("description");
    });

    await act(async () => {
      await result.current.handleFormSubmit({
        preventDefault: vi.fn(),
      } as unknown as FormEvent<HTMLFormElement>);
    });

    await waitFor(() => {
      expect(result.current.result).toEqual(REAL_ANALYSIS);
    });

    await act(async () => {
      resolveSample?.({
        ok: true,
        json: async () => SAMPLE_ANALYSIS,
      } as Response);
    });

    expect(result.current.result).toEqual(REAL_ANALYSIS);
  });

  it("applies the latest sample when showSampleResult runs again after an earlier sample fetch completes", async () => {
    const refreshedSample = {
      ...SAMPLE_ANALYSIS,
      summary: "Sample refreshed after a settled load.",
    };
    let sampleFetchCount = 0;

    vi.mocked(trackQuickScanSampleViewed).mockClear();

    const fetchMock = vi.fn().mockImplementation((url: string) => {
      if (url.includes("/marketing/quick-scan/sample")) {
        sampleFetchCount += 1;

        return Promise.resolve({
          ok: true,
          json: async () => (sampleFetchCount === 1 ? SAMPLE_ANALYSIS : refreshedSample),
        });
      }

      return Promise.reject(new Error(`Unexpected fetch: ${url}`));
    });

    vi.stubGlobal("fetch", fetchMock);

    const { result } = renderHook(() => useQuickScanClient());

    await act(async () => {
      result.current.showSampleResult("SampleOnly");
    });

    await waitFor(() => {
      expect(result.current.result).toEqual(SAMPLE_ANALYSIS);
    });

    await act(async () => {
      result.current.showSampleResult("SampleOnly");
    });

    await waitFor(() => {
      expect(result.current.result).toEqual(refreshedSample);
    });

    await act(async () => {
      result.current.showSampleResult("SampleOnly");
    });

    await waitFor(() => {
      expect(result.current.result).toEqual(refreshedSample);
    });

    expect(fetchMock).toHaveBeenCalledTimes(3);
    expect(trackQuickScanSampleViewed).toHaveBeenCalledTimes(3);
  });

  it("does not pass an abort signal to the quick-scan sample fetch and still ignores superseded responses", async () => {
    let resolveSlow: ((value: Response) => void) | undefined;
    const slowPromise = new Promise<Response>((resolve) => {
      resolveSlow = resolve;
    });

    const fetchMock = vi.fn().mockImplementation((url: string) => {
      if (url.includes("/marketing/quick-scan/sample")) {
        if (fetchMock.mock.calls.length === 1) {
          return slowPromise;
        }

        return Promise.resolve({
          ok: true,
          json: async () => SAMPLE_ANALYSIS,
        });
      }

      return Promise.reject(new Error(`Unexpected fetch: ${url}`));
    });

    vi.stubGlobal("fetch", fetchMock);

    const { result } = renderHook(() => useQuickScanClient());

    act(() => {
      result.current.showSampleResult("Busy");
      result.current.showSampleResult("SampleOnly");
    });

    await waitFor(() => {
      expect(result.current.result).toEqual(SAMPLE_ANALYSIS);
    });

    expect(fetchMock.mock.calls[0]?.[1]?.signal).toBeUndefined();

    await act(async () => {
      resolveSlow?.({
        ok: true,
        json: async () => ({
          systemName: "Stale",
          primaryEnvironment: "Azure",
          summary: "Should not replace the newer sample.",
        }),
      } as Response);
    });

    expect(result.current.result).toEqual(SAMPLE_ANALYSIS);
  });

  it("clears a failed sample error when an explicit retry succeeds", async () => {
    let sampleFetchCount = 0;
    const fetchMock = vi.fn().mockImplementation((url: string) => {
      if (url.includes("/marketing/quick-scan/sample")) {
        sampleFetchCount += 1;

        if (sampleFetchCount === 1) {
          return Promise.resolve({
            ok: false,
            json: async () => ({}),
          });
        }

        return Promise.resolve({
          ok: true,
          json: async () => SAMPLE_ANALYSIS,
        });
      }

      return Promise.reject(new Error(`Unexpected fetch: ${url}`));
    });

    vi.stubGlobal("fetch", fetchMock);

    const { result } = renderHook(() => useQuickScanClient());

    act(() => {
      result.current.showSampleResult("SampleOnly");
    });

    await waitFor(() => {
      expect(result.current.error).toBe("Quick Scan sample could not be loaded.");
    });

    await act(async () => {
      result.current.showSampleResult("SampleOnly");
    });

    await waitFor(() => {
      expect(result.current.result).toEqual(SAMPLE_ANALYSIS);
    });

    expect(result.current.error).toBeNull();
  });

  it("does not apply analysis results after cancelSubmit aborts an in-flight POST", async () => {
    let resolvePost: ((value: Response) => void) | undefined;
    let rejectPost: ((reason: unknown) => void) | undefined;
    const postPromise = new Promise<Response>((resolve, reject) => {
      resolvePost = resolve;
      rejectPost = reject;
    });

    useQuickScanStatusQueryMock.mockReturnValue({
      data: {
        enabled: true,
        capacityAvailable: true,
        requireSignIn: false,
        sampleResultAvailable: false,
        capacityState: "Available",
      },
    });

    const fetchMock = vi.fn().mockImplementation((url: string, init?: RequestInit) => {
      if (url.includes("/marketing/quick-scan") && init?.method === "POST") {
        init.signal?.addEventListener("abort", () => {
          rejectPost?.(new DOMException("Aborted", "AbortError"));
        });

        return postPromise;
      }

      return Promise.reject(new Error(`Unexpected fetch: ${url}`));
    });

    vi.stubGlobal("fetch", fetchMock);

    const { result } = renderHook(() => useQuickScanClient());

    act(() => {
      result.current.setFormValues({
        systemName: "Contoso",
        primaryEnvironment: "Azure",
        primaryEnvironmentOther: "",
        description: "A multi-region workflow with audit logging.",
        architectureConcerns: [],
      });
      result.current.markFieldTouched("systemName");
      result.current.markFieldTouched("primaryEnvironment");
      result.current.markFieldTouched("description");
    });

    await act(async () => {
      void result.current.handleFormSubmit({
        preventDefault: vi.fn(),
      } as unknown as FormEvent<HTMLFormElement>);
    });

    act(() => {
      result.current.cancelSubmit();
    });

    await act(async () => {
      resolvePost?.({
        ok: true,
        text: async () => JSON.stringify(REAL_ANALYSIS),
      } as Response);
    });

    expect(result.current.result).toBeNull();
  });

  it.each(["late body", "late abort"] as const)(
    "keeps a replacement analysis active after a cancelled request settles with %s",
    async (outcome) => {
      let settleOld: (() => void) | undefined;
      const oldBody = new Promise<string>((resolve, reject) => {
        settleOld = () => {
          if (outcome === "late abort") {
            reject(new DOMException("Aborted", "AbortError"));
          } else {
            resolve(JSON.stringify({ ...REAL_ANALYSIS, summary: "Cancelled analysis" }));
          }
        };
      });
      let resolveReplacement: ((response: Response) => void) | undefined;
      const replacement = new Promise<Response>((resolve) => {
        resolveReplacement = resolve;
      });
      const fetchMock = vi.fn()
        .mockResolvedValueOnce({ ok: true, text: () => oldBody })
        .mockImplementationOnce(() => replacement);

      vi.stubGlobal("fetch", fetchMock);
      const { result } = renderHook(() => useQuickScanClient());
      const submitEvent = { preventDefault: vi.fn() } as unknown as FormEvent<HTMLFormElement>;

      act(() => result.current.loadExample());
      await act(async () => {
        result.current.handleFormSubmit(submitEvent);
      });
      act(() => {
        result.current.cancelSubmit();
        result.current.handleFormSubmit(submitEvent);
      });

      await act(async () => {
        settleOld?.();
      });

      expect(fetchMock).toHaveBeenCalledTimes(2);
      expect(result.current.submitting).toBe(true);
      expect(result.current.result).toBeNull();
      expect(result.current.error).toBeNull();

      await act(async () => {
        resolveReplacement?.({
          ok: true,
          text: async () => JSON.stringify(REAL_ANALYSIS),
        } as Response);
      });

      expect(result.current.result).toEqual(REAL_ANALYSIS);
      expect(result.current.submitting).toBe(false);
    },
  );

  it("does not start a second analysis for duplicate submits before the next render", async () => {
    let finish: ((response: Response) => void) | undefined;
    const response = new Promise<Response>((resolve) => {
      finish = resolve;
    });
    const fetchMock = vi.fn().mockImplementation(() => response);
    vi.stubGlobal("fetch", fetchMock);
    const { result } = renderHook(() => useQuickScanClient());
    const submitEvent = { preventDefault: vi.fn() } as unknown as FormEvent<HTMLFormElement>;

    act(() => result.current.loadExample());
    act(() => {
      result.current.handleFormSubmit(submitEvent);
      result.current.handleFormSubmit(submitEvent);
    });
    const requestCount = fetchMock.mock.calls.length;

    await act(async () => {
      finish?.({
        ok: true,
        text: async () => JSON.stringify(REAL_ANALYSIS),
      } as Response);
    });

    expect(requestCount).toBe(1);
    expect(result.current.result).toEqual(REAL_ANALYSIS);
  });

  it("invalidates an in-flight sample when analysis POST starts even if the POST is later cancelled", async () => {
    let resolveSample: ((value: Response) => void) | undefined;
    let rejectPost: ((reason: unknown) => void) | undefined;
    const samplePromise = new Promise<Response>((resolve) => {
      resolveSample = resolve;
    });
    const postPromise = new Promise<Response>((_resolve, reject) => {
      rejectPost = reject;
    });

    useQuickScanStatusQueryMock.mockReturnValue({
      data: {
        enabled: true,
        capacityAvailable: true,
        requireSignIn: false,
        sampleResultAvailable: false,
        capacityState: "Available",
      },
    });

    const fetchMock = vi.fn().mockImplementation((url: string, init?: RequestInit) => {
      if (url.includes("/marketing/quick-scan/sample")) {
        return samplePromise;
      }

      if (url.includes("/marketing/quick-scan") && init?.method === "POST") {
        init.signal?.addEventListener("abort", () => {
          rejectPost?.(new DOMException("Aborted", "AbortError"));
        });

        return postPromise;
      }

      return Promise.reject(new Error(`Unexpected fetch: ${url}`));
    });

    vi.stubGlobal("fetch", fetchMock);

    const { result } = renderHook(() => useQuickScanClient());

    act(() => {
      result.current.setFormValues({
        systemName: "Contoso",
        primaryEnvironment: "Azure",
        primaryEnvironmentOther: "",
        description: "A multi-region workflow with audit logging.",
        architectureConcerns: [],
      });
      result.current.markFieldTouched("systemName");
      result.current.markFieldTouched("primaryEnvironment");
      result.current.markFieldTouched("description");
      result.current.showSampleResult("SampleOnly");
    });

    await act(async () => {
      void result.current.handleFormSubmit({
        preventDefault: vi.fn(),
      } as unknown as FormEvent<HTMLFormElement>);
    });

    act(() => {
      result.current.cancelSubmit();
    });

    await act(async () => {
      resolveSample?.({
        ok: true,
        json: async () => SAMPLE_ANALYSIS,
      } as Response);
    });

    expect(result.current.result).toBeNull();
  });
});
