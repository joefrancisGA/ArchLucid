import { describe, expect, it, vi, beforeEach } from "vitest";

import { askArchLucidStream } from "./ask-sse-recovery";

vi.mock("./ask-sse-connect", () => ({
  resolveAskStreamRequest: () => ({ url: "/api/proxy/v1/ask/stream", headers: new Headers() }),
}));

vi.mock("./http", () => ({
  ensureOidcBearerReady: vi.fn(async () => undefined),
  withCorrelationHeaders: (h: Headers) => h,
  applyCorrelationHeaders: (h: Headers) => ({ headers: h, correlationId: "corr-test" }),
}));

function sseChunk(event: string, data: string): Uint8Array {
  return new TextEncoder().encode(`event: ${event}\ndata: ${data}\n\n`);
}

describe("ASPECTS-FE-D-48273-ask-sse-truncated-stream-silent-null", () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it("calls onError when the stream ends after tokens without a done event", async () => {
    const body = new ReadableStream<Uint8Array>({
      start(controller) {
        controller.enqueue(sseChunk("token", JSON.stringify({ text: "partial" })));
        controller.close();
      },
    });

    vi.stubGlobal(
      "fetch",
      vi.fn(async () => ({
        ok: true,
        body,
      })) as unknown as typeof fetch,
    );

    const onError = vi.fn();
    const onToken = vi.fn();
    const onDone = vi.fn();

    const result = await askArchLucidStream(
      { question: "q" },
      { onToken, onDone, onError },
    );

    expect(result).toBeNull();
    expect(onToken).toHaveBeenCalledWith("partial");
    expect(onDone).not.toHaveBeenCalled();
    expect(onError).toHaveBeenCalledWith("Ask stream ended before a completion event.");
  });
});