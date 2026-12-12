import Link from "next/link";

import { HelpTopicHashScroll } from "@/app/(operator)/help/HelpTopicHashScroll";
import { SponsorSendPathHonestyPanel } from "@/components/help/SponsorSendPathHonestyPanel";
import { StandardsRulesHelpClaimDisciplineStrip } from "@/components/help/StandardsRulesHelpClaimDisciplineStrip";
import { StandardsRulesHelpEvidenceOrientationStrip } from "@/components/help/StandardsRulesHelpEvidenceOrientationStrip";
import { HelpTopicBreadcrumb } from "@/components/help/HelpTopicBreadcrumb";
import { HelpTopicGuidePageHeader } from "@/components/help/HelpTopicGuidePageHeader";
import { HelpTopicRegistryProvenanceLine } from "@/components/help/HelpTopicRegistryProvenanceLine";
import { HelpTopicTableOfContents } from "@/components/help/HelpTopicTableOfContents";
import { Button } from "@/components/ui/button";
import { isBuyerPolishedOperatorShellEnv } from "@/lib/demo-ui-env";
import {
  OPERATOR_LAYOUT,
  OPERATOR_LINK,
  OPERATOR_SHELL_SCROLL_OFFSET_CLASS,
  OPERATOR_TYPOGRAPHY,
} from "@/lib/design-tokens";
import {
  expectsVisibleClaimDisciplineBand,
  resolveGuideHeadingsForStrip,
  resolvePageHeaderClaimDisciplineForStrip,
  resolvePageHeaderClaimDisciplineTestIdForStrip,
} from "@/lib/claim-discipline-policy";
import { HELP_PAGE_LAYOUT, resolveHelpPageContentGridClass } from "@/lib/help/help-page-layout";
import type { ProductDocumentationEntry } from "@/lib/product-documentation-registry";
import {
  STANDARDS_RULES_HELP_BREADCRUMB_TOPIC_TITLE,
  STANDARDS_RULES_HELP_CLAIM_HEADING_ID,
  STANDARDS_RULES_HELP_GUIDE_HEADINGS,
  STANDARDS_RULES_HELP_PAGE_EYEBROW,
  STANDARDS_RULES_HELP_PAGE_TITLE,
  STANDARDS_RULES_HELP_PRIMARY_ACTION,
  STANDARDS_RULES_HELP_PRIMARY_CONTENT_ID,
  STANDARDS_RULES_HELP_SKIP_LINK_LABEL,
  resolveStandardsRulesHelpTableItems,
  standardsRulesHelpHowToReadSteps,
  standardsRulesHelpOverview,
  standardsRulesHelpPageSubtitle,
} from "@/lib/standards-rules-help-guide-content";
import { resolveProductLineIdFromEnv } from "@/lib/product-line/resolve-product-line-id";
import {
  STANDARDS_RULES_HELP_CANONICAL_PATH,
  STANDARDS_RULES_HELP_CLAIM_DISCIPLINE,
  resolveStandardsRulesHelpOrientationSources,
} from "@/lib/standards-rules-help-evidence-copy";
import { STANDARDS_RULES_HELP_HEADER_CLAIM_DISCIPLINE_TEST_ID } from "@/lib/standards-rules-help-page-copy";
import { cn } from "@/lib/utils";
import { operatorPageContainerClass } from "@/components/operator/OperatorPageContainer";

type HelpStandardsRulesGuideViewProps = {
  readonly entry: ProductDocumentationEntry;
};

function HelpSectionHeading(props: { readonly id: string; readonly children: string }): React.ReactElement {
  return (
    <h2
      id={props.id}
      className={cn(OPERATOR_SHELL_SCROLL_OFFSET_CLASS, OPERATOR_TYPOGRAPHY.sectionTitle, "m-0 scroll-mt-24")}
    >
      {props.children}
    </h2>
  );
}

