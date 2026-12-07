import path from "node:path";

import { describe, expect, it } from "vitest";

import { resolveStandaloneClientStaticDest } from "./sync-standalone-runtime-assets";

describe("resolveStandaloneClientStaticDest", () => {
  it("uses .next/static for default distDir", () => {
    const standaloneRoot = "/app/.next/standalone";

    expect(resolveStandaloneClientStaticDest(standaloneRoot, ".next")).toBe(
      path.join(standaloneRoot, ".next", "static"),
    );
  });

  it("uses distDir-named folder for SecureNow standalone builds", () => {
    const standaloneRoot = "/app/.next-security/standalone";

    expect(resolveStandaloneClientStaticDest(standaloneRoot, ".next-security")).toBe(
      path.join(standaloneRoot, ".next-security", "static"),
    );
  });
});