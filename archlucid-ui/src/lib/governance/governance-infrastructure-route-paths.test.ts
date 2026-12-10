import { describe, expect, it } from "vitest";

import {
  GOVERNANCE_INFRASTRUCTURE_ASK_PATH,
  GOVERNANCE_INFRASTRUCTURE_DECLARED_CONNECTIONS_PATH,
  GOVERNANCE_INFRASTRUCTURE_DRIFT_PATH,
  GOVERNANCE_INFRASTRUCTURE_PATH,
  SECURENOW_INFRASTRUCTURE_ASK_PATH,
  SECURENOW_INFRASTRUCTURE_DECLARED_CONNECTIONS_PATH,
  SECURENOW_INFRASTRUCTURE_DRIFT_PATH,
  SECURENOW_INFRASTRUCTURE_PATH,
  isGovernanceInfrastructureAskRoutePath,
  isGovernanceInfrastructureRoutePath,
} from "@/lib/governance/governance-infrastructure-route-paths";

describe("governance infrastructure route paths", () => {
  it("matches infrastructure hub and workbench routes", () => {
    expect(isGovernanceInfrastructureRoutePath(GOVERNANCE_INFRASTRUCTURE_PATH)).toBe(true);
    expect(isGovernanceInfrastructureRoutePath("/governance/infrastructure/drift")).toBe(true);
    expect(isGovernanceInfrastructureRoutePath(GOVERNANCE_INFRASTRUCTURE_DECLARED_CONNECTIONS_PATH)).toBe(true);
    expect(isGovernanceInfrastructureRoutePath(SECURENOW_INFRASTRUCTURE_PATH)).toBe(true);
    expect(isGovernanceInfrastructureRoutePath(SECURENOW_INFRASTRUCTURE_DRIFT_PATH)).toBe(true);
    expect(isGovernanceInfrastructureRoutePath(SECURENOW_INFRASTRUCTURE_DECLARED_CONNECTIONS_PATH)).toBe(true);
    expect(isGovernanceInfrastructureRoutePath("/governance/alerts")).toBe(false);
  });

  it("keeps SecureNow and governance infrastructure paths in distinct namespaces", () => {
    expect(SECURENOW_INFRASTRUCTURE_PATH).not.toBe(GOVERNANCE_INFRASTRUCTURE_PATH);
    expect(SECURENOW_INFRASTRUCTURE_DRIFT_PATH).toMatch(/^\/infrastructure\//);
    expect(GOVERNANCE_INFRASTRUCTURE_PATH).toMatch(/^\/governance\/infrastructure/);
  });

  it("matches Ask routes only for Ask helper", () => {
    expect(isGovernanceInfrastructureAskRoutePath(GOVERNANCE_INFRASTRUCTURE_ASK_PATH)).toBe(true);
    expect(isGovernanceInfrastructureAskRoutePath(SECURENOW_INFRASTRUCTURE_ASK_PATH)).toBe(true);
    expect(isGovernanceInfrastructureAskRoutePath("/governance/infrastructure/drift")).toBe(false);
  });

  it("keeps SecureNow infrastructure paths distinct from governance infrastructure paths", () => {
    expect(SECURENOW_INFRASTRUCTURE_PATH).not.toBe(GOVERNANCE_INFRASTRUCTURE_PATH);
    expect(SECURENOW_INFRASTRUCTURE_DRIFT_PATH).not.toBe(GOVERNANCE_INFRASTRUCTURE_DRIFT_PATH);
    expect(SECURENOW_INFRASTRUCTURE_PATH).toBe("/infrastructure");
    expect(GOVERNANCE_INFRASTRUCTURE_PATH.startsWith("/governance/")).toBe(true);
  });
});
