import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { setPolicyPackAssignmentEnabled } from "@/lib/api";
import type { PolicyPackWorkspaceSelectionItem } from "@/types/policy-packs";

import { PolicyPacksWorkspaceSelectionWithPreview } from "./PolicyPacksWorkspaceSelectionWithPreview";
import { usePolicyPacksWorkspaceSelection } from "./use-policy-packs-workspace-selection";

const navigation = vi.hoisted(() => ({ search: "", replace: vi.fn() }));
vi.mock("next/navigation", () => ({
  usePathname: () => "/governance/policy-packs",
  useSearchParams: () => new URLSearchParams(navigation.search),
  useRouter: () => ({ replace: navigation.replace }),
}));
vi.mock("@/lib/api", async (importOriginal) => ({
  ...await importOriginal<typeof import("@/lib/api")>(),
  setPolicyPackAssignmentEnabled: vi.fn(),
}));

const item: PolicyPackWorkspaceSelectionItem = {
  assignmentId: "assignment-one",
  policyPackId: "pack-one",
  name: "Example pack",
  description: "",
  packType: "ProjectCustom",
  currentVersion: "1",
  isEnabled: true,
  isGloballyActive: true,
  isOrganizationRequired: false,
};
const load = vi.fn(async () => {});
const setFailure = vi.fn();

function Workspace() {
  const selection = usePolicyPacksWorkspaceSelection({ canMutatePacks: true, load, setFailure });

  return (
    <PolicyPacksWorkspaceSelectionWithPreview
      canMutatePacks
      registeredPackCount={1}
      items={[item]}
      loading={false}
      togglingAssignmentId={selection.togglingAssignmentId}
      togglingOrganizationRequiredAssignmentId={null}
      onToggle={selection.onToggleWorkspaceSelection}
      onToggleOrganizationRequired={vi.fn()}
    />
  );
}

describe("workspace policy pack confirmation", () => {
  beforeEach(() => {
    navigation.search = "packToggleAssignmentId=assignment-one&packToggleNext=disable";
    navigation.replace.mockImplementation((href: string) => {
      navigation.search = new URL(href, "http://localhost").search;
    });
    vi.mocked(setPolicyPackAssignmentEnabled).mockReset();
  });

  it("offers undo only once the authority has accepted the change", async () => {
    const update = Promise.withResolvers<Awaited<ReturnType<typeof setPolicyPackAssignmentEnabled>>>();
    vi.mocked(setPolicyPackAssignmentEnabled).mockReturnValueOnce(update.promise);
    render(<Workspace />);

    await act(async () => {
      fireEvent.click(await screen.findByRole("button", { name: "Confirm disable pack" }));
    });

    expect(setPolicyPackAssignmentEnabled).toHaveBeenCalledExactlyOnceWith("assignment-one", false);
    expect(screen.queryByRole("button", { name: "Undo" })).not.toBeInTheDocument();

    await act(async () => update.resolve(undefined));
    expect(screen.getByRole("button", { name: "Undo" })).toBeInTheDocument();
    expect(screen.getByTestId("policy-packs-workspace-toggle-undo")).toHaveTextContent("Disabled Example pack for this workspace.");
  });

  it("does not claim success or offer undo after the authority rejects the change", async () => {
    vi.mocked(setPolicyPackAssignmentEnabled).mockRejectedValueOnce(new Error("Assignment update rejected"));
    render(<Workspace />);

    fireEvent.click(await screen.findByRole("button", { name: "Confirm disable pack" }));

    await waitFor(() => expect(setFailure).toHaveBeenCalledWith(expect.objectContaining({
      message: expect.any(String),
    })));
    expect(load).not.toHaveBeenCalled();
    expect(screen.queryByRole("button", { name: "Undo" })).not.toBeInTheDocument();
    expect(screen.getByRole("checkbox", { name: "Example pack" })).toBeChecked();
  });
});
