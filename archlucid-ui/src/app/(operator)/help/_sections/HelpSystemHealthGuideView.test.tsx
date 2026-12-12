import { render, screen, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("@/app/(operator)/help/HelpTopicHashScroll", () => ({
  HelpTopicHashScroll: () => null,
}));

import { HelpSystemHealthGuideView } from "@/app/(operator)/help/_sections/HelpSystemHealthGuideView";
import { resolveGuideHeadingsForStrip } from "@/lib/claim-discipline-policy";
import {
  expectClaimDisciplineBandContent,
  expectClaimDisciplineHeading,
  expectWhereToGoNextFollowUpLinks,
  whereToGoNextFollowUpLinksForTests,
} from "@/lib/claim-discipline-test-helpers";
import { HELP_PAGE_LAYOUT } from "@/lib/help/help-page-layout";
import {
  SYSTEM_HEALTH_HELP_CLAIM_DISCIPLINE,
  SYSTEM_HEALTH_HELP_CLAIM_DISCIPLINE_HEADING,
  SYSTEM_HEALTH_HELP_SOURCES,
} from "@/lib/system-health-help-evidence-copy";
import {
  SYSTEM_HEALTH_HELP_CLAIM_HEADING_ID,
  SYSTEM_HEALTH_HELP_GUIDE_HEADINGS,
  SYSTEM_HEALTH_HELP_NEGATION_DRIFT_MARKERS,
  SYSTEM_HEALTH_HELP_PRIMARY_ACTION,
  SYSTEM_HEALTH_HELP_READINESS_HELPER,
  SYSTEM_HEALTH_HELP_TILE_ITEMS,
} from "@/lib/system-health-help-guide-content";
import { SYSTEM_HEALTH_HELP_TOPIC_LABEL } from "@/lib/system-health-evidence-copy";
import { SYSTEM_HEALTH_HELP_HEADER_CLAIM_DISCIPLINE_TEST_ID } from "@/lib/system-health-help-page-copy";
import { getProductDocumentationEntry } from "@/lib/product-documentation-registry";

describe("HelpSystemHealthGuideView", () => {
  const entry = getProductDocumentationEntry("system-health");

  it("renders provenance, breadcrumb, header CTA, readiness helper, claim discipline, and stacked sources", () => {
    if (entry === undefined) {
      throw new Error("Expected system-health documentation entry.");
    }

    render(<HelpSystemHealthGuideView entry={entry} />);

    expect(screen.getByTestId("help-system-health-guide")).toBeInTheDocument();
    expect(screen.queryByTestId("help-topic-breadcrumb")).not.toBeInTheDocument();
    expect(screen.getByTestId("help-topic-registry-provenance")).toHaveTextContent("Guide last reviewed 2026-08-13");
    expect(screen.getByTestId("help-system-health-readiness-helper")).toHaveTextContent(
      SYSTEM_HEALTH_HELP_READINESS_HELPER,
    );
    expect(screen.queryByTestId("help-system-health-action-panel")).not.toBeInTheDocument();
    expect(screen.queryByTestId("help-system-health-role-precondition-tag")).not.toBeInTheDocument();
    expectClaimDisciplineBandContent(
      screen,
      "help-system-health",
      "help-system-health-claim-discipline",
      SYSTEM_HEALTH_HELP_CLAIM_DISCIPLINE.slice(0, 40),
    );
    expect(screen.getByTestId(SYSTEM_HEALTH_HELP_HEADER_CLAIM_DISCIPLINE_TEST_ID)).toHaveTextContent(
      SYSTEM_HEALTH_HELP_CLAIM_DISCIPLINE,
    );
    expectClaimDisciplineHeading(
      screen,
      "help-system-health",
      SYSTEM_HEALTH_HELP_CLAIM_DISCIPLINE_HEADING,
      SYSTEM_HEALTH_HELP_CLAIM_HEADING_ID,
    );
    expect(screen.getByTestId("help-system-health-overview").className).toContain(HELP_PAGE_LAYOUT.readingBody);
    for (const phrase of SYSTEM_HEALTH_HELP_NEGATION_DRIFT_MARKERS.overviewMustNotContain) {
      expect(screen.getByTestId("help-system-health-overview").textContent).not.toContain(phrase);
    }
    expect(screen.getByTestId("help-system-health-primary-cta")).toHaveAttribute(
      "href",
      SYSTEM_HEALTH_HELP_PRIMARY_ACTION.href,
    );
    expect(screen.getAllByRole("link", { name: SYSTEM_HEALTH_HELP_PRIMARY_ACTION.label })).toHaveLength(1);
    expect(screen.getByRole("heading", { name: SYSTEM_HEALTH_HELP_TOPIC_LABEL })).toBeInTheDocument();

    const tileRegion = within(screen.getByTestId("help-system-health-tile-items"));

    for (const item of SYSTEM_HEALTH_HELP_TILE_ITEMS) {
      if (item.href === undefined) {
        expect(tileRegion.queryByRole("link", { name: item.label })).not.toBeInTheDocument();
        expect(tileRegion.getByText(item.label)).toBeInTheDocument();
      } else {
        expect(tileRegion.getByRole("link", { name: item.label })).toHaveAttribute("href", item.href);
      }
    }

    const sourcesRegion = within(screen.getByTestId("help-system-health-sources"));
    expectWhereToGoNextFollowUpLinks(sourcesRegion, SYSTEM_HEALTH_HELP_SOURCES);

    for (const source of whereToGoNextFollowUpLinksForTests(SYSTEM_HEALTH_HELP_SOURCES)) {
      if (source.when !== undefined) {
        expect(sourcesRegion.getByText(source.when)).toBeInTheDocument();
      }
    }

    expect(screen.queryByRole("link", { name: "Read troubleshooting help →" })).not.toBeInTheDocument();
    expect(screen.queryByRole("link", { name: "Read connection status help →" })).not.toBeInTheDocument();

    const guideHeadings = resolveGuideHeadingsForStrip(
      "help-system-health",
      SYSTEM_HEALTH_HELP_GUIDE_HEADINGS,
      SYSTEM_HEALTH_HELP_CLAIM_HEADING_ID,
    );

    for (const heading of guideHeadings) {
      expect(screen.getByRole("heading", { name: heading.title })).toHaveAttribute("id", heading.id);
    }
  });
});
