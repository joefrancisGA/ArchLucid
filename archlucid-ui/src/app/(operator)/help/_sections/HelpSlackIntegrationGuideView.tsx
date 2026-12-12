"use client";

import { HelpSlackIntegrationHeaderActions } from "@/app/(operator)/help/_sections/HelpSlackIntegrationHeaderActions";
import { useProductLine } from "@/components/product-line/ProductLineProvider";
import { HelpSlackIntegrationCredentialHandlingDisclosure } from "@/app/(operator)/help/_sections/HelpSlackIntegrationCredentialHandlingDisclosure";
import { HelpSlackIntegrationSourcesOrientationStrip } from "@/app/(operator)/help/_sections/HelpSlackIntegrationSourcesOrientationStrip";
import { HelpSlackIntegrationWorkspaceReadinessStrip } from "@/app/(operator)/help/_sections/HelpSlackIntegrationWorkspaceReadinessStrip";
import { HelpTopicHashScroll } from "@/app/(operator)/help/HelpTopicHashScroll";
import { SlackIntegrationHelpClaimDisciplineStrip } from "@/components/help/SlackIntegrationHelpClaimDisciplineStrip";
import { SponsorSendPathHonestyPanel } from "@/components/help/SponsorSendPathHonestyPanel";
import { SlackIntegrationHelpEvidenceOrientationStrip } from "@/components/help/SlackIntegrationHelpEvidenceOrientationStrip";
import { HelpTopicGuidePageHeader } from "@/components/help/HelpTopicGuidePageHeader";
import { HelpTopicRegistryProvenanceLine } from "@/components/help/HelpTopicRegistryProvenanceLine";
import { HelpTopicTableOfContents } from "@/components/help/HelpTopicTableOfContents";
import { operatorPageContainerClass } from "@/components/operator/OperatorPageContainer";
import {
  expectsVisibleClaimDisciplineBand,
  resolveGuideHeadingsForStrip,
  resolvePageHeaderClaimDisciplineForStrip,
  resolvePageHeaderClaimDisciplineTestIdForStrip,
} from "@/lib/claim-discipline-policy";
import { isBuyerPolishedOperatorShellEnv } from "@/lib/demo-ui-env";
import { formatHelpTopicApplicabilityMetadata } from "@/lib/help/help-topic-applicability-metadata";
import {
  OPERATOR_DISCLOSURE_TRIGGER_CLASS,
  OPERATOR_LAYOUT,
  OPERATOR_SHELL_SCROLL_OFFSET_CLASS,
  OPERATOR_TYPOGRAPHY,
} from "@/lib/design-tokens";
import { HELP_PAGE_LAYOUT, resolveHelpPageContentGridClass } from "@/lib/help/help-page-layout";
import type { ProductDocumentationEntry } from "@/lib/product-documentation-registry";
import {
  SLACK_INTEGRATION_HELP_CREDENTIAL_DISCLOSURE_BODY,
  SLACK_INTEGRATION_HELP_CREDENTIAL_DISCLOSURE_TITLE,
  SLACK_INTEGRATION_HELP_FEATURE_ITEMS,
  SLACK_INTEGRATION_HELP_GUIDE_HEADINGS,
  SLACK_INTEGRATION_HELP_HOW_TO_READ_STEPS,
  SLACK_INTEGRATION_HELP_OVERVIEW,
  SLACK_INTEGRATION_HELP_PAGE_SUBTITLE,
  SLACK_INTEGRATION_HELP_PAGE_TITLE,
  SLACK_INTEGRATION_HELP_BUYER_START_HERE_HELPER,
  SLACK_INTEGRATION_HELP_SETUP_STEPS,
  SLACK_INTEGRATION_HELP_START_HERE_CARD_TITLE,
  SLACK_INTEGRATION_HELP_CLAIM_HEADING_ID,
} from "@/lib/slack-integration-help-guide-content";
import {
  SLACK_INTEGRATION_HELP_CANONICAL_PATH,
  SLACK_INTEGRATION_HELP_CLAIM_DISCIPLINE,
} from "@/lib/slack-integration-help-evidence-copy";
import {
  SLACK_INTEGRATION_HELP_BUYER_OVERVIEW,
  SLACK_INTEGRATION_HELP_FIRST_VIEWPORT_TEST_ID,
  SLACK_INTEGRATION_HELP_HEADER_CLAIM_DISCIPLINE_TEST_ID,
  slackIntegrationHelpPageLead,
  SLACK_INTEGRATION_HELP_PAGE_SUBTITLE_BUYER,
  SLACK_INTEGRATION_HELP_PRIMARY_CONTENT_ID,
  SLACK_INTEGRATION_HELP_SKIP_LINK_LABEL,
  SLACK_INTEGRATION_HELP_SKIP_TARGET_ID,
  SLACK_INTEGRATION_HELP_WORKSPACE_TEST_ID,
} from "@/lib/slack-integration-help-page-copy";
import { SLACK_INTEGRATION_HELP_TOPIC_LABEL } from "@/lib/slack-integration-evidence-copy";
import { cn } from "@/lib/utils";

