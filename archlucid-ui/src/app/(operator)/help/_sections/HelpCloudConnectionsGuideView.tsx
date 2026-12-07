"use client";

import Link from "next/link";

import { useProductLine } from "@/components/product-line/ProductLineProvider";

import { HelpCloudConnectionsClaimDisciplineCallout } from "@/app/(operator)/help/_sections/HelpCloudConnectionsClaimDisciplineCallout";
import { HelpCloudConnectionsFollowUpLinks } from "@/app/(operator)/help/_sections/HelpCloudConnectionsFollowUpLinks";
import { HelpCloudConnectionsHeaderActions } from "@/app/(operator)/help/_sections/HelpCloudConnectionsHeaderActions";
import { HelpCloudConnectionsProviderScopeSection } from "@/app/(operator)/help/_sections/HelpCloudConnectionsProviderScopeSection";
import { HelpCloudConnectionsUploadRequirementsSection } from "@/app/(operator)/help/_sections/HelpCloudConnectionsUploadRequirementsSection";
import { HelpCloudConnectionsSourcesOrientationStrip } from "@/app/(operator)/help/_sections/HelpCloudConnectionsSourcesOrientationStrip";
import { HelpTopicHashScroll } from "@/app/(operator)/help/HelpTopicHashScroll";
import { CloudConnectionsHelpClaimDisciplineStrip } from "@/components/help/CloudConnectionsHelpClaimDisciplineStrip";
import { SponsorSendPathHonestyPanel } from "@/components/help/SponsorSendPathHonestyPanel";
import { HelpTopicGuidePageHeader } from "@/components/help/HelpTopicGuidePageHeader";
import { HelpTopicRegistryProvenanceLine } from "@/components/help/HelpTopicRegistryProvenanceLine";
import { HelpTopicTableOfContents } from "@/components/help/HelpTopicTableOfContents";
import { MarketingAccessibilityMarkdownFragment } from "@/components/marketing/MarketingAccessibilityMarkdownFragment";
import { Button } from "@/components/ui/button";
import { isBuyerPolishedOperatorShellEnv } from "@/lib/demo-ui-env";
import type { HelpMarkdownHeading } from "@/lib/help/help-markdown-headings";
import { extractMarkdownSectionsByAnchor } from "@/lib/help/help-markdown-sections";
import { HELP_PAGE_LAYOUT, HELP_PAGE_MIN_TOC_HEADINGS, resolveHelpPageContentGridClass } from "@/lib/help/help-page-layout";
import type { ProductLineId } from "@/lib/product-line/product-line-id";
import type { ProductDocumentationEntry } from "@/lib/product-documentation-registry";
import { cn } from "@/lib/utils";
import { operatorPageContainerClass } from "@/components/operator/OperatorPageContainer";

import {
  CLOUD_CONNECTIONS_HELP_ACTION_PANEL_ID,
  CLOUD_CONNECTIONS_HELP_ACTION_PANEL_INTRO,
  CLOUD_CONNECTIONS_HELP_ACTION_PANEL_TITLE,
  CLOUD_CONNECTIONS_HELP_CHOOSE_PLATFORM_TITLE,
  CLOUD_CONNECTIONS_HELP_ORIENTATION_ID,
  CLOUD_CONNECTIONS_HELP_ORIENTATION_TITLE,
  CLOUD_CONNECTIONS_HELP_PAGE_TITLE,
  CLOUD_CONNECTIONS_HELP_PATH,
  CLOUD_CONNECTIONS_HELP_RELATED_TOPICS_HEADING,
  cloudConnectionsHelpClaimDiscipline,
  cloudConnectionsHelpPageIntro,
  cloudConnectionsHelpPageSubtitle,
  cloudConnectionsHelpPrimaryCta,
  cloudConnectionsHelpStartHereCardTitle,
} from "@/lib/cloud-connections-help-guide-content";
import {
  CLOUD_CONNECTIONS_HELP_FIRST_VIEWPORT_TEST_ID,
  CLOUD_CONNECTIONS_HELP_HEADER_CLAIM_DISCIPLINE_TEST_ID,
  CLOUD_CONNECTIONS_HELP_PRIMARY_CONTENT_ID,
  CLOUD_CONNECTIONS_HELP_SKIP_LINK_LABEL,
  CLOUD_CONNECTIONS_HELP_SKIP_TARGET_ID,
} from "@/lib/cloud-connections-help-page-copy";
import {
  OPERATOR_LAYOUT,
  OPERATOR_SHELL_SCROLL_OFFSET_CLASS,
  OPERATOR_TYPOGRAPHY,
} from "@/lib/design-tokens";

