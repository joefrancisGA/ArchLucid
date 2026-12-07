import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { AdminDeploymentStatusPageView } from "./AdminDeploymentStatusPageView";
import type { AdminDeploymentStatusPageViewModel } from "./admin-deployment-status-view-model";

vi.mock("next/link", () => ({
  default: ({ children, href }: { children: React.ReactNode; href: string }) => (
    <a href={href}>{children}</a>
  ),
}));

function buildModel(overrides: Partial<AdminDeploymentStatusPageViewModel>): AdminDeploymentStatusPageViewModel {
  return {
    isDemo: false,
    loading: false,
    error: null,
    status: null,
    lastRefreshedAt: null,
    refresh: async () => undefined,
    ...overrides,
  };
}

const sampleStatus: NonNullable<AdminDeploymentStatusPageViewModel["status"]> = {
  environment: "staging",
  releaseBuildId: "build-1",
  sourceCommit: "abc",
  frontendBuildId: "fe-1",
  apiBuildId: "api-1",
  workerBuildId: "worker-1",
  deploymentTimeUtc: "2026-01-01T00:00:00Z",
  activePlatformRevision: "rev-1",
  healthStatus: "Healthy",
  readinessStatus: "Healthy",
  databaseMigrationVersion: "20260101",
  latestSmokeTestResult: "Pass",
  lastKnownGoodBuildId: "build-0",
  componentAgreement: "Match",
  componentAgreementDetail: "All components agree",
  overallStatus: "Healthy",
  overallStatusLabel: "All checks passed",
  links: [],
  generatedAtUtc: "2026-01-01T00:00:00Z",
};

describe("AdminDeploymentStatusPageView (ASPECTS-FE-D-44096)", () => {
  it("hides overall status strip while a refresh is in flight", () => {
    render(
      <AdminDeploymentStatusPageView
        model={buildModel({
          loading: true,
          status: sampleStatus,
        })}
      />,
    );

    expect(screen.queryByTestId("admin-deployment-status-overall-tag")).not.toBeInTheDocument();
  });

  it("shows overall status when loaded data is current", () => {
    render(
      <AdminDeploymentStatusPageView
        model={buildModel({
          loading: false,
          status: sampleStatus,
        })}
      />,
    );

    expect(screen.getByTestId("admin-deployment-status-overall-tag")).toBeInTheDocument();
  });
});