type HelpSlackIntegrationGuideViewProps = {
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

function SlackIntegrationStartHerePanel(props: { readonly buyerPolishedShell: boolean }): React.ReactElement {
  return (
    <section
      className="space-y-3 rounded-md border border-neutral-200 bg-neutral-50/80 p-4 dark:border-neutral-700 dark:bg-neutral-900/40"
      data-testid="help-slack-integration-action-panel"
      aria-labelledby="help-slack-integration-action-panel-heading"
    >
      <h2
        id="help-slack-integration-action-panel-heading"
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}
      >
        {SLACK_INTEGRATION_HELP_START_HERE_CARD_TITLE}
      </h2>
      <HelpSlackIntegrationWorkspaceReadinessStrip showSetupPrecondition={!props.buyerPolishedShell} />
      {props.buyerPolishedShell ? (
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="help-slack-integration-buyer-start-here-helper"
        >
          {SLACK_INTEGRATION_HELP_BUYER_START_HERE_HELPER}
        </p>
      ) : null}
    </section>
  );
}

function slackIntegrationHelpPageSubtitle(buyerPolishedShell: boolean): string {
  return buyerPolishedShell ? SLACK_INTEGRATION_HELP_PAGE_SUBTITLE_BUYER : SLACK_INTEGRATION_HELP_PAGE_SUBTITLE;
}