const CLOUD_CONNECTIONS_HELP_TOC_HEADINGS: readonly HelpMarkdownHeading[] = [
  { id: CLOUD_CONNECTIONS_HELP_ORIENTATION_ID, title: CLOUD_CONNECTIONS_HELP_ORIENTATION_TITLE, level: 2 },
  { id: "choose-your-cloud-platform", title: CLOUD_CONNECTIONS_HELP_CHOOSE_PLATFORM_TITLE, level: 2 },
  { id: "upload-requirements", title: "Inventory ZIP upload requirements", level: 2 },
  { id: CLOUD_CONNECTIONS_HELP_ACTION_PANEL_ID, title: CLOUD_CONNECTIONS_HELP_ACTION_PANEL_TITLE, level: 2 },
  { id: "related-topics", title: CLOUD_CONNECTIONS_HELP_RELATED_TOPICS_HEADING, level: 2 },
];

type HelpCloudConnectionsGuideViewProps = {
  readonly entry: ProductDocumentationEntry;
  readonly markdown: string;
};

function CloudConnectionsStartHereActionPanel(props: { readonly productLineId: ProductLineId }): React.ReactElement {
  const primaryCta = cloudConnectionsHelpPrimaryCta(props.productLineId);

  return (
    <section
      className="space-y-3 rounded-md border border-neutral-200 bg-neutral-50/80 p-4 dark:border-neutral-700 dark:bg-neutral-900/40"
      data-testid="help-cloud-connections-start-here-panel"
      aria-labelledby="help-cloud-connections-start-here-heading"
    >
      <h2
        id="help-cloud-connections-start-here-heading"
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}
      >
        {cloudConnectionsHelpStartHereCardTitle(props.productLineId)}
      </h2>
      <Button asChild size="sm" variant="primary" data-testid="help-cloud-connections-start-here-primary-cta">
        <Link href={primaryCta.href}>{primaryCta.label}</Link>
      </Button>
      <p
        className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
        data-testid="help-cloud-connections-start-here-helper"
      >
        {cloudConnectionsHelpPageIntro(props.productLineId)}
      </p>
    </section>
  );
}

