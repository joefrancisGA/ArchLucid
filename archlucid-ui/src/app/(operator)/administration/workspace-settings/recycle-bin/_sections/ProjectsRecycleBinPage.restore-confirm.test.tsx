import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { AUTHORITY_RANK } from "@/lib/nav-authority";

const recycleBinNavigation = vi.hoisted(() => ({
  replace: vi.fn(),
  push: vi.fn(),
  searchParams: new URLSearchParams(),
}));

vi.mock("next/navigation", () => ({
  useRouter: () => ({
    replace: (href: string) => {
      const queryIndex = href.indexOf("?");

      recycleBinNavigation.searchParams =
        queryIndex >= 0 ? new URLSearchParams(href.slice(queryIndex + 1)) : new URLSearchParams();
      recycleBinNavigation.replace(href);
    },
    push: recycleBinNavigation.push,
  }),
  usePathname: () => "/administration/workspace-settings/recycle-bin",
  useSearchParams: () => recycleBinNavigation.searchParams,
}));

vi.mock("@/components/usability/PageContextualHelpButton", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/components/usability/PageContextualHelpButton")>();

  return {
    ...actual,
    PageContextualHelpButton: () => <div data-testid="page-contextual-help-button" />,
  };
});

vi.mock("@/components/operator/OperatorNavAuthorityProvider", () => ({
  useOperatorNavAuthority: () => ({
    callerAuthorityRank: AUTHORITY_RANK.ExecuteAuthority,
    isAuthorityLoading: false,
  }),
}));

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionEvalChrome: () => false,
}));

import { ProjectsRecycleBinPage } from "@/app/(operator)/administration/workspace-settings/recycle-bin/_sections/ProjectsRecycleBinPage";
import { PROJECTS_RECYCLE_BIN_RESTORE_CONFIRM_ACTION_LABEL, PROJECTS_RECYCLE_BIN_RESTORE_CONFIRM_TITLE } from "@/lib/projects-recycle-bin-restore-confirm-copy";

const recycleBinPayload = {
  retentionDays: 30,
  workspaces: [
    {
      workspaceId: "ws-1",
      name: "Production",
      deletedProjects: [
        {
          projectId: "proj-1",
          name: "Contoso Core",
          deletedUtc: "2026-07-01T12:00:00.000Z",
          purgeAfterUtc: "2026-07-31T12:00:00.000Z",
        },
      ],
    },
  ],
};

describe("ProjectsRecycleBinPage restore confirm (TB-1290)", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("closes the previous confirmation when the new deep link no longer resolves", async () => {
    const fetchMock = vi.fn(async () => Response.json(recycleBinPayload));
    vi.stubGlobal("fetch", fetchMock);
    recycleBinNavigation.searchParams = new URLSearchParams("restoreProject=proj-1");
    try {
      const { rerender } = render(<ProjectsRecycleBinPage />);
      expect(await screen.findByRole("heading", { name: PROJECTS_RECYCLE_BIN_RESTORE_CONFIRM_TITLE })).toBeInTheDocument();

      recycleBinNavigation.searchParams = new URLSearchParams("restoreProject=missing-project");
      rerender(<ProjectsRecycleBinPage />);

      await waitFor(() => expect(screen.queryByRole("heading", { name: PROJECTS_RECYCLE_BIN_RESTORE_CONFIRM_TITLE })).not.toBeInTheDocument());
      expect(fetchMock).toHaveBeenCalledTimes(1);
    } finally {
      recycleBinNavigation.searchParams = new URLSearchParams();
    }
  });

  it("does not POST restore until the confirm dialog is accepted", async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = typeof input === "string" ? input : input.toString();

      if (url.includes("recycle-bin") && (init?.method ?? "GET") === "GET") {
        return new Response(JSON.stringify(recycleBinPayload), { status: 200 });
      }

      if (url.includes("/restore") && init?.method === "POST") {
        return new Response(null, { status: 204 });
      }

      return new Response("not found", { status: 404 });
    });

    vi.stubGlobal("fetch", fetchMock);

    render(<ProjectsRecycleBinPage />);

    await waitFor(() => {
      expect(screen.getByTestId("projects-recycle-bin-row-proj-1")).toBeInTheDocument();
    });

    expect(screen.getByTestId("projects-recycle-bin-continue-last-viewed-row")).toHaveTextContent("Contoso Core");
    expect(screen.getByTestId("projects-recycle-bin-row-proj-1")).toHaveAttribute(
      "data-recycle-bin-project-id",
      "proj-1",
    );

    fireEvent.click(screen.getByRole("button", { name: "Restore project Contoso Core" }));

    expect(
      screen.getByRole("heading", { name: PROJECTS_RECYCLE_BIN_RESTORE_CONFIRM_TITLE }),
    ).toBeInTheDocument();
    expect(fetchMock).toHaveBeenCalledTimes(1);

    fireEvent.click(screen.getByRole("button", { name: PROJECTS_RECYCLE_BIN_RESTORE_CONFIRM_ACTION_LABEL }));

    await waitFor(() => {
      expect(fetchMock.mock.calls.some((call) => String(call[0]).includes("/restore"))).toBe(true);
    });
  });

  it("keeps a project restorable without showing a deadline when the API returns no purge date", async () => {
    const workspace = recycleBinPayload.workspaces[0]!;
    const project = workspace.deletedProjects[0]!;
    const fetchMock = vi.fn(async () => new Response(JSON.stringify({
      ...recycleBinPayload,
      workspaces: [{ ...workspace, deletedProjects: [{ ...project, purgeAfterUtc: null }] }],
    }), { status: 200 }));
    vi.stubGlobal("fetch", fetchMock);

    render(<ProjectsRecycleBinPage />);

    const row = await screen.findByTestId("projects-recycle-bin-row-proj-1");
    expect(row).toHaveTextContent("No purge date reported");
    expect(row.querySelectorAll("time")).toHaveLength(1);
    expect(screen.getByTestId("projects-recycle-bin-continue-last-viewed-row")).toHaveTextContent("Contoso Core");
    fireEvent.click(screen.getByRole("button", { name: "Restore project Contoso Core" }));

    expect(screen.getByText(/No purge date was reported for this project/)).toBeInTheDocument();
    expect(screen.queryByText(/Permanent removal is scheduled/)).not.toBeInTheDocument();
    expect(fetchMock).toHaveBeenCalledTimes(1);
  });
});
