import { act, renderHook } from "@testing-library/react";
import { useRef, useState } from "react";
import { describe, expect, it, vi } from "vitest";

import { enrichSignedRecordsListRows } from "./enrich-signed-records-list-rows";
import type { SignedRecordsListRow } from "./signed-records-list-row";
import { useSignedRecordsListEnrichment } from "./use-signed-records-list-enrichment";

vi.mock("./enrich-signed-records-list-rows", () => ({ enrichSignedRecordsListRows: vi.fn() }));

function row(reviewTitle: string): SignedRecordsListRow {
  return {
    runId: "review-one",
    reviewTitle,
    committedUtc: "",
    manifestVersion: "unknown",
    manifestId: null,
    reviewHref: "/architecture/reviews/review-one",
    signedRecordHref: null,
    sealIntegrity: null,
    sealDigestTruncated: null,
    sealDigestFull: null,
    recordLookupFailure: "pending-resolution",
  };
}

describe("signed record retry lifecycle", () => {
  it("ignores a retry started before a replacement list request", async () => {
    const pending = Promise.withResolvers<SignedRecordsListRow[]>();
    const old = row("Old title");
    const refreshed = row("Refreshed title");
    vi.mocked(enrichSignedRecordsListRows).mockReturnValueOnce(pending.promise);

    const { result } = renderHook(() => {
      const [rows, setRows] = useState<readonly SignedRecordsListRow[]>([old]);
      const mountedRef = useRef(true);
      return { rows, setRows, ...useSignedRecordsListEnrichment({ rows, setRows, mountedRef }) };
    });
    let retry!: Promise<void>;
    act(() => { retry = result.current.retryRow(old.runId); });
    expect(result.current.retryingRunId).toBe(old.runId);
    act(() => {
      result.current.resetRetryState();
      result.current.setRows([refreshed]);
    });

    await act(async () => {
      pending.resolve([{ ...old, signedRecordHref: "/governance/sealed-records/old", recordLookupFailure: null }]);
      await retry;
    });

    expect(result.current.rows).toEqual([refreshed]);
    expect(result.current.retrySucceededRunId).toBeNull();
    expect(result.current.retryingRunId).toBeNull();
  });

  it("does not clear a newer retry when an earlier retry completes", async () => {
    const first = Promise.withResolvers<SignedRecordsListRow[]>();
    const second = Promise.withResolvers<SignedRecordsListRow[]>();
    const item = row("Example title");
    vi.mocked(enrichSignedRecordsListRows).mockReturnValueOnce(first.promise).mockReturnValueOnce(second.promise);

    const { result } = renderHook(() => {
      const [rows, setRows] = useState<readonly SignedRecordsListRow[]>([item]);
      const mountedRef = useRef(true);
      return { rows, ...useSignedRecordsListEnrichment({ rows, setRows, mountedRef }) };
    });

    let older!: Promise<void>;
    let newer!: Promise<void>;
    act(() => { older = result.current.retryRow(item.runId); });
    act(() => { newer = result.current.retryRow(item.runId); });
    await act(async () => {
      first.resolve([item]);
      await older;
    });

    expect(result.current.retryingRunId).toBe(item.runId);
    expect(result.current.retryFailedRunId).toBeNull();

    const resolved = { ...item, signedRecordHref: "/governance/sealed-records/new", recordLookupFailure: null };
    await act(async () => {
      second.resolve([resolved]);
      await newer;
    });

    expect(result.current.rows).toEqual([resolved]);
    expect(result.current.retrySucceededRunId).toBe(item.runId);
    expect(result.current.retryingRunId).toBeNull();
  });
});
