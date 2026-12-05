import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, expect, it, vi } from "vitest";
import { IdentityProvidersOverviewStatusFailureNotice } from "./IdentityProvidersOverviewStatusFailureNotice";

const route = "/administration/identity-providers";
const param = "identityProvidersOverviewStatusFailureDetailsOpen";
vi.mock("next/navigation", () => ({ usePathname: () => "/administration/identity-providers" }));

afterEach(() => window.history.replaceState(null, "", "/"));

it("preserves a deep-linked disclosure and commits the native open state", async () => {
  window.history.replaceState(null, "", `${route}?other=keep&${param}=1`);
  render(<IdentityProvidersOverviewStatusFailureNotice
    failure={{ message: "Status unavailable", statusCode: 503 }}
    refreshing={false}
    onRefresh={vi.fn()}
  />);

  const details = screen.getByText("HTTP status: 503").closest("details")!;
  expect(details.open).toBe(true);
  await act(async () => fireEvent(details, new Event("toggle")));
  expect(details.open).toBe(true);
  expect(new URLSearchParams(window.location.search).get(param)).toBe("1");

  await act(async () => {
    details.open = false;
    fireEvent(details, new Event("toggle"));
  });
  expect(details.open).toBe(false);
  expect(new URLSearchParams(window.location.search).has(param)).toBe(false);
  expect(new URLSearchParams(window.location.search).get("other")).toBe("keep");
});
