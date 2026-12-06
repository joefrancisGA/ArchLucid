import { fireEvent, render, screen, within } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { TeamsNotificationsSelector } from "./TeamsNotificationsSelector";

const nav = vi.hoisted(() => ({ params: new URLSearchParams(), replace: vi.fn() }));

vi.mock("next/navigation", () => ({
  usePathname: () => "/integrations/teams",
  useRouter: () => ({ replace: nav.replace }),
  useSearchParams: () => nav.params,
}));

function selector() {
  return (
    <TeamsNotificationsSelector
      enabledTriggers={new Set()}
      canMutate={false}
      saving={false}
      showValidationError={false}
      onToggle={vi.fn()}
      onSelectRecommended={vi.fn()}
      onSelectAll={vi.fn()}
      onClearAll={vi.fn()}
    />
  );
}

describe("Teams notification groups", () => {
  beforeEach(() => {
    nav.params = new URLSearchParams();
    nav.replace.mockReset();
  });

  it("lets a read-only operator reopen a notification group hidden by a saved URL", () => {
    nav.params = new URLSearchParams("teamsNotificationsCollapsedCategories=architecture-and-review,governance-and-risk&view=connect");
    render(selector());

    const architecture = within(screen.getByRole("region", { name: "Architecture and review" }));
    const risk = within(screen.getByRole("region", { name: "Approval and risk" }));
    expect(architecture.queryByRole("checkbox")).not.toBeInTheDocument();
    expect(risk.queryByRole("checkbox")).not.toBeInTheDocument();

    const show = architecture.getByRole("button", { name: "Show Architecture and review" });
    expect(show).toHaveAttribute("aria-expanded", "false");
    const controlledId = show.getAttribute("aria-controls");
    expect(controlledId).not.toBeNull();
    expect(document.getElementById(controlledId!)).not.toBeVisible();
    fireEvent.click(show);

    expect(architecture.getByRole("button", { name: "Hide Architecture and review" }))
      .toHaveAttribute("aria-expanded", "true");
    expect(architecture.getAllByRole("checkbox")[0]).toBeDisabled();
    expect(risk.queryByRole("checkbox")).not.toBeInTheDocument();
    const [href, options] = nav.replace.mock.lastCall ?? [];
    const params = new URL(href, "https://example.test").searchParams;
    expect(params.get("view")).toBe("connect");
    expect(params.get("teamsNotificationsCollapsedCategories")).toBe("governance-and-risk");
    expect(options).toEqual({ scroll: false });
  });

  it("keeps open defaults and honors an explicit all-open URL", () => {
    const view = render(selector());
    expect(screen.getByRole("button", { name: "Hide Architecture and review" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Show Workspace administration" })).toBeInTheDocument();

    nav.params = new URLSearchParams("teamsNotificationsCollapsedCategories=");
    view.rerender(selector());
    expect(screen.getByRole("button", { name: "Hide Workspace administration" })).toBeInTheDocument();
    expect(nav.replace).not.toHaveBeenCalled();
  });
});