/** Operator standards & rules orientation for `/help/standards-and-rules`. */
export function HelpStandardsRulesGuideView(props: HelpStandardsRulesGuideViewProps): React.ReactElement {
  const { entry } = props;
  const productLineId = resolveProductLineIdFromEnv();
  const buyerPolishedShell = isBuyerPolishedOperatorShellEnv();
  const guideHeadings = resolveGuideHeadingsForStrip(
    "help-standards-rules",
    STANDARDS_RULES_HELP_GUIDE_HEADINGS,
    STANDARDS_RULES_HELP_CLAIM_HEADING_ID,
  );
  const contentGridClass = resolveHelpPageContentGridClass(guideHeadings.length);
  const readingBodyClass = cn("m-0 leading-relaxed", HELP_PAGE_LAYOUT.readingBody);
  const orientationSources = buyerPolishedShell
    ? resolveStandardsRulesHelpOrientationSources(productLineId)
    : undefined;

  return (
    <article
      className={cn(operatorPageContainerClass("workflow"), OPERATOR_LAYOUT.majorSectionGap)}
      data-testid="help-standards-rules-guide"
    >
      <a
        href={`#${STANDARDS_RULES_HELP_PRIMARY_CONTENT_ID}`}
        className={HELP_PAGE_LAYOUT.technicalReferenceSkipLink}
      >
        {STANDARDS_RULES_HELP_SKIP_LINK_LABEL}
      </a>

      <HelpTopicHashScroll />

      <HelpTopicGuidePageHeader
        eyebrow={buyerPolishedShell ? undefined : STANDARDS_RULES_HELP_PAGE_EYEBROW}
        title={STANDARDS_RULES_HELP_PAGE_TITLE}
        titleTestId="help-standards-rules-page-title"
        subtitle={standardsRulesHelpPageSubtitle(buyerPolishedShell, productLineId)}
        navHref={STANDARDS_RULES_HELP_CANONICAL_PATH}
        headingLevel="h1"
        breadcrumb={<HelpTopicBreadcrumb topicTitle={STANDARDS_RULES_HELP_BREADCRUMB_TOPIC_TITLE} />}
        metadata={buyerPolishedShell ? undefined : <HelpTopicRegistryProvenanceLine entry={entry} />}
        claimDiscipline={resolvePageHeaderClaimDisciplineForStrip(
          "help-standards-rules",
          STANDARDS_RULES_HELP_CLAIM_DISCIPLINE,
        )}
        claimDisciplineTestId={resolvePageHeaderClaimDisciplineTestIdForStrip(
          "help-standards-rules",
          STANDARDS_RULES_HELP_HEADER_CLAIM_DISCIPLINE_TEST_ID,
        )}
        actions={
          <Button asChild size="sm" variant="primary">
            <Link href={STANDARDS_RULES_HELP_PRIMARY_ACTION.href}>{STANDARDS_RULES_HELP_PRIMARY_ACTION.label}</Link>
          </Button>
        }
      />

      {expectsVisibleClaimDisciplineBand("help-standards-rules") ? (
        <StandardsRulesHelpClaimDisciplineStrip />
      ) : null}

      <SponsorSendPathHonestyPanel testIdPrefix="help-standards-rules" showSsoOptional={false} />

      <div className={contentGridClass}>
        <div
          id={STANDARDS_RULES_HELP_PRIMARY_CONTENT_ID}
          className={cn(HELP_PAGE_LAYOUT.contentColumn, "scroll-mt-24 space-y-4")}
        >
          <div data-testid="help-standards-rules-orientation-top">
            <StandardsRulesHelpEvidenceOrientationStrip
              readingBodyClassName={HELP_PAGE_LAYOUT.readingBody}
              sources={orientationSources}
            />
          </div>

          <p className={readingBodyClass} data-testid="help-standards-rules-overview">
            {standardsRulesHelpOverview(productLineId)}
          </p>

          <section
            aria-labelledby="what-standards-and-rules-shows"
            className="space-y-3 border-t border-neutral-200 pt-4 dark:border-neutral-800"
          >
            <HelpSectionHeading id="what-standards-and-rules-shows">What standards & rules shows</HelpSectionHeading>
            <dl
              className={cn("m-0 grid gap-3 sm:grid-cols-2", HELP_PAGE_LAYOUT.readingBody)}
              data-testid="help-standards-rules-table-items"
            >
              {resolveStandardsRulesHelpTableItems(productLineId).map((item) => (
                <div key={item.label}>
                  <dt className="font-medium text-al-text-primary">
                    <Link className={OPERATOR_LINK.nav} href={item.href}>
                      {item.label}
                    </Link>
                  </dt>
                  <dd className="m-0 mt-1 text-al-text-secondary">{item.detail}</dd>
                </div>
              ))}
            </dl>
          </section>

          <section
            aria-labelledby="how-to-read-standards-and-rules"
            className="space-y-3 border-t border-neutral-200 pt-4 dark:border-neutral-800"
          >
            <HelpSectionHeading id="how-to-read-standards-and-rules">How standards & rules work</HelpSectionHeading>
            <ol
              className={cn("m-0 list-decimal space-y-2 pl-5", HELP_PAGE_LAYOUT.readingBody)}
              data-testid="help-standards-rules-how-stepper"
            >
              {standardsRulesHelpHowToReadSteps(productLineId).map((step) => (
                <li key={step}>{step}</li>
              ))}
            </ol>
          </section>
        </div>

        <HelpTopicTableOfContents headings={guideHeadings} enableScrollSpy />
      </div>
    </article>
  );
}
