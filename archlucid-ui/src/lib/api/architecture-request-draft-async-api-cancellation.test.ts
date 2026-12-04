import { afterEach, describe, expect, it, vi } from "vitest";

import * as http from "@/lib/api/http";
import { pollAdvisoryDraftOperationUntilTerminal } from "@/lib/api/architecture-request-draft-async-api-poll";
import { resumeDraftArchitectureRequestWithPoll } from "@/lib/api/architecture-request-draft-async-api-resume";

const operationId = "draft:11111111-1111-1111-1111-111111111111";
const operationPath = "/v1/operations/draft%3A11111111-1111-1111-1111-111111111111";
const resultPath = "/v1/architecture/request/draft/async/11111111-1111-1111-1111-111111111111/result";
const succeeded = { state: "Succeeded", operationId };

describe("structured-brief read cancellation", () => {
  afterEach(() => vi.restoreAllMocks());

  it("does not start polling after the caller has cancelled", async () => {
    const get = vi.spyOn(http, "apiGet").mockResolvedValue(succeeded);
    const controller = new AbortController();
    controller.abort();

    await expect(
      pollAdvisoryDraftOperationUntilTerminal(operationId, { signal: controller.signal }),
    ).rejects.toMatchObject({ name: "AbortError" });
    expect(get).not.toHaveBeenCalled();
  });

  it("does not publish a terminal status delivered after cancellation", async () => {
    const pending = Promise.withResolvers<typeof succeeded>();
    const get = vi.spyOn(http, "apiGet").mockReturnValue(pending.promise);
    const controller = new AbortController();
    const onUpdate = vi.fn();
    const poll = pollAdvisoryDraftOperationUntilTerminal(operationId, { signal: controller.signal, onUpdate });

    controller.abort();
    pending.resolve(succeeded);

    await expect(poll).rejects.toMatchObject({ name: "AbortError" });
    expect(get).toHaveBeenCalledWith(operationPath, { signal: controller.signal });
    expect(onUpdate).not.toHaveBeenCalled();
  });

  it("does not return suggestions delivered after the final read is cancelled", async () => {
    const pending = Promise.withResolvers<unknown>();
    const get = vi.spyOn(http, "apiGet").mockResolvedValueOnce(succeeded).mockReturnValueOnce(pending.promise);
    const controller = new AbortController();
    const resume = resumeDraftArchitectureRequestWithPoll(operationId, { signal: controller.signal });

    await vi.waitFor(() => expect(get).toHaveBeenCalledTimes(2));
    controller.abort();
    pending.resolve({ suggestedConstraints: ["Allow a maintenance window"] });

    await expect(resume).rejects.toMatchObject({ name: "AbortError" });
    expect(get).toHaveBeenLastCalledWith(resultPath, { signal: controller.signal });
  });
});
