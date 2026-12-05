import { beforeEach, describe, expect, it, vi } from "vitest";
import * as tz from "./iana-time-zone-preference";
import * as follow from "./where-to-go-next-preference";
import * as mode from "./workspace-mode/workspace-mode-preference";
import * as workbench from "./workspace-mode/professional-workbench-preference";

const api = vi.hoisted(() => ({ get: vi.fn(), put: vi.fn() }));
vi.mock("@/lib/api/user-preferences", () => ({
  getUserPreferences: api.get,
  setUserIanaTimeZonePreference: api.put,
  setUserWhereToGoNextEnabled: api.put,
  setUserWorkspaceMode: api.put,
  setUserProfessionalWorkbenchEnabled: api.put,
}));

const starting = {
  ianaTimeZoneId: "America/New_York",
  ianaTimeZoneIsExplicit: true,
  whereToGoNextEnabled: true,
  whereToGoNextIsExplicit: true,
  workspaceMode: "guided",
  professionalWorkbenchEnabled: true,
  professionalWorkbenchEnabledIsExplicit: true,
};

describe("preference account hydration", () => {
  beforeEach(() => {
    window.localStorage.clear();
    api.get.mockReset();
    api.put.mockResolvedValue(undefined);
  });

  const preferences = [
    { name: "time zone", sync: tz.syncIanaTimeZonePreferenceFromServer,
      save: () => tz.persistIanaTimeZonePreference("America/Chicago"),
      read: tz.readStoredIanaTimeZonePreference, local: "America/Chicago", remote: "America/New_York" },
    { name: "follow-up strips", sync: follow.syncWhereToGoNextEnabledFromServer,
      save: () => follow.persistWhereToGoNextEnabled(false),
      read: follow.readWhereToGoNextEnabledFromStorage, local: false, remote: true },
    { name: "workspace mode", sync: mode.syncWorkspaceModeFromServer,
      save: () => mode.persistWorkspaceMode("working"),
      read: mode.readWorkspaceModeFromStorage, local: "working", remote: "guided" },
    { name: "workbench layout", sync: workbench.syncProfessionalWorkbenchFromServer,
      save: () => workbench.persistProfessionalWorkbenchEnabled(false),
      read: workbench.readProfessionalWorkbenchEnabledFromStorage, local: false, remote: true },
  ];
  it.each(preferences)("preserves the newer $name choice when an older read resolves", async ({ sync, save, read, local, remote }) => {
    let respond!: (value: typeof starting) => void;
    api.get.mockImplementationOnce(() => new Promise<typeof starting>((resolve) => { respond = resolve; }));
    const readBeforeSave = sync();
    await vi.waitFor(() => expect(api.get).toHaveBeenCalledOnce());
    expect(await save()).toBe(true);
    respond(starting);
    await expect(readBeforeSave).resolves.toBeNull();
    expect(read()).toBe(local);

    api.get.mockResolvedValueOnce(starting);
    await expect(sync()).resolves.toBe(remote);
    expect(read()).toBe(remote);
  });
});
