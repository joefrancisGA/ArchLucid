"use client";

import { cn } from "@/lib/utils";

import { Button } from "@/components/ui/button";
import {
  EnterpriseTable,
  EnterpriseTableBody,
  EnterpriseTableCell,
  EnterpriseTableHead,
  EnterpriseTableHeadRow,
  EnterpriseTableHeaderCell,
  EnterpriseTableRow,
} from "@/components/ui/enterprise-table";
import { StatusTag } from "@/components/ui/status-tag";
import { WhyDisabledCtaHint } from "@/components/usability/WhyDisabledCtaHint";
import {
  alertRoutingDeliveryAttemptsButtonLabelReaderRank,
  alertRoutingDeliveryAttemptsButtonTitleOperator,
  alertRoutingDeliveryAttemptsButtonTitleReader,
  alertRoutingToggleToDisabledReaderRank,
  alertRoutingToggleToEnabledReaderRank,
} from "@/lib/enterprise-controls-context-copy";
import { whyDisabledEnterpriseMutationControl } from "@/lib/why-disabled-cta";
import {
  channelDisplayLabel,
  formatAlertRoutingFiltersSummary,
  isWebhookChannelType,
} from "@/lib/alert-routing-form";
import { alertRoutingRowDeliveryStatus } from "@/lib/alert-routing-presentation";
import { parseAlertRoutingCriteriaFromMetadata } from "@/lib/alert-routing-criteria";
import { formatInstantForLocale } from "@/lib/locale-datetime";
import { OperatorApiProblem } from "@/components/operator/OperatorApiProblem";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import type { AlertRoutingDeliveryAttempt, AlertRoutingSubscription } from "@/types/alert-routing";

export type AlertRoutingDestinationListProps = {
  items: readonly AlertRoutingSubscription[];
  attemptsBySub: Record<string, AlertRoutingDeliveryAttempt[]>;
  attemptsLoadingSubId: string | null;
  attemptsErrorBySub: Record<string, ApiLoadFailureState>;
  attemptsLoadedSubIds: Record<string, true>;
  canMutateRouting: boolean;
  testingId: string | null;
  onAddDestination: () => void;
  onToggle: (id: string, isEnabled: boolean, subscriptionName: string, channelType: string) => void;
  onLoadAttempts: (id: string) => void;
  onTest: (id: string) => void;
};

