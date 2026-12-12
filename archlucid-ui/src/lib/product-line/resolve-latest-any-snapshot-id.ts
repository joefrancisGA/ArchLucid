import { fetchInfraEvidenceSnapshots } from "@/lib/infra-evidence/infra-evidence-drift-api";

/** Newest snapshot id in scope when any capture exists; otherwise null. */
export async function resolveLatestAnySnapshotId(): Promise<string | null> {
  try {
    const page = await fetchInfraEvidenceSnapshots(1, 1);
    const first = page.items?.[0];
    const id = first?.snapshotId?.trim() ?? "";

    return id.length > 0 ? id : null;
  } catch {
    return null;
  }
}