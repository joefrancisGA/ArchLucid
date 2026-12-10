import { describe, expect, it } from "vitest";

import {
  countDeclaredConnectionsByStatus,
  filterDeclaredConnectionsByStatus,
  parseDeclaredConnectionsStatusFilter,
} from "@/lib/governance/declared-connections-table-filter";
import type { SecurityDeclaredConnectionRow } from "@/lib/security-declared-connection-types";

const activeRow: SecurityDeclaredConnectionRow = {
  connectionId: "connection-1",
  fromCloudResourceId: "from-resource",
  toCloudResourceId: "to-resource",
  relationshipType: "ConnectsTo",
  rationale: "Connection evidence retained for review.",
  evidenceReference: null,
  expirationUtc: "2027-01-01T00:00:00Z",
  status: "Active",
  provenanceKind: "HumanAssertion",
  createdUtc: "2026-09-25T00:00:00Z",
  updatedUtc: "2026-09-25T00:00:00Z",
};

describe("declared-connections-table-filter", () => {
  it("counts every declared display status without treating the all filter as a row status", () => {
    expect(
      countDeclaredConnectionsByStatus([
        activeRow,
        { ...activeRow, connectionId: "connection-2", status: "Revoked" },
      ]),
    ).toMatchObject({
      all: 2,
      Active: 1,
      Revoked: 1,
    });
  });

  it("parses unknown status filters as all", () => {
    expect(parseDeclaredConnectionsStatusFilter(null)).toBe("all");
    expect(parseDeclaredConnectionsStatusFilter("not-a-status")).toBe("all");
    expect(parseDeclaredConnectionsStatusFilter(" unknown ")).toBe("all");
    expect(parseDeclaredConnectionsStatusFilter("  ")).toBe("all");
    expect(parseDeclaredConnectionsStatusFilter("NearExpiry")).toBe("NearExpiry");
  });

  it("filters rows by resolved display status including NearExpiry", () => {
    const nowMs = Date.parse("2026-01-01T00:00:00Z");
    const farRow = {
      ...activeRow,
      expirationUtc: new Date(nowMs + 30 * 24 * 60 * 60 * 1000).toISOString(),
    };
    const nearExpiryRow = {
      ...activeRow,
      connectionId: "connection-near",
      expirationUtc: new Date(nowMs + 2 * 24 * 60 * 60 * 1000).toISOString(),
    };

    expect(countDeclaredConnectionsByStatus([farRow, nearExpiryRow])).toMatchObject({
      all: 2,
      Active: 1,
      NearExpiry: 1,
    });

    expect(filterDeclaredConnectionsByStatus([farRow, nearExpiryRow], "NearExpiry")).toHaveLength(1);

    const filtered = filterDeclaredConnectionsByStatus(
      [
        farRow,
        nearExpiryRow,
        { ...activeRow, connectionId: "connection-3", status: "Revoked" },
      ],
      "NearExpiry",
    );

    expect(filtered).toHaveLength(1);
    expect(filtered.map((row) => row.connectionId)).toEqual(["connection-near"]);
  });
});