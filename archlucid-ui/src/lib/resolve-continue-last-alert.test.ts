import { describe, expect, it } from "vitest";

import {
  ALERT_INBOX_LAST_VIEWED_STORAGE_KEY,
  resolveContinueLastAlert,
} from "@/lib/resolve-continue-last-alert";
import type { AlertRecord } from "@/types/alerts";

function alert(overrides: Partial<AlertRecord> = {}): AlertRecord {
  return {
    alertId: "alert-1",
    ruleId: "rule-1",
    title: "Cost spike",
    category: "Cost",
    severity: "High",
    status: "Open",
    triggerValue: "12",
    description: "Cost increased",
    createdUtc: "2026-08-01T00:00:00.000Z",
    ...overrides,
  };
}

describe("resolveContinueLastAlert", () => {
  it("returns null when input is not an array", () => {
    expect(resolveContinueLastAlert(null)).toBeNull();
    expect(resolveContinueLastAlert({})).toBeNull();
    expect(resolveContinueLastAlert("nope")).toBeNull();
    expect(resolveContinueLastAlert([])).toBeNull();
  });

  it("falls back to the oldest unread alert when no stored id exists", () => {
    const match = resolveContinueLastAlert([
      alert({ alertId: "newer", title: "Newer", createdUtc: "2026-08-20T00:00:00.000Z", status: "Open" }),
      alert({ alertId: "older", title: "Older", createdUtc: "2026-08-01T00:00:00.000Z", status: "Open" }),
      alert({
        alertId: "resolved",
        title: "Resolved",
        createdUtc: "2026-07-01T00:00:00.000Z",
        status: "Resolved",
      }),
    ]);

    expect(match?.alertId).toBe("older");
    expect(match?.title).toBe("Older");
  });

  it("resumes the saved inbox alert before fallback and reranks when it disappears", () => {
    const key = ALERT_INBOX_LAST_VIEWED_STORAGE_KEY;
    const prior = window.localStorage.getItem(key);
    window.localStorage.setItem(key, "remembered");

    try {
      const remembered = alert({ alertId: "remembered", createdUtc: "2026-08-20T00:00:00Z" });
      const fallback = alert({ alertId: "fallback", createdUtc: "2026-08-01T00:00:00Z" });

      expect(resolveContinueLastAlert([fallback, remembered])?.alertId).toBe("remembered");
      expect(resolveContinueLastAlert([{ ...remembered, isArchived: true }, fallback])?.alertId).toBe("fallback");
    } finally {
      if (prior === null) {
        window.localStorage.removeItem(key);
      } else {
        window.localStorage.setItem(key, prior);
      }
    }
  });

  it("chooses the oldest unread instant across timezone offsets", () => {
    const key = ALERT_INBOX_LAST_VIEWED_STORAGE_KEY;
    const prior = window.localStorage.getItem(key);
    window.localStorage.removeItem(key);

    try {
      const later = alert({
        alertId: "later-instant",
        createdUtc: "2026-08-01T08:00:00Z",
        status: "Open",
      });
      const earlier = alert({
        alertId: "earlier-instant",
        createdUtc: "2026-08-01T09:30:00+02:00",
        status: "Active",
      });

      expect(resolveContinueLastAlert([later, earlier])?.alertId).toBe("earlier-instant");
    } finally {
      if (prior !== null) {
        window.localStorage.setItem(key, prior);
      }
    }
  });
});