export function AlertRoutingDestinationList({
  items,
  attemptsBySub,
  attemptsLoadingSubId,
  attemptsErrorBySub,
  attemptsLoadedSubIds,
  canMutateRouting,
  testingId,
  onAddDestination,
  onToggle,
  onLoadAttempts,
  onTest,
}: AlertRoutingDestinationListProps) {
  if (items.length === 0) {
    return null;
  }

  const mutationDisabledReason = canMutateRouting ? null : whyDisabledEnterpriseMutationControl();
  const mutationDisabledHintId = "alert-routing-list-mutate-disabled-hint";

  return (
    <div className="space-y-3" data-testid="alert-routing-destination-list">
      <WhyDisabledCtaHint
        id={mutationDisabledHintId}
        reason={mutationDisabledReason}
        testId="alert-routing-list-mutate-disabled-hint"
      />
      <EnterpriseTable ariaLabel="Notification destinations">
        <EnterpriseTableHead>
          <EnterpriseTableHeadRow>
            {["Name", "Channel", "Destination", "Threshold", "Filters", "Delivery", "Actions"].map((heading) => (
              <EnterpriseTableHeaderCell key={heading}>{heading}</EnterpriseTableHeaderCell>
            ))}
          </EnterpriseTableHeadRow>
        </EnterpriseTableHead>
        <EnterpriseTableBody>
          {items.map((item) => {
            const criteria = parseAlertRoutingCriteriaFromMetadata(item.metadataJson);
            const deliveryStatus = alertRoutingRowDeliveryStatus(item);
            const attempts = attemptsBySub[item.routingSubscriptionId] ?? [];
            const subscriptionId = item.routingSubscriptionId;
            const attemptsLoading = attemptsLoadingSubId === subscriptionId;
            const attemptsError = attemptsErrorBySub[subscriptionId];
            const attemptsLoaded = attemptsLoadedSubIds[subscriptionId] === true;

            return (
              <EnterpriseTableRow
                key={item.routingSubscriptionId}
                data-alert-routing-subscription-id={item.routingSubscriptionId}
              >
                <EnterpriseTableCell className={OPERATOR_TYPOGRAPHY.body}>{item.name}</EnterpriseTableCell>
                <EnterpriseTableCell className={OPERATOR_TYPOGRAPHY.body}>
                  {channelDisplayLabel(item.channelType)}
                </EnterpriseTableCell>
                <EnterpriseTableCell className={cn("max-w-xs break-all font-mono", OPERATOR_TYPOGRAPHY.badge)}>
                  {item.destination}
                </EnterpriseTableCell>
                <EnterpriseTableCell className={OPERATOR_TYPOGRAPHY.body}>{item.minimumSeverity}</EnterpriseTableCell>
                <EnterpriseTableCell className={cn("max-w-xs", OPERATOR_TYPOGRAPHY.helper)}>
                  {formatAlertRoutingFiltersSummary({
                    minimumSeverity: item.minimumSeverity,
                    severities: criteria.severities,
                    findingTypes: criteria.findingTypes,
                    tags: criteria.tags,
                  })}
                </EnterpriseTableCell>
                <EnterpriseTableCell>
                  <StatusTag
                    kind={deliveryStatus.kind}
                    label={deliveryStatus.label}
                    data-testid={`alert-routing-delivery-status-${item.routingSubscriptionId}`}
                  />
                  <div className={cn("mt-1", OPERATOR_TYPOGRAPHY.helper)}>
                    Last success:{" "}
                    {item.lastDeliveredUtc ? formatInstantForLocale(item.lastDeliveredUtc) : "Not yet"}
                  </div>
                </EnterpriseTableCell>
                <EnterpriseTableCell>
                  <div className="flex flex-wrap gap-2">
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      onClick={() => onLoadAttempts(item.routingSubscriptionId)}
                      aria-label={
                        canMutateRouting
                          ? alertRoutingDeliveryAttemptsButtonTitleOperator
                          : alertRoutingDeliveryAttemptsButtonTitleReader
                      }
                    >
                      {canMutateRouting ? "Delivery history" : alertRoutingDeliveryAttemptsButtonLabelReaderRank}
                    </Button>
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      onClick={() =>
                        onToggle(
                          item.routingSubscriptionId,
                          item.isEnabled === true,
                          item.name,
                          item.channelType,
                        )
                      }
                      disabled={!canMutateRouting}
                      aria-describedby={mutationDisabledReason === null ? undefined : mutationDisabledHintId}
                      data-testid={`alert-routing-toggle-${item.routingSubscriptionId}`}
                    >
                      {canMutateRouting
                        ? item.isEnabled
                          ? "Disable"
                          : "Enable"
                        : item.isEnabled
                          ? alertRoutingToggleToDisabledReaderRank
                          : alertRoutingToggleToEnabledReaderRank}
                    </Button>
                    {isWebhookChannelType(item.channelType) ? (
                      <Button
                        type="button"
                        variant="outline"
                        size="sm"
                        onClick={() => onTest(item.routingSubscriptionId)}
                        disabled={testingId !== null}
                        data-testid={`webhook-test-${item.routingSubscriptionId}`}
                      >
                        {testingId === item.routingSubscriptionId ? "Testing…" : "Test"}
                      </Button>
                    ) : null}
                  </div>
                  {attemptsLoading ? (
                    <p
                      role="status"
                      aria-busy="true"
                      className={cn("mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                      data-testid={`alert-routing-delivery-attempts-loading-${subscriptionId}`}
                    >
                      Loading delivery history…
                    </p>
                  ) : null}
                  {attemptsError !== undefined ? (
                    <div
                      role="alert"
                      className="mt-2"
                      data-testid={`alert-routing-delivery-attempts-error-${subscriptionId}`}
                    >
                      <OperatorApiProblem
                        problem={attemptsError.problem}
                        fallbackMessage={attemptsError.message}
                        correlationId={attemptsError.correlationId}
                      />
                    </div>
                  ) : null}
                  {attemptsLoaded && attempts.length === 0 ? (
                    <p
                      role="status"
                      className={cn("mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                      data-testid={`alert-routing-delivery-attempts-empty-${subscriptionId}`}
                    >
                      No delivery attempts recorded yet.
                    </p>
                  ) : null}
                  {attempts.length > 0 ? (
                    <ul
                      className={cn("mt-2 list-disc pl-4", OPERATOR_TYPOGRAPHY.helper)}
                      data-testid={`alert-routing-delivery-attempts-list-${subscriptionId}`}
                    >
                      {attempts.map((attempt) => (
                        <li key={attempt.alertDeliveryAttemptId}>
                          {attempt.status} — {new Date(attempt.attemptedUtc).toLocaleString()}
                          {attempt.errorMessage ? ` — ${attempt.errorMessage}` : null}
                        </li>
                      ))}
                    </ul>
                  ) : null}
                </EnterpriseTableCell>
              </EnterpriseTableRow>
            );
          })}
        </EnterpriseTableBody>
      </EnterpriseTable>
    </div>
  );
}
