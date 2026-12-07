"use client";

import Link from "next/link";

import { HelpPilotRoiMeasurementSection } from "@/app/(operator)/help/_sections/HelpPilotRoiMeasurementSection";
import { HelpSponsorReportClaimOrientationStrip } from "@/app/(operator)/help/_sections/HelpSponsorReportClaimOrientationStrip";
import { HelpSponsorSummaryHeaderActions } from "@/app/(operator)/help/_sections/HelpSponsorSummaryHeaderActions";
import { HelpTopicHashScroll } from "@/app/(operator)/help/HelpTopicHashScroll";
import { HelpTopicGuidePageHeader } from "@/components/help/HelpTopicGuidePageHeader";
import { SponsorSendPathHonestyPanel } from "@/components/help/SponsorSendPathHonestyPanel";
import { HelpTopicTableOfContents } from "@/components/help/HelpTopicTableOfContents";
import { MarketingAccessibilityMarkdownFragment } from "@/components/marketing/MarketingAccessibilityMarkdownFragment";
import { Button } from "@/components/ui/button";
import {
  DESIGN_TOKENS,
  OPERATOR_LAYOUT,
  OPERATOR_TYPOGRAPHY,
} from "@/lib/design-tokens";
import { isBuyerPolishedOperatorShellEnv } from "@/lib/demo-ui-env";
import { extractHelpMarkdownHeadings } from "@/lib/help/help-markdown-headings";
import {
  extractMarkdownSectionsByAnchor,
  omitMarkdownSectionsByAnchor,
} from "@/lib/help/help-markdown-sections";
import {
  normalizeSponsorReportMarkdownArtifacts,
  prepareHelpMarkdownForPresentation,
} from "@/lib/help/help-markdown-presentation";
import {
  HELP_PAGE_LAYOUT,
  HELP_PAGE_MIN_TOC_HEADINGS,
  resolveHelpPageContentGridClass,
} from "@/lib/help/help-page-layout";
import type { ProductDocumentationEntry } from "@/lib/product-documentation-registry";
import { PILOT_ROI_MEASUREMENT_HELP_SECTION_TITLE } from "@/lib/sponsor/pilot-roi-measurement-help-guide-content";
import {
  SPONSOR_SUMMARY_HELP_CANONICAL_PATH,
  SPONSOR_SUMMARY_HELP_CLAIM_DISCIPLINE,
} from "@/lib/sponsor/sponsor-report-help-evidence-copy";
import {
  SPONSOR_SUMMARY_HELP_OVERVIEW,
  SPONSOR_SUMMARY_HELP_PAGE_TITLE,
  SPONSOR_SUMMARY_HELP_PRIMARY_ACTIONS,
  SponsorReportHelpPageSubtitle,
} from "@/lib/sponsor/sponsor-report-help-guide-content";
import {
  SPONSOR_REPORT_HELP_FIRST_VIEWPORT_TEST_ID,
  SPONSOR_REPORT_HELP_HEADER_CLAIM_DISCIPLINE_TEST_ID,
  SPONSOR_REPORT_HELP_PRIMARY_CONTENT_ID,
  SPONSOR_REPORT_HELP_SKIP_LINK_LABEL,
  SPONSOR_REPORT_HELP_SKIP_TARGET_ID,
} from "@/lib/sponsor/sponsor-report-help-page-copy";
import { cn } from "@/lib/utils";
import { operatorPageContainerClass } from "@/components/operator/OperatorPageContainer";

type HelpSponsorSummaryGuideViewProps = {
  readonly entry: ProductDocumentationEntry;
  readonly markdown: string;
};

