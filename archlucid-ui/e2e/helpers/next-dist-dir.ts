/** Next `distDir` folder name (see `next.config.ts` `NEXT_DIST_DIR`, default `.next`). */
export function resolveNextDistDirName(env: Partial<NodeJS.ProcessEnv> = process.env): string {
  const raw = (env.NEXT_DIST_DIR ?? ".next").trim();
  const normalized = raw.replace(/^\/+/, "").replace(/\/+$/, "");

  return normalized.length > 0 ? normalized : ".next";
}