import type { Page } from "@playwright/test";

export async function expandSecureNowSidebarGroup(page: Page, groupId: string): Promise<void> {
  const toggle = page.getByTestId(`sidebar-group-toggle-${groupId}`);
  await toggle.scrollIntoViewIfNeeded();

  if ((await toggle.getAttribute("aria-expanded")) !== "true") {
    await toggle.click();
  }
}

export async function clickSecureNowSidebarGroupNavLink(
  page: Page,
  groupId: string,
  navLabel: string,
): Promise<void> {
  const group = page.getByTestId(`sidebar-group-${groupId}`);
  await group.getByRole("link", { name: navLabel, exact: true }).click();
}