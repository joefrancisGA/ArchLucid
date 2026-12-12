import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { OperatorHomeWorkingPrimaryCta } from "@/components/operator-home/OperatorHomeWorkingPrimaryCta";
import {
  REVIEWS_NEW_GUIDED_INTAKE_HREF,
  startReviewFromArchitectureHref,
} from "@/lib/architecture/architecture-routes";
import type { ArchitectureDraftRegistryEntry } from "@/lib/architecture/architecture-draft-registry";
import { OPERATOR_HOME_CONTINUE_REVIEW_INTAKE_CTA } from "@/lib/buyer/buyer-polish-copy";
import { OPERATOR_HOME_BUYER_ORIENTATION_PARAGRAPH } from "@/app/(operator)/_sections/operator-home-page-surface-copy";
import {
  WORKING_HOME_CONTINUE_DRAFT_HELPER,
  WORKING_HOME_NEW_REVIEW_BRIDGE_COPY,
  WORKING_HOME_OPEN_ARCHITECTURE_HELPER,
} from "@/lib/system-not-job-no-second-start-cta-working";

const { useArchitectureDraftRegistryEntries, resolveContinueLastArchitectureIdentityTarget } = vi.hoisted(() => ({
  useArchitectureDraftRegistryEntries: vi.fn<() => ArchitectureDraftRegistryEntry[]>(() => []),
  resolveContinueLastArchitectureIdentityTarget: vi.fn(() => null as {
    architectureId: string;
    label: string;
    href: string;
    visitedAtUtc: string;
  } | null),
}));

vi.mock("@/hooks/use-architecture-draft-registry-entries", () => ({
  useArchitectureDraftRegistryEntries,
}));

vi.mock("@/lib/resolve-continue-last-architecture-identity", () => ({
  resolveContinueLastArchitectureIdentityTarget,
}));

function intakeDraftEntry(): ArchitectureDraftRegistryEntry {
  return {
    draftId: "arch-1",
    displayName: "ArchLucid",
    customerStatus: "ready-for-review",
    ownerLabel: "You",
    lastUpdatedUtc: "2026-09-01T00:00:00.000Z",
    linkedReviewId: null,
    serverUpdatedUtc: "2026-09-01T00:00:00.000Z",
    serverDraftStatus: "ReadyForReview",
  };
}

describe("OperatorHomeWorkingPrimaryCta (PC-05)", () => {
  it("opens the architecture draft editor when no architecture or draft exists", () => {
    resolveContinueLastArchitectureIdentityTarget.mockReturnValue(null);
    useArchitectureDraftRegistryEntries.mockReturnValue([]);

    render(<OperatorHomeWorkingPrimaryCta />);

    const link = screen.getByTestId("operator-home-working-new-review-primary");

    expect(link).toHaveAttribute("href", REVIEWS_NEW_GUIDED_INTAKE_HREF);
    expect(link).toHaveTextContent("New review");
    expect(screen.queryByText(OPERATOR_HOME_BUYER_ORIENTATION_PARAGRAPH)).toBeNull();
    expect(screen.queryByText(WORKING_HOME_NEW_REVIEW_BRIDGE_COPY)).toBeNull();
    expect(OPERATOR_HOME_BUYER_ORIENTATION_PARAGRAPH.toLowerCase()).not.toContain("resume");
  });

  it("prefers the last-open architecture identity desk over draft resume", () => {
    resolveContinueLastArchitectureIdentityTarget.mockReturnValue({
      architectureId: "architecture-identity-001",
      label: "Payments platform",
      href: "/architecture/architectures/architecture-identity-001",
      visitedAtUtc: "2026-09-01T00:00:00.000Z",
    });
    useArchitectureDraftRegistryEntries.mockReturnValue([intakeDraftEntry()]);

    render(<OperatorHomeWorkingPrimaryCta />);

    const resume = screen.getByTestId("operator-home-working-resume-primary");

    expect(resume).toHaveAttribute("href", "/architecture/architectures/architecture-identity-001");
    expect(resume).toHaveTextContent("Open Payments platform");
    expect(screen.getByText(WORKING_HOME_OPEN_ARCHITECTURE_HELPER)).toBeInTheDocument();
    expect(screen.queryByTestId("operator-home-working-new-review-primary")).toBeNull();
  });

  it("shows draft resume when no architecture identity is cached", () => {
    resolveContinueLastArchitectureIdentityTarget.mockReturnValue(null);
    useArchitectureDraftRegistryEntries.mockReturnValue([intakeDraftEntry()]);

    render(<OperatorHomeWorkingPrimaryCta />);

    const resume = screen.getByTestId("operator-home-working-resume-primary");

    expect(resume).toHaveAttribute("href", startReviewFromArchitectureHref("arch-1"));
    expect(resume).toHaveTextContent(OPERATOR_HOME_CONTINUE_REVIEW_INTAKE_CTA);
    expect(screen.getByText(WORKING_HOME_CONTINUE_DRAFT_HELPER)).toBeInTheDocument();
    expect(screen.queryByTestId("operator-home-working-new-review-primary")).toBeNull();
  });

  it("AO-13: never uses a peer review detail href as the Working Home primary", () => {
    resolveContinueLastArchitectureIdentityTarget.mockReturnValue(null);
    useArchitectureDraftRegistryEntries.mockReturnValue([
      {
        ...intakeDraftEntry(),
        linkedReviewId: "run-peer-001",
        serverDraftStatus: "RunSpawned",
      },
    ]);

    render(<OperatorHomeWorkingPrimaryCta />);

    const primary = screen.getByTestId("operator-home-working-new-review-primary");
    const pathOnly = (primary.getAttribute("href") ?? "").split("?")[0] ?? "";

    expect(pathOnly).not.toMatch(/^\/architecture\/reviews\/(?!new$)[^/]+$/);
  });
});
