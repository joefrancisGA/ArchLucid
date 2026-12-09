import { SHOWCASE_STATIC_DEMO_MANIFEST_ID } from "@/lib/showcase-static-demo";

/** Live SQL Product Tour (Workspace A) golden sealed record — keep aligned with buyer golden journey E2E. */
export const DEMO_WORKSPACE_A_GOLDEN_MANIFEST_ID = "495ab97d-9f1b-d4f1-761e-f5406a636db3" as const;

function normalizeManifestId(manifestId: string): string {
  return manifestId.trim().replace(/-/g, "").toLowerCase();
}

/** Curated buyer golden path manifest ids: static showcase seed or pinned SQL demo workspace golden record. */
export function isBuyerGoldenSpineManifestId(manifestId: string): boolean {
  const trimmed = manifestId.trim();

  if (trimmed.length === 0) {
    return false;
  }

  const normalized = normalizeManifestId(trimmed);

  return (
    normalized === normalizeManifestId(SHOWCASE_STATIC_DEMO_MANIFEST_ID) ||
    normalized === normalizeManifestId(DEMO_WORKSPACE_A_GOLDEN_MANIFEST_ID)
  );
}