import { act, renderHook } from "@testing-library/react";
import { beforeEach, expect, it, vi } from "vitest";

const { validateZip, buildZip } = vi.hoisted(() => ({ validateZip: vi.fn(), buildZip: vi.fn() }));
vi.mock("@/lib/read-arch-lucid-azure-package-zip", () => ({
  readArchLucidAzurePackageZipFromFile: validateZip,
}));
vi.mock("@/lib/read-arch-lucid-azure-folder-package", () => ({
  buildArchLucidAzurePackageZipFromFileList: buildZip,
}));

import { useExtractUploadFolderZip } from "./use-extract-upload-folder-zip";

beforeEach(() => {
  validateZip.mockReset();
  buildZip.mockReset();
});

it("does not upload an older ZIP after a new folder was selected", async () => {
  const old = Promise.withResolvers<{ ok: true }>();
  validateZip.mockReturnValue(old.promise);
  const first = new File(["first"], "first.zip");
  const latest = new File(["latest"], "latest.zip");
  buildZip.mockResolvedValue({ ok: true, zipFile: latest, fileStatuses: [] });
  const onUpload = vi.fn(async () => {});
  const { result } = renderHook(() => useExtractUploadFolderZip({
    onUpload,
    clearUploadState: vi.fn(),
    setUploadError: vi.fn(),
  }));
  let pending!: Promise<void>;
  act(() => { pending = result.current.onZipSelected(first); });
  await act(async () => { await result.current.onFolderSelected({ length: 0 } as FileList); });
  await act(async () => { old.resolve({ ok: true }); await pending; });

  expect(onUpload).toHaveBeenCalledExactlyOnceWith(latest, "latest.zip (folder packaged)");
  expect(result.current.selectedFileLabel).toBe("latest.zip (folder packaged)");
});

it("does not restore a stale folder error after the selection is cleared", async () => {
  const old = Promise.withResolvers<{ ok: false; message: string; fileStatuses: unknown[] }>();
  buildZip.mockReturnValue(old.promise);
  const setUploadError = vi.fn();
  const { result } = renderHook(() => useExtractUploadFolderZip({
    onUpload: vi.fn(),
    clearUploadState: vi.fn(),
    setUploadError,
  }));
  let pending!: Promise<void>;
  act(() => { pending = result.current.onFolderSelected({ length: 0 } as FileList); });
  act(() => result.current.clearSelectionState());
  await act(async () => {
    old.resolve({ ok: false, message: "Old folder failure", fileStatuses: [] });
    await pending;
  });

  expect(setUploadError).not.toHaveBeenCalled();
  expect(result.current.selectedFileLabel).toBeNull();
});
