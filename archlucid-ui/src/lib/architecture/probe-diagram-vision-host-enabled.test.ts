import { afterEach, describe, expect, it, vi } from "vitest";

import { probeDiagramVisionHostEnabled } from "@/lib/architecture/probe-diagram-vision-host-enabled";

describe("probeDiagramVisionHostEnabled (DAU-11)", () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("returns false for empty run ids without calling the network", async () => {
    const fetchSpy = vi.spyOn(globalThis, "fetch");

    await expect(probeDiagramVisionHostEnabled("   ")).resolves.toBe(false);
    expect(fetchSpy).not.toHaveBeenCalled();
  });

  it("treats 404 as disabled and the validation 400 as enabled", async () => {
    const fetchSpy = vi.spyOn(globalThis, "fetch");

    fetchSpy.mockResolvedValueOnce(new Response(null, { status: 404 }));
    await expect(probeDiagramVisionHostEnabled("11111111-1111-1111-1111-111111111111")).resolves.toBe(false);

    fetchSpy.mockResolvedValueOnce(new Response(null, { status: 400 }));
    await expect(probeDiagramVisionHostEnabled("11111111-1111-1111-1111-111111111111")).resolves.toBe(true);
  });

  it.each([200, 401, 403, 409, 429, 500, 503])(
    "does not treat an unexpected HTTP %i response as feature enablement",
    async (status) => {
      vi.spyOn(globalThis, "fetch").mockResolvedValueOnce(new Response(null, { status }));

      await expect(probeDiagramVisionHostEnabled("11111111-1111-1111-1111-111111111111")).resolves.toBe(false);
    },
  );
});
