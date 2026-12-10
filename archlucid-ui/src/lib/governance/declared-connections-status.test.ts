import { describe, expect, it } from "vitest";

import {
  countActiveDeclaredConnections,
  isExpirationUtcInFuture,
  resolveDeclaredConnectionDisplayStatus,
} from "@/lib/governance/declared-connections-status";
import type { SecurityDeclaredConnectionRow } from "@/lib/security-declared-connection-types";

const baseRow: SecurityDeclaredConnectionRow = {
  connectionId: "id-1",
  fromCloudResourceId: "from",
  toCloudResourceId: "to",
  relationshipType: "ConnectsTo",
  rationale: "test rationale long enough",
  evidenceReference: null,
  expirationUtc: new Date(Date.now() + 3 * 24 * 60 * 60 * 1000).toISOString(),
  status: "Active",
  provenanceKind: "HumanAssertion",
  createdUtc: "2026-01-01T00:00:00Z",
  updatedUtc: "2026-01-01T00:00:00Z",
};

describe("declared-connections-status", () => {
  it("includes the 14-day boundary in near expiry", () => {
    const nowMs = Date.parse("2026-12-10T00:00:00Z");
    const boundaryMs = nowMs + 14 * 24 * 60 * 60 * 1000;
    const atBoundary = {
      ...baseRow,
      expirationUtc: new Date(boundaryMs).toISOString(),
    };

    expect(resolveDeclaredConnectionDisplayStatus(atBoundary, nowMs)).toBe("NearExpiry");
    expect(
      resolveDeclaredConnectionDisplayStatus(
        { ...atBoundary, expirationUtc: new Date(boundaryMs + 1).toISOString() },
        nowMs,
      ),
    ).toBe("Active");
  });

  it("marks active rows near expiry", () => {
    const nearExpiryRow = {
      ...baseRow,
      expirationUtc: new Date(Date.now() + 2 * 24 * 60 * 60 * 1000).toISOString(),
    };

    expect(resolveDeclaredConnectionDisplayStatus(nearExpiryRow)).toBe("NearExpiry");
  });

  it("keeps active rows that are not near expiry", () => {
    const farExpiryRow = {
      ...baseRow,
      expirationUtc: new Date(Date.now() + 30 * 24 * 60 * 60 * 1000).toISOString(),
    };

    expect(resolveDeclaredConnectionDisplayStatus(farExpiryRow)).toBe("Active");
  });

  it("returns revoked and expired statuses without near-expiry overlay", () => {
    const soon = new Date(Date.now() + 2 * 24 * 60 * 60 * 1000).toISOString();

    expect(resolveDeclaredConnectionDisplayStatus({ ...baseRow, status: "Revoked", expirationUtc: soon })).toBe(
      "Revoked",
    );
    expect(resolveDeclaredConnectionDisplayStatus({ ...baseRow, status: "Expired", expirationUtc: soon })).toBe(
      "Expired",
    );
  });

  it("treats missing status as Active for display when not near expiry", () => {
    expect(
      resolveDeclaredConnectionDisplayStatus({
        ...baseRow,
        status: undefined,
        expirationUtc: new Date(Date.now() + 30 * 24 * 60 * 60 * 1000).toISOString(),
      }),
    ).toBe("Active");
  });

  it("counts only active rows", () => {
    expect(
      countActiveDeclaredConnections([
        baseRow,
        { ...baseRow, connectionId: "id-2", status: "Revoked" },
      ]),
    ).toBe(1);
  });

  it("rejects past expiration values", () => {
    expect(isExpirationUtcInFuture("2020-01-01T00:00:00Z")).toBe(false);
    expect(isExpirationUtcInFuture("invalid")).toBe(false);
  });

  it("marks Active rows inside the 14-day near-expiry window", () => {
    const nowMs = Date.parse("2026-06-01T12:00:00Z");
    const insideWindow = new Date(nowMs + 14 * 24 * 60 * 60 * 1000).toISOString();
    const outsideWindow = new Date(nowMs + 15 * 24 * 60 * 60 * 1000).toISOString();

    expect(
      resolveDeclaredConnectionDisplayStatus({ ...baseRow, expirationUtc: insideWindow }, nowMs),
    ).toBe("NearExpiry");
    expect(
      resolveDeclaredConnectionDisplayStatus({ ...baseRow, expirationUtc: outsideWindow }, nowMs),
    ).toBe("Active");
    expect(isExpirationUtcInFuture(outsideWindow, nowMs)).toBe(true);
  });

  it("accepts future expiration values for active validation", () => {
    const future = new Date(Date.now() + 10 * 24 * 60 * 60 * 1000).toISOString();

    expect(isExpirationUtcInFuture(future)).toBe(true);
  });
});
