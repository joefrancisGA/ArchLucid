import { act, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";

import { ContactSupportHelpEmailSection } from "./ContactSupportHelpEmailSection";
import { clearOperatorScopeStorage, writeOperatorScopeToStorage } from "@/lib/operator/operator-scope-storage";

function selectWorkspace(workspaceId: string, workspaceLabel: string) {
  writeOperatorScopeToStorage({
    tenantId: "test-tenant", workspaceId, projectId: "test-project", workspaceLabel, projectLabel: "",
  });
}

describe("ContactSupportHelpEmailSection", () => {
  afterEach(() => { clearOperatorScopeStorage(); });

  it("uses current workspace context in the template after changing or clearing the selection", () => {
    selectWorkspace("old", "Old workspace");
    render(<ContactSupportHelpEmailSection />);

    const body = () => new URL(screen.getByTestId("contact-support-help-email-template").getAttribute("href")!)
      .searchParams.get("body");
    expect(body()).toContain("Old workspace");

    act(() => selectWorkspace("new", "New workspace"));
    expect(body()).toContain("New workspace");
    expect(body()).not.toContain("Old workspace");

    act(() => clearOperatorScopeStorage());
    expect(body()).not.toContain("New workspace");
  });
});
