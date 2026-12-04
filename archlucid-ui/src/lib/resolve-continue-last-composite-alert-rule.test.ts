import { describe, expect, it } from "vitest";

import {
  COMPOSITE_ALERT_RULE_LAST_VIEWED_STORAGE_KEY,
  resolveContinueLastCompositeAlertRule,
  writeCompositeAlertRuleLastViewedId,
} from "@/lib/resolve-continue-last-composite-alert-rule";
import type { CompositeAlertRule } from "@/types/composite-alert-rules";

function rule(overrides: Partial<CompositeAlertRule> = {}): CompositeAlertRule {
  return {
    compositeRuleId: "composite-1",
    tenantId: "t1",
    workspaceId: "w1",
    projectId: "p1",
    name: "Cost + compliance",
    severity: "High",
    operator: "And",
    isEnabled: true,
    suppressionWindowMinutes: 1440,
    cooldownMinutes: 60,
    reopenDeltaThreshold: 0,
    dedupeScope: "RuleAndRun",
    targetChannelType: "AlertRouting",
    createdUtc: "2026-08-01T00:00:00.000Z",
    conditions: [],
    ...overrides,
  };
}

describe("resolveContinueLastCompositeAlertRule", () => {
  it("returns null when input is not an array", () => {
    expect(resolveContinueLastCompositeAlertRule(null)).toBeNull();
    expect(resolveContinueLastCompositeAlertRule({})).toBeNull();
    expect(resolveContinueLastCompositeAlertRule("nope")).toBeNull();
    expect(resolveContinueLastCompositeAlertRule([])).toBeNull();
  });

  it("falls back to the newest created rule when no stored id exists", () => {
    window.localStorage.removeItem("archlucid_composite_alert_rule_continue_last_v1");

    const match = resolveContinueLastCompositeAlertRule([
      rule({ compositeRuleId: "old", name: "Old", createdUtc: "2026-01-01T00:00:00.000Z" }),
      rule({ compositeRuleId: "new", name: "New", createdUtc: "2026-08-01T00:00:00.000Z" }),
    ]);

    expect(match?.ruleId).toBe("new");
    expect(match?.name).toBe("New");
  });

  it("ignores invalid timestamps and compares timestamps numerically", () => {
    window.localStorage.removeItem("archlucid_composite_alert_rule_continue_last_v1");

    const match = resolveContinueLastCompositeAlertRule([
      rule({ compositeRuleId: "invalid", name: "Invalid", createdUtc: "9999-not-a-date" }),
      rule({ compositeRuleId: "older", name: "Older", createdUtc: "2026-08-01T00:00:00.000Z" }),
      rule({ compositeRuleId: "newer", name: "Newer", createdUtc: "2026-07-31T21:00:00-04:00" }),
    ]);

    expect(match?.ruleId).toBe("newer");
    expect(match?.name).toBe("Newer");
  });

  it("prefers the stored rule id when it is still in the list", () => {
    window.localStorage.setItem("archlucid_composite_alert_rule_continue_last_v1", "old");

    const match = resolveContinueLastCompositeAlertRule([
      rule({ compositeRuleId: "old", name: "Old", createdUtc: "2026-01-01T00:00:00.000Z" }),
      rule({ compositeRuleId: "new", name: "New", createdUtc: "2026-08-01T00:00:00.000Z" }),
    ]);

    expect(match?.ruleId).toBe("old");
    expect(match?.name).toBe("Old");
  });

  it("falls back to the newest composite rule when the remembered rule is no longer listed", () => {
    const preferred = rule({ compositeRuleId: "older", name: "Earlier review alert", createdUtc: "2026-08-01T08:00:00Z" });
    const other = rule({ compositeRuleId: "fallback-winner", name: "Later review alert", createdUtc: "2026-08-25T08:00:00Z" });
    const key = COMPOSITE_ALERT_RULE_LAST_VIEWED_STORAGE_KEY;
    const prior = window.localStorage.getItem(key);

    try {
      writeCompositeAlertRuleLastViewedId(" removed ");
      const fallback = resolveContinueLastCompositeAlertRule([preferred, other]);

      expect(fallback?.compositeRuleId).toBe("fallback-winner");
    } finally {
      if (prior === null) {
        window.localStorage.removeItem(key);
      } else {
        window.localStorage.setItem(key, prior);
      }
    }
  });
});
