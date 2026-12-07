import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { OperatorShellSupportQuickLinks } from "@/components/help/OperatorShellSupportQuickLinks";
import { OPERATOR_SHELL_SUPPORT_QUICK_LINKS } from "@/lib/operator/operator-shell-support-affordances";

describe("OperatorShellSupportQuickLinks (ASPECTS-FE-D-46126)", () => {
  it("invokes onNavigate for email support as well as in-app support links", () => {
    const onNavigate = vi.fn();

    render(<OperatorShellSupportQuickLinks onNavigate={onNavigate} />);

    fireEvent.click(screen.getByRole("link", { name: OPERATOR_SHELL_SUPPORT_QUICK_LINKS.emailSupport.label }));
    expect(onNavigate).toHaveBeenCalledTimes(1);

    fireEvent.click(screen.getByRole("link", { name: OPERATOR_SHELL_SUPPORT_QUICK_LINKS.contactSupportPage.label }));
    expect(onNavigate).toHaveBeenCalledTimes(2);
  });
});