/** Operator Slack integration orientation for `/help/slack-integration`. */
export function HelpSlackIntegrationGuideView(props: HelpSlackIntegrationGuideViewProps): React.ReactElement {
  const { entry } = props;
  const buyerPolishedShell = isBuyerPolishedOperatorShellEnv();
  const { productLine } = useProductLine();
  const guideHeadings = resolveGuideHeadingsForStrip(
    "help-slack-integration",
    SLACK_INTEGRATION_HELP_GUIDE_HEADINGS,
    SLACK_INTEGRATION_HELP_CLAIM_HEADING_ID,
  );
  const tocHeadings = buyerPolishedShell
    ? guideHeadings.filter((heading) => heading.id !== "where-to-go-next")
    : guideHeadings;
  const contentGridClass = resolveHelpPageContentGridClass(tocHeadings.length);
  const readingBodyClass = cn("m-0 leading-relaxed", HELP_PAGE_LAYOUT.readingBody);
  const buyerProvenanceLine = formatHelpTopicApplicabilityMetadata(entry);
  const buyerHeaderMetadata =
    buyerProvenanceLine === null
      ? null
      : (
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.label)}
          data-testid="help-slack-integration-buyer-provenance"
        >
          {buyerProvenanceLine}
        </p>
      );

  return (
    <article
      className={cn(operatorPageContainerClass("workflow"), OPERATOR_LAYOUT.majorSectionGap)}
      data-testid="help-slack-integration-guide"
    >
      {buyerPolishedShell ? (
        <a href={`#${SLACK_INTEGRATION_HELP_SKIP_TARGET_ID}`} className={HELP_PAGE_LAYOUT.technicalReferenceSkipLink}>
          {SLACK_INTEGRATION_HELP_SKIP_LINK_LABEL}
        </a>
      ) : null}
      <HelpTopicHashScroll />

      <div
        id={SLACK_INTEGRATION_HELP_PRIMARY_CONTENT_ID}
        data-testid={SLACK_INTEGRATION_HELP_PRIMARY_CONTENT_ID}
        className={cn("scroll-mt-24 space-y-6", OPERATOR_LAYOUT.sectionStack)}
      >
        <HelpTopicGuidePageHeader
          title={SLACK_INTEGRATION_HELP_PAGE_TITLE}
          titleTestId="help-slack-integration-page-title"
          subtitle={slackIntegrationHelpPageSubtitle(buyerPolishedShell)}
          subtitleClassName={
            buyerPolishedShell ? cn("max-w-3xl", HELP_PAGE_LAYOUT.readingBody) : undefined
          }
          navHref={SLACK_INTEGRATION_HELP_CANONICAL_PATH}
          headingLevel="h1"
          claimDiscipline={resolvePageHeaderClaimDisciplineForStrip(
            "help-slack-integration",
            SLACK_INTEGRATION_HELP_CLAIM_DISCIPLINE,
          )}
          claimDisciplineTestId={resolvePageHeaderClaimDisciplineTestIdForStrip(
            "help-slack-integration",
            SLACK_INTEGRATION_HELP_HEADER_CLAIM_DISCIPLINE_TEST_ID,
          )}
          metadata={
            buyerPolishedShell ? buyerHeaderMetadata : <HelpTopicRegistryProvenanceLine entry={entry} />
          }
          actions={buyerPolishedShell ? undefined : <HelpSlackIntegrationHeaderActions />}
        />

        {buyerPolishedShell || !expectsVisibleClaimDisciplineBand("help-slack-integration") ? null : (
          <SlackIntegrationHelpClaimDisciplineStrip />
        )}

        {buyerPolishedShell ? (
          <div
            id={SLACK_INTEGRATION_HELP_SKIP_TARGET_ID}
            data-testid={SLACK_INTEGRATION_HELP_FIRST_VIEWPORT_TEST_ID}
            className={cn(
              "scroll-mt-24 space-y-4 border-b border-neutral-200 pb-6 dark:border-neutral-800",
              OPERATOR_LAYOUT.sectionStack,
            )}
          >
            <div className="space-y-4" data-testid="help-slack-integration-buyer-intro">
              <p className={readingBodyClass} data-testid="help-slack-integration-intro">
                {slackIntegrationHelpPageLead(productLine)}
              </p>
            </div>
            <SlackIntegrationStartHerePanel buyerPolishedShell={buyerPolishedShell} />
          </div>
        ) : null}

        {buyerPolishedShell ? (
          <p className={readingBodyClass} data-testid="help-slack-integration-overview">
            {SLACK_INTEGRATION_HELP_BUYER_OVERVIEW}
          </p>
        ) : null}

        <section
          className={buyerPolishedShell ? cn("min-w-0", OPERATOR_LAYOUT.sectionStack) : undefined}
          data-testid={buyerPolishedShell ? SLACK_INTEGRATION_HELP_WORKSPACE_TEST_ID : undefined}
        >
          <div className={buyerPolishedShell ? "min-w-0 space-y-4" : contentGridClass}>
            <div className={cn(HELP_PAGE_LAYOUT.contentColumn, "space-y-4")}>
            {!buyerPolishedShell ? (
              <SlackIntegrationHelpEvidenceOrientationStrip readingBodyClassName={HELP_PAGE_LAYOUT.readingBody} />
            ) : null}

            {!buyerPolishedShell ? (
              <p className={readingBodyClass} data-testid="help-slack-integration-overview">
                {SLACK_INTEGRATION_HELP_OVERVIEW}
              </p>
            ) : null}

            {!buyerPolishedShell ? (
              <SlackIntegrationStartHerePanel buyerPolishedShell={buyerPolishedShell} />
            ) : null}

            <section
              aria-labelledby="what-slack-notifications-do"
              className="space-y-3 border-t border-neutral-200 pt-4 dark:border-neutral-800"
            >
              <HelpSectionHeading id="what-slack-notifications-do">What Slack notifications do</HelpSectionHeading>
              <dl
                className={cn("m-0 grid gap-3 sm:grid-cols-2", HELP_PAGE_LAYOUT.readingBody)}
                data-testid="help-slack-integration-feature-items"
              >
                {SLACK_INTEGRATION_HELP_FEATURE_ITEMS.map((item) => (
                  <div key={item.label}>
                    <dt className="font-medium text-al-text-primary">{item.label}</dt>
                    <dd className="m-0 mt-1 text-al-text-secondary">{item.detail}</dd>
                  </div>
                ))}
              </dl>
              <HelpSlackIntegrationCredentialHandlingDisclosure />
            </section>

            <section
              aria-labelledby="set-up-slack-notifications"
              className="space-y-3 border-t border-neutral-200 pt-4 dark:border-neutral-800"
            >
              <HelpSectionHeading id="set-up-slack-notifications">Set up Slack notifications</HelpSectionHeading>
              <ol
                className={cn("m-0 list-decimal space-y-2 pl-5", HELP_PAGE_LAYOUT.readingBody)}
                data-testid="help-slack-integration-setup-stepper"
              >
                {SLACK_INTEGRATION_HELP_SETUP_STEPS.map((step) => (
                  <li key={step}>{step}</li>
                ))}
              </ol>
            </section>

            <section
              aria-labelledby="how-slack-notifications-work"
              className="space-y-3 border-t border-neutral-200 pt-4 dark:border-neutral-800"
            >
              <HelpSectionHeading id="how-slack-notifications-work">{SLACK_INTEGRATION_HELP_TOPIC_LABEL}</HelpSectionHeading>
              <ol
                className={cn("m-0 list-decimal space-y-2 pl-5", HELP_PAGE_LAYOUT.readingBody)}
                data-testid="help-slack-integration-how-stepper"
              >
                {SLACK_INTEGRATION_HELP_HOW_TO_READ_STEPS.map((step) => (
                  <li key={step}>{step}</li>
                ))}
              </ol>
            </section>

            <SponsorSendPathHonestyPanel testIdPrefix="help-slack-integration" showSsoOptional={false} />
          </div>

          {buyerPolishedShell ? null : <HelpTopicTableOfContents headings={tocHeadings} enableScrollSpy />}
          </div>
        </section>

        {buyerPolishedShell ? <HelpSlackIntegrationSourcesOrientationStrip /> : null}
      </div>
    </article>
  );
}