function CloudConnectionsWhereToGoNextPanel(): React.ReactElement {
  return (
    <section
      id={CLOUD_CONNECTIONS_HELP_ACTION_PANEL_ID}
      className={cn(
        "space-y-3 rounded-md border border-neutral-200 bg-neutral-50/80 p-4 dark:border-neutral-700 dark:bg-neutral-900/40",
        OPERATOR_SHELL_SCROLL_OFFSET_CLASS,
        "scroll-mt-24",
      )}
      aria-labelledby="help-cloud-connections-action-panel-heading"
      data-testid="help-cloud-connections-action-panel"
    >
      <h2
        id="help-cloud-connections-action-panel-heading"
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}
      >
        {CLOUD_CONNECTIONS_HELP_ACTION_PANEL_TITLE}
      </h2>
      <p className={cn("m-0 max-w-3xl text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
        {CLOUD_CONNECTIONS_HELP_ACTION_PANEL_INTRO}
      </p>
      <HelpCloudConnectionsFollowUpLinks />
    </section>
  );
}

/** Buyer-safe cloud connections orientation for `/help/cloud-connections` (HCE). */
export function HelpCloudConnectionsGuideView(
  props: HelpCloudConnectionsGuideViewProps,
): React.ReactElement {
  const { entry, markdown } = props;
  const { productLine: productLineId } = useProductLine();
  const buyerPolishedShell = isBuyerPolishedOperatorShellEnv();
  const sourceDocPath = entry.sourcePaths[0] ?? "";
  // Related topics only — React owns intro/tiers/next-actions (avoids duplicate doc intro).
  const markdownBody = extractMarkdownSectionsByAnchor(markdown, ["related-topics"], false);
  const contentGridClass = resolveHelpPageContentGridClass(CLOUD_CONNECTIONS_HELP_TOC_HEADINGS.length);
  const showSectionNav = CLOUD_CONNECTIONS_HELP_TOC_HEADINGS.length >= HELP_PAGE_MIN_TOC_HEADINGS;

  return (
    <article
      className={cn(operatorPageContainerClass("workflow"), OPERATOR_LAYOUT.majorSectionGap)}
      data-testid="help-cloud-connections-guide"
    >
      {buyerPolishedShell ? (
        <a href={`#${CLOUD_CONNECTIONS_HELP_SKIP_TARGET_ID}`} className={HELP_PAGE_LAYOUT.technicalReferenceSkipLink}>
          {CLOUD_CONNECTIONS_HELP_SKIP_LINK_LABEL}
        </a>
      ) : null}

      <HelpTopicHashScroll />

      <div
        id={buyerPolishedShell ? CLOUD_CONNECTIONS_HELP_PRIMARY_CONTENT_ID : undefined}
        data-testid={buyerPolishedShell ? CLOUD_CONNECTIONS_HELP_PRIMARY_CONTENT_ID : undefined}
        className={cn(buyerPolishedShell && "scroll-mt-24 space-y-6", buyerPolishedShell && OPERATOR_LAYOUT.sectionStack)}
      >
        <HelpTopicGuidePageHeader
          title={CLOUD_CONNECTIONS_HELP_PAGE_TITLE}
          titleTestId="help-cloud-connections-page-title"
          subtitle={cloudConnectionsHelpPageSubtitle(productLineId)}
          navHref={CLOUD_CONNECTIONS_HELP_PATH}
          headingLevel="h1"
          claimDiscipline={buyerPolishedShell ? cloudConnectionsHelpClaimDiscipline(productLineId) : undefined}
          claimDisciplineTestId={
            buyerPolishedShell ? CLOUD_CONNECTIONS_HELP_HEADER_CLAIM_DISCIPLINE_TEST_ID : undefined
          }
          metadata={<HelpTopicRegistryProvenanceLine entry={entry} />}
          actions={<HelpCloudConnectionsHeaderActions entry={entry} />}
        />

        {buyerPolishedShell ? null : <CloudConnectionsHelpClaimDisciplineStrip />}

        {buyerPolishedShell ? (
          <div
            id={CLOUD_CONNECTIONS_HELP_SKIP_TARGET_ID}
            data-testid={CLOUD_CONNECTIONS_HELP_FIRST_VIEWPORT_TEST_ID}
            className={cn(
              "scroll-mt-24 border-b border-neutral-200 pb-6 dark:border-neutral-800",
              OPERATOR_LAYOUT.sectionStack,
            )}
          >
            <CloudConnectionsStartHereActionPanel productLineId={productLineId} />
          </div>
        ) : null}

        {buyerPolishedShell ? null : (
          <p
            className={cn("m-0 max-w-3xl text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}
            data-testid="help-cloud-connections-intro"
          >
            {cloudConnectionsHelpPageIntro(productLineId)}
          </p>
        )}

        <SponsorSendPathHonestyPanel testIdPrefix="help-cloud-connections" showSsoOptional={false} />

        <div className={contentGridClass}>
          <div className={cn(HELP_PAGE_LAYOUT.contentColumn, "space-y-6")}>
            {buyerPolishedShell ? null : <HelpCloudConnectionsClaimDisciplineCallout />}

            <HelpCloudConnectionsProviderScopeSection />
            <HelpCloudConnectionsUploadRequirementsSection />

            {buyerPolishedShell ? null : <CloudConnectionsWhereToGoNextPanel />}

            <div data-testid="help-cloud-connections-content">
              <MarketingAccessibilityMarkdownFragment
                markdownBody={markdownBody}
                tableCaption={`${entry.title} reference table`}
                presentation="help"
                sourceDocPath={sourceDocPath}
                helpTopicSlug={entry.slug}
              />
            </div>
          </div>

          {buyerPolishedShell || !showSectionNav ? null : (
            <HelpTopicTableOfContents headings={CLOUD_CONNECTIONS_HELP_TOC_HEADINGS} enableScrollSpy />
          )}
        </div>

        {buyerPolishedShell ? <HelpCloudConnectionsSourcesOrientationStrip /> : null}
      </div>
    </article>
  );
}
