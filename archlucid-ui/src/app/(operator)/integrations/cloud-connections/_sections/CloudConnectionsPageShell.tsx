"use client";

import Link from "next/link";
import { useSearchParams } from "next/navigation";

import { cn } from "@/lib/utils";

import { IntegrationConnectChecklist } from "@/components/integrations/IntegrationConnectChecklist";
import { OperatorPageContainer } from "@/components/operator/OperatorPageContainer";
import { PageHeading } from "@/components/PageHeading";
import { PageContextualHelpButton } from "@/components/usability/PageContextualHelpButton";
import { CloudConnectionsEvidenceOrientationStrip } from "@/components/evidence-orientation/registry/claim-and-sources-strips";
import {
  CLOUD_CONNECTIONS_OPTIONAL_NOTE,
  CLOUD_CONNECTIONS_PAGE_TITLE,
} from "@/lib/cloud-connections-copy";
import { CLOUD_CONNECTIONS_CLAIM_DISCIPLINE } from "@/lib/cloud-connections-evidence-copy";
import { CLOUD_CONNECTIONS_PATH } from "@/lib/integrations-nav-paths";
import { OPERATOR_LAYOUT, OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { isBuyerPolishedOperatorShellEnv } from "@/lib/demo-ui-env";
import { HELP_PAGE_LAYOUT } from "@/lib/help/help-page-layout";
import {
  formatSecureNowHomeSubscriptionScopeLine,
  resolveSecureNowCloudConnectionsSubscriptionScopeLabel,
  resolveSecureNowCollectionMissingDetail,
  SECURENOW_COLLECTION_READER_ROLE_LINE,
  shouldShowSecureNowCollectionMissingBlock,
} from "@/lib/product-line/securenow-collection-missing-reason";
import { SecureNowCollectionPrimaryBlockerLine } from "@/components/product-line/SecureNowCollectionPrimaryBlockerLine";
import { SecureNowCollectionSetupChecklist } from "@/components/product-line/SecureNowCollectionSetupChecklist";
import { SecureNowPilotWalkthroughBanner } from "@/components/product-line/SecureNowPilotWalkthroughBanner";
import { SecureNowReaderInventoryPostureHonestyAuto } from "@/components/product-line/SecureNowReaderInventoryPostureHonestyAuto";
import { SecureNowCuttingEdgeSubstrateAuto } from "@/components/product-line/SecureNowCuttingEdgeSubstrateAuto";
import { SecureNowAgentReadinessSubstrateAuto } from "@/components/product-line/SecureNowAgentReadinessSubstrateAuto";
import { SecureNowCloudConnectionsPartialCaptureStrip } from "@/components/product-line/SecureNowCloudConnectionsPartialCaptureStrip";
import { SecureNowCollectionSetupStatusSection } from "@/components/product-line/SecureNowCollectionSetupStatusSection";
import { isSecureNowCollectionSetupComplete } from "@/lib/product-line/format-securenow-collection-setup-progress";
import { SECURENOW_COLLECTION_SELF_SERVICE_CHECK_HREF } from "@/lib/product-line/securenow-self-service-home-copy";
import { CLOUD_CONNECTIONS_READER_PULL_HONESTY_LINE } from "@/lib/integrations/cloud-connections-reader-pull-honesty-copy";
import {
  CLOUD_CONNECTIONS_RETURN_PATH_HONESTY_LINE,
  formatCloudConnectionsReturnLinkLabel,
} from "@/lib/integrations/cloud-connections-return-path-honesty-copy";
import { resolveSecureNowReturnPathFromSearch } from "@/lib/product-line/securenow-second-capture-cloud-connections-return-path";

import { CloudConnectionsProviderList } from "./CloudConnectionsProviderList";
import {
  CLOUD_CONNECTIONS_PAGE_FIRST_VIEWPORT_TEST_ID,
  CLOUD_CONNECTIONS_PAGE_HEADER_CLAIM_DISCIPLINE_TEST_ID,
  CLOUD_CONNECTIONS_PAGE_PRIMARY_CONTENT_ID,
  CLOUD_CONNECTIONS_PAGE_SKIP_LINK_LABEL,
  CLOUD_CONNECTIONS_PAGE_SKIP_TARGET_ID,
  CLOUD_CONNECTIONS_START_HERE_CARD_TITLE,
  CLOUD_CONNECTIONS_START_HERE_LEAD,
  cloudConnectionsPageSubtitle,
} from "./cloud-connections-page-copy";
import type { CloudConnectionsPageViewModel } from "./use-cloud-connections-page";

const SECURENOW_FIRST_HOUR_HREF = "/administration/securenow-first-hour" as const;

export type CloudConnectionsPageShellProps = CloudConnectionsPageViewModel;

export function CloudConnectionsPageShell(props: CloudConnectionsPageShellProps) {
  const { showConnectionContent, cloudConnectSteps, cloudConnectEmphasizedStepId, productLine } = props;
  const searchParams = useSearchParams();
  const secureNowReturnPath = resolveSecureNowReturnPathFromSearch(searchParams);
  const buyerPolishedShell = isBuyerPolishedOperatorShellEnv();
  const collectionMissingInput = {
    hasConfiguredProvider: props.hasConfiguredProvider,
    azureSubscriptionIdsPresent: props.azureSubscriptionIdsPresent,
    hasSuccessfulPull: props.hasSuccessfulPull,
  };
  const showCollectionMissing =
    productLine === "security"
    && showConnectionContent
    && shouldShowSecureNowCollectionMissingBlock(collectionMissingInput);
  const collectionSetupComplete = isSecureNowCollectionSetupComplete(collectionMissingInput);
  const showCollectionReady =
    productLine === "security"
    && showConnectionContent
    && !showCollectionMissing
    && collectionSetupComplete;
  const showCollectionInProgress =
    productLine === "security"
    && showConnectionContent
    && !showCollectionMissing
    && !collectionSetupComplete;
  const collectionMissingDetail = resolveSecureNowCollectionMissingDetail(collectionMissingInput);
  const collectionMissingSubscriptionLabel = resolveSecureNowCloudConnectionsSubscriptionScopeLabel({
    azureSubscriptionIdsPresent: props.azureSubscriptionIdsPresent,
    azureSubscriptionSummary: props.azureSubscriptionScopeLabel,
  });

  const showSecureNowCollectionBlock =
    productLine === "security"
    && showConnectionContent
    && (showCollectionMissing || showCollectionInProgress || showCollectionReady);

  const checklist = showConnectionContent && !showSecureNowCollectionBlock ? (
    <IntegrationConnectChecklist
      title="Connect cloud inventory"
      steps={cloudConnectSteps}
      emphasizedStepId={cloudConnectEmphasizedStepId}
      testIdPrefix="cloud-connections"
    />
  ) : null;

  const collectionStatus = showCollectionMissing ? (
    <section
      className="rounded-md border border-neutral-200 bg-neutral-50/80 p-4 dark:border-neutral-700 dark:bg-neutral-900/40"
      aria-labelledby="cloud-connections-collection-status-heading"
      data-testid="securenow-collection-missing"
    >
      <h2 id="cloud-connections-collection-status-heading" className={cn("m-0", OPERATOR_TYPOGRAPHY.sectionTitle)}>
        Collection status: Missing
      </h2>
      <div className="mt-2">
        <SecureNowCollectionPrimaryBlockerLine input={collectionMissingInput} testIdPrefix="cloud-connections" />
      </div>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.body)} data-testid="cloud-connections-collection-missing-detail">
        {collectionMissingDetail}
      </p>
      <div className="mt-3">
        <SecureNowCollectionSetupChecklist
          input={collectionMissingInput}
          testIdPrefix="cloud-connections"
          titleHeadingLevel="helper"
        />
      </div>
      <p
        className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.helper)}
        data-testid="cloud-connections-collection-missing-subscription-scope"
      >
        {formatSecureNowHomeSubscriptionScopeLine(collectionMissingSubscriptionLabel)}
      </p>
      <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.helper)}>
        {SECURENOW_COLLECTION_READER_ROLE_LINE} SecureNow does not change Azure.
      </p>
      <p
        className={cn("m-0 mt-2 flex flex-wrap items-baseline gap-x-3 gap-y-1", OPERATOR_TYPOGRAPHY.helper)}
        data-testid="cloud-connections-collection-missing-recovery-links"
      >
        <Link
          href={SECURENOW_FIRST_HOUR_HREF}
          className={OPERATOR_LINK.inline}
          data-testid="cloud-connections-collection-missing-first-hour-link"
        >
          First hour
        </Link>
        <Link
          href={SECURENOW_COLLECTION_SELF_SERVICE_CHECK_HREF}
          className={OPERATOR_LINK.inline}
          data-testid="cloud-connections-collection-missing-collection-check-link"
        >
          Collection check
        </Link>
      </p>
    </section>
  ) : null;

  const collectionReady = showCollectionReady ? (
    <SecureNowCollectionSetupStatusSection
      testIdPrefix="cloud-connections"
      collectionInput={collectionMissingInput}
    />
  ) : null;

  const collectionInProgress = showCollectionInProgress ? (
    <SecureNowCollectionSetupStatusSection
      testIdPrefix="cloud-connections"
      collectionInput={collectionMissingInput}
    />
  ) : null;

  const orientationStrip = buyerPolishedShell ? (
    <div data-testid="cloud-connections-orientation-bottom">
      <CloudConnectionsEvidenceOrientationStrip />
    </div>
  ) : (
    <CloudConnectionsEvidenceOrientationStrip />
  );

  const providerList = <CloudConnectionsProviderList {...props} />;

  const returnPathStrip =
    secureNowReturnPath !== null ? (
      <div className="space-y-1" data-testid="cloud-connections-return-path">
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
          <Link className={OPERATOR_LINK.inline} href={secureNowReturnPath}>
            {formatCloudConnectionsReturnLinkLabel(secureNowReturnPath)}
          </Link>
        </p>
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>{CLOUD_CONNECTIONS_RETURN_PATH_HONESTY_LINE}</p>
      </div>
    ) : null;

  if (!buyerPolishedShell) {
    return (
      <OperatorPageContainer
        variant="workflow"
        className={cn("px-1 py-4 sm:px-0", OPERATOR_LAYOUT.sectionStack)}
        data-testid="cloud-connections-page"
      >
        <PageHeading
          navHref={CLOUD_CONNECTIONS_PATH}
          title={CLOUD_CONNECTIONS_PAGE_TITLE}
          variant="integration"
          actions={<PageContextualHelpButton />}
          description={
            <>
              <p className={cn("m-0 max-w-3xl text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                {cloudConnectionsPageSubtitle(false)}
              </p>
              <p className={cn("m-0 max-w-3xl text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                {CLOUD_CONNECTIONS_OPTIONAL_NOTE}
              </p>
            </>
          }
        />

        <SecureNowPilotWalkthroughBanner productLine={productLine} />
        <SecureNowReaderInventoryPostureHonestyAuto testId="cloud-connections-reader-inventory-posture" />
        <>
          <SecureNowCuttingEdgeSubstrateAuto testId="cloud-connections-cutting-edge-substrate" />
          <SecureNowAgentReadinessSubstrateAuto testId="cloud-connections-agent-readiness-substrate" />
        </>
        {returnPathStrip}
        {productLine === "security" && showCollectionReady ? <SecureNowCloudConnectionsPartialCaptureStrip /> : null}

        {collectionStatus}
        {collectionInProgress}
        {collectionReady}
        {checklist}
        <p
          className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="cloud-connections-reader-pull-honesty"
        >
          {CLOUD_CONNECTIONS_READER_PULL_HONESTY_LINE}
        </p>
        {orientationStrip}
        {providerList}
      </OperatorPageContainer>
    );
  }

  return (
    <OperatorPageContainer
      variant="workflow"
      className={cn("px-1 py-4 sm:px-0", OPERATOR_LAYOUT.sectionStack)}
      data-testid="cloud-connections-page"
    >
      <a
        href={`#${CLOUD_CONNECTIONS_PAGE_SKIP_TARGET_ID}`}
        className={HELP_PAGE_LAYOUT.technicalReferenceSkipLink}
      >
        {CLOUD_CONNECTIONS_PAGE_SKIP_LINK_LABEL}
      </a>

      <div
        id={CLOUD_CONNECTIONS_PAGE_PRIMARY_CONTENT_ID}
        data-testid={CLOUD_CONNECTIONS_PAGE_PRIMARY_CONTENT_ID}
        className={cn("scroll-mt-24", OPERATOR_LAYOUT.sectionStack)}
      >
        <PageHeading
          navHref={CLOUD_CONNECTIONS_PATH}
          title={CLOUD_CONNECTIONS_PAGE_TITLE}
          variant="integration"
          claimDiscipline={CLOUD_CONNECTIONS_CLAIM_DISCIPLINE}
          claimDisciplineTestId={CLOUD_CONNECTIONS_PAGE_HEADER_CLAIM_DISCIPLINE_TEST_ID}
          description={
            <p className={cn("m-0 max-w-3xl text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
              {cloudConnectionsPageSubtitle(true)}
            </p>
          }
        />

        <div
          id={CLOUD_CONNECTIONS_PAGE_SKIP_TARGET_ID}
          data-testid={CLOUD_CONNECTIONS_PAGE_FIRST_VIEWPORT_TEST_ID}
          className={cn(
            "scroll-mt-24 border-b border-neutral-200 pb-6 dark:border-neutral-800",
            OPERATOR_LAYOUT.sectionStack,
          )}
        >
          <section
            className="mb-4 space-y-3 rounded-md border border-neutral-200 bg-neutral-50/80 p-4 dark:border-neutral-700 dark:bg-neutral-900/40"
            data-testid="cloud-connections-action-panel"
            aria-labelledby="cloud-connections-action-panel-heading"
          >
            <h2
              id="cloud-connections-action-panel-heading"
              className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}
            >
              {CLOUD_CONNECTIONS_START_HERE_CARD_TITLE}
            </h2>
            <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>
              {CLOUD_CONNECTIONS_START_HERE_LEAD}
            </p>
          </section>

          <SecureNowPilotWalkthroughBanner productLine={productLine} />
          <>
          <SecureNowCuttingEdgeSubstrateAuto testId="cloud-connections-cutting-edge-substrate" />
          <SecureNowAgentReadinessSubstrateAuto testId="cloud-connections-agent-readiness-substrate" />
        </>
          {returnPathStrip}
          {productLine === "security" && showCollectionReady ? <SecureNowCloudConnectionsPartialCaptureStrip /> : null}

          {collectionStatus}
          {collectionInProgress}
          {collectionReady}
          {checklist}
          <p
            className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="cloud-connections-reader-pull-honesty"
          >
            {CLOUD_CONNECTIONS_READER_PULL_HONESTY_LINE}
          </p>
          {providerList}
        </div>

        {orientationStrip}
      </div>
    </OperatorPageContainer>
  );
}
