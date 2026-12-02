import { describe, expect, it, beforeEach } from "vitest";

import {
  readSidebarNavGroupExpansionState,
  SIDEBAR_NAV_GROUP_DEFAULT_EXPANSION,
  SIDEBAR_NAV_GROUP_EXPANSION_STORAGE_KEY,
  writeSidebarNavGroupExpansionState,
} from "@/lib/sidebar-nav-group-expansion-storage";

describe("sidebar-nav-group-expansion-storage", () => {
  beforeEach(() => {
    localStorage.clear();
  });

  it("defaults review work expanded and deeper groups collapsed for fresh users", () => {
    expect(readSidebarNavGroupExpansionState()).toEqual(SIDEBAR_NAV_GROUP_DEFAULT_EXPANSION);
  });

  it("persists expanded groups in versioned storage", () => {
    writeSidebarNavGroupExpansionState({
      pilot: true,
      "operate-analysis": true,
      "operate-governance": false,
      "operate-policy": false,
      "operate-compliance": false,
      "operate-integrations": false,
      "operate-security": false,
      "operate-infrastructure": false,
      "securenow-home": false,
      "securenow-findings": false,
      "securenow-environment": false,
      "securenow-remediation": false,
      "securenow-compliance": false,
      "securenow-data-sources": false,
      "securenow-integrations": false,
      "operator-admin": true,
      "operator-system-admin": false,
    });

    expect(readSidebarNavGroupExpansionState()).toEqual({
      pilot: true,
      "operate-analysis": true,
      "operate-governance": false,
      "operate-policy": false,
      "operate-compliance": false,
      "operate-integrations": false,
      "operate-security": false,
      "operate-infrastructure": false,
      "securenow-home": false,
      "securenow-findings": false,
      "securenow-environment": false,
      "securenow-remediation": false,
      "securenow-compliance": false,
      "securenow-data-sources": false,
      "securenow-integrations": false,
      "operator-admin": true,
      "operator-system-admin": false,
    });
  });

  it("preserves explicitly collapsed groups when neighboring groups are expanded", () => {
    const choices = {
      ...SIDEBAR_NAV_GROUP_DEFAULT_EXPANSION,
      "operate-governance": true,
      "operate-integrations": true,
    };

    writeSidebarNavGroupExpansionState(choices);

    expect(readSidebarNavGroupExpansionState()).toEqual(choices);
  });

  it("uses legacy neighbor fallbacks when independent groups were not yet saved", () => {
    localStorage.setItem(
      SIDEBAR_NAV_GROUP_EXPANSION_STORAGE_KEY,
      JSON.stringify({ "operate-governance": true, "operate-integrations": true }),
    );

    expect(readSidebarNavGroupExpansionState()).toMatchObject({
      "operate-policy": true,
      "operate-compliance": true,
      "operate-security": true,
    });
  });

  it("migrates legacy administration preference without resetting other groups", () => {
    localStorage.setItem("archlucid_nav_show_administration", "1");

    expect(readSidebarNavGroupExpansionState()["operator-admin"]).toBe(true);
    expect(readSidebarNavGroupExpansionState()["operate-analysis"]).toBe(true);
  });

  it("migrates legacy extended/advanced preferences to expanded analysis and governance", () => {
    localStorage.setItem("archlucid_nav_show_extended", "1");
    localStorage.setItem("archlucid_nav_show_advanced", "1");

    const state = readSidebarNavGroupExpansionState();

    expect(state["operate-analysis"]).toBe(true);
    expect(state["operate-governance"]).toBe(true);
    expect(state["operate-policy"]).toBe(true);
    expect(state["operate-compliance"]).toBe(true);
    expect(state["operate-integrations"]).toBe(true);
    expect(state["operate-security"]).toBe(true);
  });

  it("migrates retired operate-reports expansion into operate-analysis", () => {
    localStorage.setItem(
      SIDEBAR_NAV_GROUP_EXPANSION_STORAGE_KEY,
      JSON.stringify({
        pilot: true,
        "operate-analysis": false,
        "operate-governance": false,
        "operate-policy": false,
        "operate-reports": true,
        "operate-integrations": false,
        "operator-admin": false,
        "operator-system-admin": false,
      }),
    );

    expect(readSidebarNavGroupExpansionState()["operate-analysis"]).toBe(true);
  });

  it("ignores corrupt v2 JSON safely and falls back to defaults when no legacy keys exist", () => {
    localStorage.setItem(SIDEBAR_NAV_GROUP_EXPANSION_STORAGE_KEY, "{not-json");

    expect(readSidebarNavGroupExpansionState()).toEqual(SIDEBAR_NAV_GROUP_DEFAULT_EXPANSION);
  });
});