/** Buyer-safe sponsor report orientation for `/help/sponsor-report` (EXE). */
export function HelpSponsorSummaryGuideView(
  props: HelpSponsorSummaryGuideViewProps,
): React.JSX.Element {
  const { entry, markdown } = props;
  const buyerPolishedShell = isBuyerPolishedOperatorShellEnv();
  const sourceDocPath = entry.sourcePaths[0] ?? "";
  const presentationOptions = { helpTopicSlug: entry.slug };

  const sponsorBriefRaw = omitMarkdownSectionsByAnchor(markdown, ["pilot-roi-measurement"]);
  const pilotRoiRaw = extractMarkdownSectionsByAnchor(markdown, ["pilot-roi-measurement"], false);

  const preparedSponsorBrief = prepareHelpMarkdownForPresentation(sponsorBriefRaw, sourceDocPath, presentationOptions);
  const normalizedSponsorBrief = normalizeSponsorReportMarkdownArtifacts(preparedSponsorBrief);
  const preparedPilotRoi = prepareHelpMarkdownForPresentation(pilotRoiRaw, sourceDocPath, presentationOptions);

  const headings = extractHelpMarkdownHeadings(
    [normalizedSponsorBrief, preparedPilotRoi].filter((chunk) => chunk.trim().length > 0).join("\n\n"),
  ).map((heading) =>
    heading.id === "pilot-roi-measurement"
      ? { ...heading, title: PILOT_ROI_MEASUREMENT_HELP_SECTION_TITLE }
      : heading,
  );
  const readingBodyClass = cn("m-0 max-w-3xl leading-relaxed", HELP_PAGE_LAYOUT.readingBody);
  const showSectionNav = headings.length >= HELP_PAGE_MIN_TOC_HEADINGS;
  const contentGridClass = resolveHelpPageContentGridClass(showSectionNav ? headings.length : 0);

  return (
    <article
      className={cn(operatorPageContainerClass("workflow"), OPERATOR_LAYOUT.majorSectionGap)}
      data-testid="help-sponsor-report-guide"
    >
      <a href={`#${SPONSOR_REPORT_HELP_SKIP_TARGET_ID}`} className={HELP_PAGE_LAYOUT.technicalReferenceSkipLink}>
        {SPONSOR_REPORT_HELP_SKIP_LINK_LABEL}
      </a>
      <HelpTopicHashScroll />

      <div
        id={SPONSOR_REPORT_HELP_PRIMARY_CONTENT_ID}
        data-testid={SPONSOR_REPORT_HELP_PRIMARY_CONTENT_ID}
        className={cn("scroll-mt-24 space-y-6", OPERATOR_LAYOUT.sectionStack)}
      >
        <HelpTopicGuidePageHeader
          title={SPONSOR_SUMMARY_HELP_PAGE_TITLE}
          titleTestId="help-sponsor-report-page-title"
          subtitle={SponsorReportHelpPageSubtitle(buyerPolishedShell)}
          navHref={SPONSOR_SUMMARY_HELP_CANONICAL_PATH}
          headingLevel="h1"
          claimDiscipline={SPONSOR_SUMMARY_HELP_CLAIM_DISCIPLINE}
          claimDisciplineTestId={SPONSOR_REPORT_HELP_HEADER_CLAIM_DISCIPLINE_TEST_ID}
          actions={<HelpSponsorSummaryHeaderActions entry={entry} />}
        />

        <div
          id={SPONSOR_REPORT_HELP_SKIP_TARGET_ID}
          data-testid={SPONSOR_REPORT_HELP_FIRST_VIEWPORT_TEST_ID}
          className={cn(
            "scroll-mt-24 space-y-6 border-b border-neutral-200 pb-6 dark:border-neutral-800",
            OPERATOR_LAYOUT.sectionStack,
          )}
        >
          <p className={readingBodyClass} data-testid="help-sponsor-report-overview">
            {SPONSOR_SUMMARY_HELP_OVERVIEW}
          </p>

          <section
            className="space-y-3 rounded-md border border-neutral-200 bg-neutral-50/80 p-4 dark:border-neutral-700 dark:bg-neutral-900/40"
            data-testid="help-sponsor-report-action-panel"
            aria-labelledby="help-sponsor-report-action-panel-heading"
          >
            <h2
              id="help-sponsor-report-action-panel-heading"
              className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}
            >
              Start or open sponsor outputs
            </h2>
            <div className="flex flex-wrap items-center gap-2">
              <Button asChild size="sm" variant="primary">
                <Link href={SPONSOR_SUMMARY_HELP_PRIMARY_ACTIONS.startFirstReview.href}>
                  {SPONSOR_SUMMARY_HELP_PRIMARY_ACTIONS.startFirstReview.label}
                </Link>
              </Button>
              <Button asChild size="sm" variant="outline">
                <Link href={SPONSOR_SUMMARY_HELP_PRIMARY_ACTIONS.firstArchitectureReview.href}>
                  {SPONSOR_SUMMARY_HELP_PRIMARY_ACTIONS.firstArchitectureReview.label}
                </Link>
              </Button>
              <Button asChild size="sm" variant="outline">
                <Link href={SPONSOR_SUMMARY_HELP_PRIMARY_ACTIONS.openSponsorValueReport.href}>
                  {SPONSOR_SUMMARY_HELP_PRIMARY_ACTIONS.openSponsorValueReport.label}
                </Link>
              </Button>
              <Button asChild size="sm" variant="outline">
                <Link href={SPONSOR_SUMMARY_HELP_PRIMARY_ACTIONS.openSponsorDashboard.href}>
                  {SPONSOR_SUMMARY_HELP_PRIMARY_ACTIONS.openSponsorDashboard.label}
                </Link>
              </Button>
              <Link
                href={SPONSOR_SUMMARY_HELP_PRIMARY_ACTIONS.pilotRoiModel.href}
                className={cn(
                  "text-sm underline-offset-2 hover:underline",
                  DESIGN_TOKENS.accent.link,
                  OPERATOR_TYPOGRAPHY.body,
                )}
              >
                {SPONSOR_SUMMARY_HELP_PRIMARY_ACTIONS.pilotRoiModel.label}
              </Link>
            </div>
          </section>

          <div className={contentGridClass}>
            <div className={cn("min-w-0 space-y-6", "max-w-[42rem] lg:max-w-none")}>
              {normalizedSponsorBrief.trim().length > 0 ? (
                <div className={HELP_PAGE_LAYOUT.contentColumn} data-testid="help-sponsor-report-content">
                  <MarketingAccessibilityMarkdownFragment
                    markdownBody={normalizedSponsorBrief}
                    preparedMarkdownOverride={normalizedSponsorBrief}
                    tableCaption={`${entry.title} reference table`}
                    presentation="help"
                    sourceDocPath={sourceDocPath}
                    helpTopicSlug={entry.slug}
                  />
                </div>
              ) : null}

              <HelpPilotRoiMeasurementSection
                markdown={pilotRoiRaw}
                sourceDocPath={sourceDocPath}
                helpTopicSlug={entry.slug}
              />
            </div>

            {showSectionNav ? <HelpTopicTableOfContents headings={headings} enableScrollSpy /> : null}
          </div>
        </div>

        <div data-testid="help-sponsor-report-orientation-bottom">
          <SponsorSendPathHonestyPanel testIdPrefix="help-sponsor-report" />
          <HelpSponsorReportClaimOrientationStrip />
        </div>
      </div>
    </article>
  );
}
