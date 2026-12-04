import { act, renderHook, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import type { AskResponse } from "@/types/conversation";

import { useAskStream } from "./useAskStream";

const askArchLucidStream = vi.fn();

vi.mock("@/lib/api/ask-sse-stream", () => ({
  askArchLucidStream: (...args: unknown[]) => askArchLucidStream(...args),
}));

type StreamHandlers = Parameters<typeof import("@/lib/api/ask-sse-stream").askArchLucidStream>[1];

function makeControlledStream() {
  let handlers: StreamHandlers | undefined;
  const settled = Promise.withResolvers<AskResponse | null>();
  return {
    attach: (_payload: unknown, callbacks: StreamHandlers) => {
      handlers = callbacks;
      return settled.promise;
    },
    callbacks: () => {
      if (handlers === undefined) throw new Error("Stream was not started");
      return handlers;
    },
    finish: settled.resolve,
  };
}

describe("useAskStream", () => {
  afterEach(() => {
    vi.clearAllMocks();
  });

  it("accumulates streamed tokens and clears isStreaming on completion", async () => {
    const done: AskResponse = {
      threadId: "thread-1",
      answer: "Full answer",
      referencedDecisions: [],
      referencedFindings: [],
      referencedArtifacts: [],
    };

    askArchLucidStream.mockImplementation(
      async (
        _payload: unknown,
        handlers: { onToken: (text: string) => void; onDone: (response: AskResponse) => void },
      ) => {
        handlers.onToken("Hel");
        handlers.onToken("lo");
        handlers.onDone(done);

        return done;
      },
    );

    const { result } = renderHook(() => useAskStream());

    await act(async () => {
      const outcome = await result.current.ask({ runId: "run-1", question: "What changed?" });
      expect(outcome.response?.answer).toBe("Full answer");
    });

    await waitFor(() => {
      expect(result.current.tokens).toBe("Hello");
    });

    expect(result.current.isStreaming).toBe(false);
    expect(result.current.error).toBeNull();
  });

  it("surfaces stream errors", async () => {
    askArchLucidStream.mockImplementation(
      async (_payload: unknown, handlers: { onError: (detail: string) => void }) => {
        handlers.onError("stream failed");

        return null;
      },
    );

    const { result } = renderHook(() => useAskStream());

    await act(async () => {
      const outcome = await result.current.ask({ runId: "run-1", question: "Why?" });
      expect(outcome.error).toBe("stream failed");
    });
    expect(result.current.isStreaming).toBe(false);
  });

  it("does not repopulate a reset answer when the previous stream sends new tokens", async () => {
    const older = makeControlledStream();
    askArchLucidStream.mockImplementationOnce(older.attach);
    const { result } = renderHook(() => useAskStream());
    let request!: ReturnType<typeof result.current.ask>;
    act(() => { request = result.current.ask({ runId: "old", question: "Old question" }); });
    act(() => result.current.reset());

    await act(async () => {
      older.callbacks().onToken("answer for old review");
      older.finish(null);
      await request;
    });

    expect(result.current.tokens).toBe("");
    expect(result.current.error).toBeNull();
    expect(result.current.isStreaming).toBe(false);
  });

  it("does not let an older request's error, completion or token overwrite a new stream", async () => {
    const older = makeControlledStream();
    const newer = makeControlledStream();
    askArchLucidStream.mockImplementationOnce(older.attach).mockImplementationOnce(newer.attach);
    const { result } = renderHook(() => useAskStream());
    let first!: ReturnType<typeof result.current.ask>;
    let second!: ReturnType<typeof result.current.ask>;
    act(() => { first = result.current.ask({ runId: "old", question: "Old question" }); });
    act(() => { second = result.current.ask({ runId: "new", question: "New question" }); });

    await act(async () => {
      older.callbacks().onError("old stream error");
      older.callbacks().onToken("old tokens");
      newer.callbacks().onToken("new tokens");
      older.finish(null);
      expect(await first).toEqual({ response: null, error: "old stream error" });
    });

    expect(result.current.error).toBeNull();
    expect(result.current.isStreaming).toBe(true);
    await act(async () => {
      newer.finish(null);
      await second;
    });
    expect(result.current.tokens).toBe("new tokens");
    expect(result.current.isStreaming).toBe(false);
  });

  it("clears streaming after a transport failure so another question can be sent", async () => {
    askArchLucidStream.mockRejectedValueOnce(new Error("connection lost")).mockResolvedValueOnce(null);
    const { result } = renderHook(() => useAskStream());

    await act(async () => {
      await expect(result.current.ask({ question: "First question" })).rejects.toThrow("connection lost");
    });

    expect(result.current.isStreaming).toBe(false);
    await act(async () => {
      await result.current.ask({ question: "Try again" });
    });
    expect(askArchLucidStream).toHaveBeenCalledTimes(2);
  });
});
