import { parseIsoUtcMs } from "@/lib/format-iso-utc";
import type { DeletedProjectRow, WorkspaceBinRow } from "@/lib/projects-recycle-bin-payload";
import { asNonemptyReadonlyArray } from "@/lib/continue-last-list-guard";

export const RECYCLE_BIN_PROJECT_LAST_VIEWED_STORAGE_KEY =
  "archlucid_recycle_bin_project_continue_last_v1";

export type RecycleBinContinueLastTarget = {
  readonly projectId: string;
  readonly projectName: string;
  readonly workspaceId: string;
  readonly workspaceName: string;
  readonly purgeAfterUtcIso: string | null;
};

export type RecycleBinContinueLastProjectInput = {
  readonly projectId: string;
  readonly projectName: string;
  readonly workspaceId: string;
  readonly workspaceName: string;
  readonly deletedUtcIso: string;
  readonly purgeAfterUtcIso: string | null;
};

function readStoredProjectId(): string | null {
  if (typeof window === "undefined") {
    return null;
  }

  try {
    const stored = window.localStorage.getItem(RECYCLE_BIN_PROJECT_LAST_VIEWED_STORAGE_KEY)?.trim() ?? "";

    return stored.length > 0 ? stored : null;
  } catch {
    return null;
  }
}

export function writeRecycleBinProjectLastViewedId(projectId: string): void {
  const normalized = projectId.trim();

  if (normalized.length === 0 || typeof window === "undefined") {
    return;
  }

  try {
    window.localStorage.setItem(RECYCLE_BIN_PROJECT_LAST_VIEWED_STORAGE_KEY, normalized);
  } catch {
    /* ignore */
  }
}

export function flattenRecycleBinProjects(
  workspaces: readonly WorkspaceBinRow[],
): readonly RecycleBinContinueLastProjectInput[] {
  return workspaces.flatMap((workspace) =>
    workspace.deletedProjects.map((project: DeletedProjectRow) => ({
      projectId: project.projectId,
      projectName: project.name,
      workspaceId: workspace.workspaceId,
      workspaceName: workspace.name,
      deletedUtcIso: project.deletedUtcIso,
      purgeAfterUtcIso: project.purgeAfterUtcIso,
    })),
  );
}

function toTarget(project: RecycleBinContinueLastProjectInput): RecycleBinContinueLastTarget {
  return {
    projectId: project.projectId,
    projectName: project.projectName.trim().length > 0 ? project.projectName : project.projectId,
    workspaceId: project.workspaceId,
    workspaceName: project.workspaceName,
    purgeAfterUtcIso: project.purgeAfterUtcIso,
  };
}

/** Resolves the deleted project to pin as Continue last viewed. */
export function resolveContinueLastRecycleBinProject(
  projects: unknown,
): RecycleBinContinueLastTarget | null {
  const normalizedProjects = asNonemptyReadonlyArray<RecycleBinContinueLastProjectInput>(projects);

  if (normalizedProjects === null) {
    return null;
  }

  const validProjects = normalizedProjects.filter(
    (project) =>
      typeof project?.projectId === "string"
      && typeof project?.projectName === "string"
      && typeof project?.workspaceId === "string"
      && typeof project?.workspaceName === "string"
      && typeof project?.deletedUtcIso === "string"
      && (project.purgeAfterUtcIso === null || typeof project.purgeAfterUtcIso === "string"),
  );

  if (validProjects.length === 0) {
    return null;
  }

  const storedId = readStoredProjectId();

  if (storedId !== null) {
    const storedMatch = validProjects.find((project) => project.projectId === storedId);

    // A restored or purged project is no longer a valid resume target.
    return storedMatch === undefined ? null : toTarget(storedMatch);
  }

  let newest: RecycleBinContinueLastProjectInput | null = null;
  let newestDeletedMs = Number.NEGATIVE_INFINITY;

  for (const project of validProjects) {
    const deletedMs = parseIsoUtcMs(project.deletedUtcIso);
    if (deletedMs > newestDeletedMs) {
      newest = project;
      newestDeletedMs = deletedMs;
    }
  }

  return newest === null ? null : toTarget(newest);
}
