"use client";

import { ConfirmationDialog } from "@/components/ConfirmationDialog";
import { OperatorPageContainer } from "@/components/operator/OperatorPageContainer";
import { PageHeading } from "@/components/PageHeading";
import { DemoWorkspaceCapabilityUnavailablePanel } from "@/components/DemoWorkspaceCapabilityUnavailablePanel";
import { OperatorApiProblem } from "@/components/operator/OperatorApiProblem";
import { OperatorSuccessCallout } from "@/components/operator/OperatorSuccessCallout";
import { OperatorLoadingNotice } from "@/components/operator/OperatorShellMessage";
import { StatusTag } from "@/components/ui/status-tag";
import { DigestsTeamsSlackVocabularyRail } from "@/components/DigestsTeamsSlackVocabularyRail";
import { TeamsIntegrationEvidenceOrientationStrip } from "@/components/evidence-orientation/registry/claim-and-sources-strips";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { PageContextualHelpButton } from "@/components/usability/PageContextualHelpButton";
import { WhyDisabledCtaHint } from "@/components/usability/WhyDisabledCtaHint";
import { useLocalizedProductCopy } from "@/hooks/use-localized-product-copy";
import { DESIGN_TOKENS, OPERATOR_LAYOUT, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { isShowSystemAdministrationNavEnabled } from "@/lib/features";
import { whyDisabledEnterpriseMutationControl } from "@/lib/why-disabled-cta";
import { INTEGRATIONS_TEAMS_PATH } from "@/lib/integrations-nav-paths";
import { resolveTeamsConnectCtaPresentation } from "@/lib/teams-integration-connect-cta";
import {
  TEAMS_INTEGRATION_CONNECT_SECTION_LEAD,
  TEAMS_INTEGRATION_CONNECT_SECTION_TITLE,
  TEAMS_INTEGRATION_DEMO_CAPABILITY_DESCRIPTION,
  TEAMS_INTEGRATION_DESTINATION_NAME_HELPER,
  TEAMS_INTEGRATION_DRAFT_NOT_SAVED_HELPER,
  TEAMS_INTEGRATION_PAGE_SUBTITLE,
  TEAMS_INTEGRATION_PAGE_TITLE,
  TEAMS_INTEGRATION_REMOVE_CONFIRM,
  TEAMS_INTEGRATION_SAVE_DISABLED_HELPER,
  TEAMS_INTEGRATION_SECRET_HELPER,
  TEAMS_INTEGRATION_SECRET_NAME_LABEL,
  TEAMS_INTEGRATION_NOT_CONFIGURED_NEXT_STEP,
  TEAMS_INTEGRATION_SECURITY_NOTE,
  TEAMS_INTEGRATION_TEST_DISABLED_HELPER,
  teamsIntegrationConnectionStatusLabel,
  teamsIntegrationConnectionStatusTagKind,
} from "@/lib/teams-integration-page-copy";
import { cn } from "@/lib/utils";

import { TeamsConnectionSummary } from "./TeamsConnectionSummary";
import { TeamsIntegrationAside } from "./TeamsIntegrationAside";
import { TeamsNotificationsSelector } from "./TeamsNotificationsSelector";
import type { TeamsNotificationsIntegrationPageViewModel } from "./teams-notifications-integration-view-model";

type Props = {
  readonly model: TeamsNotificationsIntegrationPageViewModel;
};

const TEAMS_CONNECT_CONTENT_MEASURE = "max-w-xl" as const;

export function TeamsNotificationsIntegrationPageView(props: Props): React.ReactElement {
  const m = props.model;
  const { localize } = useLocalizedProductCopy();
  const showOperatorNotes = isShowSystemAdministrationNavEnabled();

  if (m.isDemo) {
    return (
      <DemoWorkspaceCapabilityUnavailablePanel
        capability={localize("Microsoft Teams integration")}
        description={localize(TEAMS_INTEGRATION_DEMO_CAPABILITY_DESCRIPTION)}
      />
    );
  }

  const destinationName =
    m.label.trim().length > 0 ? m.label.trim() : m.secretName.trim().length > 0 ? m.secretName.trim() : "Teams channel";

  const validationMessage =
    m.secretValidation !== null && m.secretValidation.outcome !== "invalid-name"
      ? m.secretValidation.message
      : null;
  const validationKind = m.secretValidation === null ? null : m.secretValidation.outcome === "valid" ? "success" : "error";
  const secretValidated = m.secretValidation?.outcome === "valid";
  const testSucceeded = m.testKind === "success";
  const isConfigured = m.conn?.isConfigured === true;
  const cta = resolveTeamsConnectCtaPresentation({
    isConfigured,
    secretValidated,
    testSucceeded,
    canMutate: m.canMutate,
    saving: m.saving,
    secretNameEmpty: m.secretName.trim().length === 0,
    canSendTest: m.canSendTest,
  });
  const teamsMutateHintId = "teams-integration-mutate-disabled-hint";
  const teamsMutateReason = m.canMutate ? null : whyDisabledEnterpriseMutationControl();
  const kvSecretDescribedByIds = ["kv-secret-helper", "kv-secret-security"];
  if (m.secretValidation !== null && m.secretValidation.outcome === "invalid-name") {
    kvSecretDescribedByIds.push("kv-secret-error");
  }
  const kvSecretDescribedBy = kvSecretDescribedByIds.join(" ");

  return (
    <OperatorPageContainer
      variant="workflow"
      className={cn("px-4 py-4 sm:px-6 lg:px-8", OPERATOR_LAYOUT.majorSectionGap)}
      data-testid="integrations-teams-page"
    >
      <PageHeading
        navHref={INTEGRATIONS_TEAMS_PATH}
        title={localize(TEAMS_INTEGRATION_PAGE_TITLE)}
        variant="integration"
        bordered
        actions={<PageContextualHelpButton />}
        description={
          <>
            <p className={cn("m-0 leading-relaxed", OPERATOR_TYPOGRAPHY.body)}>
              {localize(TEAMS_INTEGRATION_PAGE_SUBTITLE)}
            </p>
            <div className="space-y-2" data-testid="teams-connection-status">
              {m.loading ? (
                <p className={cn("m-0 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>
                  Loading connection status…
                </p>
              ) : (
                <StatusTag
                  kind={teamsIntegrationConnectionStatusTagKind(m.connectionStatus)}
                  label={teamsIntegrationConnectionStatusLabel(m.connectionStatus)}
                />
              )}
              {!m.loading && m.connectionStatus === "not-configured" ? (
                <p
                  className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                  data-testid="teams-not-configured-next-step"
                >
                  {localize(TEAMS_INTEGRATION_NOT_CONFIGURED_NEXT_STEP)}
                </p>
              ) : null}
            </div>
          </>
        }
      />
      <DigestsTeamsSlackVocabularyRail currentSurfaceId="teams" />
      <TeamsIntegrationEvidenceOrientationStrip />
      {m.failure !== null ? (
        <div role="alert">
          <OperatorApiProblem
            problem={m.failure.problem}
            fallbackMessage={m.failure.message}
            correlationId={m.failure.correlationId}
          />
        </div>
      ) : null}

      {m.mutationSuccessMessage !== null ? (
        <OperatorSuccessCallout
          message={m.mutationSuccessMessage}
          testId="teams-integration-mutation-success-callout"
          onDismiss={() => m.setMutationSuccessMessage(null)}
        />
      ) : null}

      {m.loading && m.conn === null ? (
        <OperatorLoadingNotice>Loading Teams configuration…</OperatorLoadingNotice>
      ) : (
        <div
          className={cn(
            "min-w-0",
            OPERATOR_LAYOUT.sectionStack,
            TEAMS_CONNECT_CONTENT_MEASURE,
            !m.canMutate && "opacity-95",
          )}
          data-operator-side-rail-kind="none"
        >
            {m.conn?.isConfigured === true ? (
              <TeamsConnectionSummary
                conn={m.conn}
                destinationName={destinationName}
                status={m.connectionStatus}
                lastTestMessage={m.lastTestMessage === null ? null : localize(m.lastTestMessage)}
              />
            ) : null}

            <section aria-labelledby="teams-connect-heading" className="space-y-5">
              <div>
                <h2 id="teams-connect-heading" className={OPERATOR_TYPOGRAPHY.sectionTitle}>
                  {TEAMS_INTEGRATION_CONNECT_SECTION_TITLE}
                </h2>
                <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                  {TEAMS_INTEGRATION_CONNECT_SECTION_LEAD}
                </p>
                {m.conn?.isConfigured !== true ? (
                  <p
                    className={cn(
                      "m-0 mt-2",
                      DESIGN_TOKENS.callout.warn,
                      OPERATOR_TYPOGRAPHY.helper,
                    )}
                    role="status"
                    data-testid="teams-draft-not-saved"
                  >
                    {TEAMS_INTEGRATION_DRAFT_NOT_SAVED_HELPER}
                  </p>
                ) : null}
              </div>

              <div className="grid gap-5">
                <div>
                  <Label htmlFor="kv-secret">{TEAMS_INTEGRATION_SECRET_NAME_LABEL}</Label>
                  <Input
                    id="kv-secret"
                    name="keyVaultSecretName"
                    value={m.secretName}
                    onChange={(event) => m.setSecretName(event.target.value)}
                    disabled={!m.canMutate || m.saving}
                    autoComplete="off"
                    placeholder="teams-governance-alerts-prod"
                    className="placeholder:text-al-text-placeholder"
                    aria-describedby={kvSecretDescribedBy}
                  />
                  <p id="kv-secret-helper" className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                    {TEAMS_INTEGRATION_SECRET_HELPER}
                  </p>
                  <p
                    id="kv-secret-security"
                    className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                    data-testid="teams-secret-security-note"
                  >
                    {TEAMS_INTEGRATION_SECURITY_NOTE}
                  </p>
                  {m.secretValidation !== null && m.secretValidation.outcome === "invalid-name" ? (
                    <p
                      id="kv-secret-error"
                      role="alert"
                      className={cn("m-0 mt-1 text-red-700 dark:text-red-300", OPERATOR_TYPOGRAPHY.body)}
                    >
                      {m.secretValidation.message}
                    </p>
                  ) : null}
                </div>

                <div>
                  <Label htmlFor="teams-destination-name">Destination name (optional)</Label>
                  <Input
                    id="teams-destination-name"
                    name="label"
                    value={m.label}
                    onChange={(event) => m.setLabel(event.target.value)}
                    disabled={!m.canMutate || m.saving}
                    autoComplete="off"
                    placeholder="Architecture governance"
                    className="placeholder:text-al-text-placeholder"
                    aria-describedby="teams-destination-name-helper"
                  />
                  <p
                    id="teams-destination-name-helper"
                    className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                  >
                    {TEAMS_INTEGRATION_DESTINATION_NAME_HELPER}
                  </p>
                </div>

                <TeamsNotificationsSelector
                  enabledTriggers={m.enabledTriggers}
                  canMutate={m.canMutate}
                  saving={m.saving}
                  showValidationError={m.showTriggerValidationError}
                  onToggle={m.toggleTrigger}
                  onSelectRecommended={m.onSelectRecommended}
                  onSelectAll={m.onSelectAll}
                  onClearAll={m.onClearAll}
                />
              </div>

              <div className={cn("flex flex-col", OPERATOR_LAYOUT.controlClusterGap)}>
                <div className={cn("flex flex-wrap", OPERATOR_LAYOUT.inlineGap)}>
                  <Button
                    type="button"
                    variant={cta.validateVariant}
                    disabled={!m.canMutate || m.saving || m.validating || m.secretName.trim().length === 0}
                    aria-describedby={teamsMutateReason !== null ? teamsMutateHintId : undefined}
                    data-testid="teams-validate-button"
                    onClick={() => void m.onValidateSecret()}
                  >
                    {m.validating ? "Validating…" : "Validate secret"}
                  </Button>
                  <Button
                    type="button"
                    variant={cta.testVariant}
                    disabled={!m.canMutate || m.saving || m.testing || !m.canSendTest}
                    data-testid="teams-test-button"
                    onClick={() => void m.onSendTest()}
                  >
                    {m.testing ? "Sending test…" : "Send test notification"}
                  </Button>
                  <Button
                    type="button"
                    variant={cta.saveVariant}
                    disabled={cta.saveDisabled}
                    aria-describedby={teamsMutateReason !== null ? teamsMutateHintId : undefined}
                    data-testid="teams-save-button"
                    onClick={() => void m.onSave()}
                  >
                    {isConfigured ? "Save changes" : "Save Teams connection"}
                  </Button>
                  {isConfigured ? (
                    <Button
                      type="button"
                      variant="outline"
                      disabled={!m.canMutate || m.saving}
                      data-testid="teams-remove-connection"
                      onClick={() => {
                        m.requestRemove();
                      }}
                    >
                      Remove connection
                    </Button>
                  ) : null}
                </div>
                <WhyDisabledCtaHint
                  id={teamsMutateHintId}
                  reason={teamsMutateReason}
                  testId={teamsMutateHintId}
                />
                {cta.showTestDisabledHelper ? (
                  <p
                    className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                    data-testid="teams-test-disabled-helper"
                  >
                    {TEAMS_INTEGRATION_TEST_DISABLED_HELPER}
                  </p>
                ) : null}
                {cta.showSaveDisabledHelper ? (
                  <p
                    className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                    data-testid="teams-save-disabled-helper"
                  >
                    {TEAMS_INTEGRATION_SAVE_DISABLED_HELPER}
                  </p>
                ) : null}
              </div>

              {validationMessage !== null ? (
                <p
                  role={validationKind === "error" ? "alert" : "status"}
                  className={cn(
                    "m-0 rounded-md border px-3 py-2",
                    OPERATOR_TYPOGRAPHY.helper,
                    validationKind === "error"
                      ? "border-red-200 text-red-800 dark:border-red-900 dark:text-red-200"
                      : "border-neutral-200 text-al-text-primary dark:border-neutral-700 dark:text-neutral-100",
                  )}
                  data-testid="teams-secret-validation-feedback"
                >
                  {validationMessage}
                </p>
              ) : null}

              {m.testMessage !== null && m.testKind !== null ? (
                <p
                  role={m.testKind === "error" ? "alert" : "status"}
                  className={cn(
                    "m-0",
                    OPERATOR_TYPOGRAPHY.body,
                    m.testKind === "error" ? "text-red-700 dark:text-red-300" : "text-al-text-secondary dark:text-neutral-200",
                  )}
                  data-testid="teams-form-test-feedback"
                >
                  {localize(m.testMessage)}
                </p>
              ) : null}
            </section>

            <TeamsIntegrationAside
              secretNameConfigured={m.secretName.trim().length > 0}
              testSucceeded={testSucceeded}
              showOperatorNotes={showOperatorNotes}
            />
        </div>
      )}

      {!m.canMutate ? (
        <p className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
          Your role can view this page. Saving, validating, testing, and removing a connection require elevated
          permissions.
        </p>
      ) : null}

      <ConfirmationDialog
        open={m.pendingRemoveConfirm}
        onOpenChange={(open) => {
          if (!open) {
            m.cancelRemove();
          }
        }}
        title={localize("Remove Microsoft Teams connection?")}
        description={localize(TEAMS_INTEGRATION_REMOVE_CONFIRM)}
        confirmLabel="Remove connection"
        variant="destructive"
        busy={m.saving}
        onConfirm={() => {
          void m.confirmRemove();
        }}
      />
    </OperatorPageContainer>
  );
}
