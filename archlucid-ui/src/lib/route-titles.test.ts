import { CREATE_ARCHITECTURE_LABEL, START_REVIEW_LABEL } from "@/lib/architecture/architecture-workflow-labels";
import { SPONSOR_DASHBOARD_HREF } from "@/lib/sponsor/sponsor-dashboard-route";
import { WORKSPACE_HEALTH_PATH } from "@/lib/workspace-health-route";
import { BUYER_SPONSOR_SUMMARY_VOCABULARY } from "@/lib/vocabulary/buyer-surface-vocabulary";
import { GOVERNANCE_AUDIT_PATH } from "@/lib/governance/governance-route-paths";
import { GOVERNANCE_OVERVIEW_PAGE_TITLE } from "@/lib/governance/governance-overview-copy";
import { OPERATOR_NAV_LINK_LABELS } from "@/lib/i18n";
import { SIGNED_RECORDS_LIST_PATH } from "@/lib/signed-records-paths";
import { INTEGRATIONS_TEAMS_PATH } from "@/lib/integrations-nav-paths";
import { afterEach, describe, expect, it, vi } from "vitest";

import { getRouteTitle } from "./route-titles";

const productLineState = vi.hoisted(() => ({
  current: "architecture" as "architecture" | "security",
}));

vi.mock("@/lib/product-line/resolve-product-line-id", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/product-line/resolve-product-line-id")>();

  return {
    ...actual,
    resolveProductLineIdFromEnv: () => productLineState.current,
  };
});

describe("getRouteTitle — static routes", () => {
  afterEach(() => {
    productLineState.current = "architecture";
  });

  it("returns known titles", () => {
    expect(getRouteTitle("/")).toBe("Home");
    expect(getRouteTitle(GOVERNANCE_AUDIT_PATH)).toBe(OPERATOR_NAV_LINK_LABELS.auditTrail);
    expect(getRouteTitle("/architecture/reviews/new")).toBe(START_REVIEW_LABEL);
    expect(getRouteTitle("/architectures/draft-1")).toBe(CREATE_ARCHITECTURE_LABEL);
    expect(getRouteTitle("/architecture/architectures/draft-1")).toBe(CREATE_ARCHITECTURE_LABEL);
    expect(getRouteTitle("/governance/approval-queue")).toBe(GOVERNANCE_OVERVIEW_PAGE_TITLE);
    expect(getRouteTitle(SIGNED_RECORDS_LIST_PATH)).toBe(OPERATOR_NAV_LINK_LABELS.sealedReviewRecords);
    expect(getRouteTitle(SPONSOR_DASHBOARD_HREF)).toBe(BUYER_SPONSOR_SUMMARY_VOCABULARY.pageTitle);
    expect(getRouteTitle(WORKSPACE_HEALTH_PATH)).toBe(
      OPERATOR_NAV_LINK_LABELS.workspaceHealth,
    );
    expect(getRouteTitle("/internal/validate-route")).toBe(OPERATOR_NAV_LINK_LABELS.replayReview);
    expect(getRouteTitle("/insights/ask-review-questions")).toBe("Ask review questions");
    expect(getRouteTitle("/insights/search-review-evidence")).toBe("Search review evidence");
  });

  it("uses Teams instead of Microsoft Teams on the SecureNow process", () => {
    productLineState.current = "security";

    expect(getRouteTitle(INTEGRATIONS_TEAMS_PATH)).toBe("Teams");
  });

  it("uses SecureNow sidebar labels for security page titles", () => {
    productLineState.current = "security";

    expect(getRouteTitle("/infrastructure/resources", "security")).toBe("Resources");
    expect(getRouteTitle("/infrastructure/ask", "security")).toBe("Ask About Your Environment");
    expect(getRouteTitle("/security/assigned-to-me", "security")).toBe("My Findings");
    expect(getRouteTitle("/security/remediation-instances", "security")).toBe("Remediation Tracker");
    expect(getRouteTitle("/security/remediation-patterns", "security")).toBe("Fix Playbooks");
  });

  it("keeps Architecture resource explorer on the operator label", () => {
    expect(getRouteTitle("/infrastructure/resources", "architecture")).toBe(
      OPERATOR_NAV_LINK_LABELS.infrastructureResources,
    );
    expect(getRouteTitle("/governance/infrastructure/resources", "architecture")).toBe("Resource explorer");
  });
});

describe("getRouteTitle — dynamic review detail", () => {
  it("returns Review detail for uuid path", () => {
    expect(getRouteTitle("/architecture/reviews/e2e-fixture-run-001")).toBe("Review detail");
  });
});

describe("getRouteTitle — manifest detail", () => {
  it("returns Finalized review record", () => {
    expect(getRouteTitle("/governance/sealed-records/abc-123")).toBe("Finalized review record");
  });
});

describe("getRouteTitle — governance policy pack detail", () => {
  it("returns Not found for leaked literal tokens in the path tail", () => {
    expect(getRouteTitle("/governance/policy-packs/undefined")).toBe("Not found");
    expect(getRouteTitle("/governance/policy-packs/null")).toBe("Not found");
  });

  it("returns Policy pack detail for normal ids", () => {
    expect(getRouteTitle("/governance/policy-packs/pack-1")).toBe("Policy pack detail");
  });

  it("returns Policy pack detail for SecureNow compliance pack ids", () => {
    expect(getRouteTitle("/compliance/policy-packs/pack-1")).toBe("Policy pack detail");
    expect(getRouteTitle("/compliance/policy-packs/pack-1#overview")).toBe("Policy pack detail");
    expect(getRouteTitle("/compliance/policy-packs/pack-1?tab=rules")).toBe("Policy pack detail");
  });

  it("returns Not found for leaked literal tokens on SecureNow pack paths", () => {
    expect(getRouteTitle("/compliance/policy-packs/undefined")).toBe("Not found");
    expect(getRouteTitle("/compliance/policy-packs/null")).toBe("Not found");
  });
});

describe("getRouteTitle — unknown path", () => {
  it("capitalizes last segment", () => {
    expect(getRouteTitle("/foo/bar-baz")).toBe("Bar baz");
  });

  it("strips trailing slash", () => {
    expect(getRouteTitle("/insights/improvement-planning/")).toBe("Improvement planning");
  });

  it("capitalizes ITSM acronym for itsm path segment", () => {
    expect(getRouteTitle("/internal/integrations/itsm")).toBe("ITSM connectors");
  });
});
