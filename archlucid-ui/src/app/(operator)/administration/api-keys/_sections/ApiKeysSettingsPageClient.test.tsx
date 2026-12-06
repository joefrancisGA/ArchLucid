import { act, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

const searchValue = vi.hoisted(() => ({ value: "" }));
const usePathnameMock = vi.hoisted(() => vi.fn(() => "/"));

vi.mock("next/navigation", async (importOriginal) => {
  const { extendNextNavigationVitestMock } = await import("@/testing/next-navigation-vitest-mock");

  return extendNextNavigationVitestMock(importOriginal, {
    usePathname: () => usePathnameMock(),
    useSearchParams: () => new URLSearchParams(searchValue.value),
  });
});

import { ApiKeysSettingsPageClient } from "./ApiKeysSettingsPageClient";
import { ApiKeysSettingsRestrictedState } from "./ApiKeysSettingsRestrictedState";

vi.mock("@/lib/api-keys-settings-access", () => ({
  isApiKeysSettingsSurfaceEnabled: () => true,
}));

vi.mock("@/lib/internal-operator-env", () => ({
  isArchLucidInternalOperatorShellEnv: () => false,
}));

describe("ApiKeysSettingsPageClient", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    searchValue.value = "";
    usePathnameMock.mockReturnValue("/");
  });

  it("renders the claim-discipline orientation strip on the live settings page", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue({
        ok: true,
        json: async () => ({
          enabled: true,
          developmentBypassAll: false,
          admin: { isConfigured: false, maskedSegments: [] },
          readOnly: { isConfigured: false, maskedSegments: [] },
        }),
      }),
    );

    render(<ApiKeysSettingsPageClient />);

    await waitFor(() => {
      expect(screen.getByTestId("api-keys-settings-page")).toBeInTheDocument();
    });

    await waitFor(() => {
      expect(screen.getByTestId("api-keys-continue-last-viewed-row")).toBeInTheDocument();
    });
    expect(screen.getByTestId("api-key-row-admin")).toHaveAttribute("data-api-key-slot", "Admin");
    expect(screen.getByTestId("api-keys-settings-sources")).toBeInTheDocument();
    expect(screen.queryByTestId("api-keys-settings-page-breadcrumb")).not.toBeInTheDocument();
  });

  it("loads masked fingerprints without internal config names and requires admin rotate confirmation", async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);

      if (url.endsWith("/api-keys") && (!init?.method || init.method === "GET")) {
        return new Response(
          JSON.stringify({
            enabled: true,
            developmentBypassAll: false,
            admin: { isConfigured: true, maskedSegments: ["****cdef"] },
            readOnly: { isConfigured: false, maskedSegments: [] },
          }),
          { status: 200, headers: { "Content-Type": "application/json" } },
        );
      }

      if (url.includes("/rotate") && init?.method === "POST") {
        return new Response(
          JSON.stringify({
            slot: "Admin",
            configPath: "Authentication:ApiKey:AdminKey",
            plaintextKey: "newkeymaterial",
            deploymentAction: "Replace",
            replaceConfigValue: "newkeymaterial",
          }),
          { status: 200, headers: { "Content-Type": "application/json" } },
        );
      }

      return new Response("not found", { status: 404 });
    });

    vi.stubGlobal("fetch", fetchMock);

    render(<ApiKeysSettingsPageClient />);

    await waitFor(() => {
      expect(screen.getByText("Ends in cdef")).toBeInTheDocument();
    });

    expect(screen.queryByText("Authentication:ApiKey:Enabled")).not.toBeInTheDocument();
    expect(screen.queryByText("DevelopmentBypassAll")).not.toBeInTheDocument();
    expect(screen.queryByText("Key Vault")).not.toBeInTheDocument();

    // Header CTA must match row gating: read-only rotate stays disabled until configured.
    expect(screen.getByRole("button", { name: "Rotate read-only key" })).toBeDisabled();

    fireEvent.click(screen.getByRole("button", { name: "Rotate admin key" }));

    const dialog = await screen.findByRole("alertdialog");
    const confirmButton = within(dialog).getByRole("button", { name: "Rotate admin key" });
    expect(confirmButton).toBeDisabled();

    fireEvent.change(screen.getByTestId("api-key-confirm-phrase"), { target: { value: "Rotate admin key" } });
    expect(confirmButton).not.toBeDisabled();

    fireEvent.click(confirmButton);

    await waitFor(() => {
      expect(screen.getByTestId("api-key-plaintext")).toHaveValue("newkeymaterial");
    });

    expect(screen.getByText("Copy this key now. ArchLucid will not show it again.")).toBeInTheDocument();
    expect(
      screen.getByText("Admin key rotation material issued — deploy the replacement value to complete rotation."),
    ).toBeInTheDocument();
    expect(screen.queryByText("Admin key rotated")).not.toBeInTheDocument();
    expect(screen.getByText("Rotation material issued")).toBeInTheDocument();
    expect(screen.getByText("This session's key events")).toBeInTheDocument();
    expect(screen.getByText("Rotation material issued this session")).toBeInTheDocument();
    expect(screen.getByRole("columnheader", { name: "Configuration" })).toBeInTheDocument();
    expect(screen.queryByRole("columnheader", { name: "Created" })).not.toBeInTheDocument();
    expect(screen.queryByRole("columnheader", { name: "Last used" })).not.toBeInTheDocument();
  });

  it.each([
    [401, "Sign in again", "/auth/signin"],
    [403, "Users and roles", "/administration/users"],
  ])("does not expose a deep-linked action before access, then focuses recovery for HTTP %s",
    async (status, link, href) => {
      usePathnameMock.mockReturnValue("/administration/api-keys");
      searchValue.value = "apiKeyAction=rotate_admin";
      let respond!: (response: Response) => void;
      const fetchMock = vi.fn(() => new Promise<Response>((resolve) => { respond = resolve; }));
      vi.stubGlobal("fetch", fetchMock);

      render(<ApiKeysSettingsPageClient />);
      expect(screen.getByText("Loading API key status…")).toBeInTheDocument();
      expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();
      respond(new Response(null, { status }));

      const restricted = await screen.findByTestId("api-keys-settings-restricted");
      const recovery = within(restricted).getByRole("region");
      expect(recovery).toHaveFocus();
      const action = within(recovery).getByRole("link", { name: link });
      expect(action).toHaveAttribute("href", href);
      expect(action.tabIndex).toBe(0);
      expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();
      expect(fetchMock.mock.calls).toHaveLength(1);
    });

  it("opens a deep-linked confirmation only after access is accepted, with no automatic rotation", async () => {
    searchValue.value = "apiKeyAction=rotate_readonly";
    const fetchMock = vi.fn().mockResolvedValue(new Response(JSON.stringify({
      enabled: true,
      admin: { isConfigured: true, maskedSegments: [] },
      readOnly: { isConfigured: true, maskedSegments: [] },
    })));
    vi.stubGlobal("fetch", fetchMock);
    render(<ApiKeysSettingsPageClient />);
    expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();
    const dialog = await screen.findByRole("alertdialog");
    expect(within(dialog).getByRole("button", { name: "Rotate read-only key" })).toBeInTheDocument();
    expect(within(dialog).getByRole("button", { name: "Cancel" })).toBeInTheDocument();
    expect(fetchMock).toHaveBeenCalledTimes(1);
  });

  it("dismisses an open deep-linked confirmation on auth change and focuses expired-session recovery", async () => {
    searchValue.value = "apiKeyAction=rotate_readonly";
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(new Response(JSON.stringify({ enabled: true, admin: {}, readOnly: {} })))
      .mockResolvedValueOnce(new Response(null, { status: 401 }));
    vi.stubGlobal("fetch", fetchMock);
    render(<ApiKeysSettingsPageClient />);
    await screen.findByRole("alertdialog");

    act(() => window.dispatchEvent(new Event("archlucid:auth-context-changed")));
    fireEvent.keyDown(document, { key: "Escape" });
    const restricted = await screen.findByTestId("api-keys-settings-restricted");
    expect(within(restricted).getByRole("region")).toHaveFocus();
    expect(within(restricted).getByRole("link", { name: "Sign in again" })).toHaveAttribute("href", "/auth/signin");
    expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();
    expect(fetchMock).toHaveBeenCalledTimes(2);
    expect(fetchMock.mock.calls.every(([path]) => !String(path).includes("/rotate"))).toBe(true);
  });

  it("ignores a delayed authorization success after a second auth change expires the active session", async () => {
    searchValue.value = "apiKeyAction=rotate_readonly";
    const settings = () => new Response(JSON.stringify({ enabled: true, admin: {}, readOnly: {} }));
    let resolveOld!: (value: Response) => void;
    const oldResponse = new Promise<Response>((resolve) => { resolveOld = resolve; });
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(settings())
      .mockReturnValueOnce(oldResponse)
      .mockResolvedValueOnce(new Response(null, { status: 401 }));
    vi.stubGlobal("fetch", fetchMock);
    render(<ApiKeysSettingsPageClient />);
    await screen.findByRole("alertdialog");

    act(() => window.dispatchEvent(new Event("archlucid:auth-context-changed")));
    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(2));
    act(() => window.dispatchEvent(new Event("archlucid:auth-context-changed")));
    await screen.findByRole("link", { name: "Sign in again" });
    await act(async () => { resolveOld(settings()); await oldResponse; });

    expect(within(screen.getByTestId("api-keys-settings-restricted")).getByRole("region")).toHaveFocus();
    expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();
    expect(fetchMock.mock.calls.every(([path]) => !String(path).includes("/rotate"))).toBe(true);
  });

  it("returns keyboard focus to page content after dismissing a deep-linked confirmation", async () => {
    searchValue.value = "apiKeyAction=rotate_readonly";
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(new Response(JSON.stringify({
      enabled: true, admin: {}, readOnly: {},
    }))));
    render(<ApiKeysSettingsPageClient />);
    const dialog = await screen.findByRole("alertdialog");
    fireEvent.keyDown(dialog, { key: "Escape" });
    await waitFor(() => expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument());
    await waitFor(() => expect(screen.getByTestId("api-keys-settings-primary-content")).toHaveFocus());
  });

  it("shows restricted state when surface is disabled", () => {
    usePathnameMock.mockReturnValue("/administration/api-keys");

    render(<ApiKeysSettingsRestrictedState reason="surface_disabled" />);

    expect(screen.getByTestId("api-keys-settings-restricted")).toBeInTheDocument();
    expect(screen.getByTestId("api-keys-settings-restricted-title")).toHaveTextContent(
      "API keys are not managed in this release.",
    );
    expect(screen.queryByTestId("api-keys-settings-page-breadcrumb")).toBeNull();
    expect(screen.getByRole("link", { name: "Users and roles" })).toHaveAttribute(
      "href",
      "/administration/users",
    );
    expect(screen.getByTestId("page-contextual-help-button")).toBeInTheDocument();
  });
});
