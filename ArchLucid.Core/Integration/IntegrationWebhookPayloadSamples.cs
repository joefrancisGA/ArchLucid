using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.User;
using ArchLucid.Core.Billing;
using ArchLucid.Core.Configuration;

namespace ArchLucid.Core.Integration;

/// <summary>Synthetic integration-event payloads for operator webhook simulation and bridge testing.</summary>
public static class IntegrationWebhookPayloadSamples
{
    private const string SyntheticManifestHash =
        "ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789";
    private static readonly HashSet<string> KnownEventTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        IntegrationEventTypes.AuthorityRunCompletedV1,
        IntegrationEventTypes.AuthorityRunFailedV1,
        IntegrationEventTypes.AuthorityRunQualityGateRejectedV1,
        IntegrationEventTypes.FindingsHighSeverityCapturedV1,
        IntegrationEventTypes.FindingVerificationCompletedV1,
        IntegrationEventTypes.DataConsistencyCheckCompletedV1,
        IntegrationEventTypes.ManifestFinalizedV1,
        IntegrationEventTypes.GovernanceApprovalSubmittedV1,
        IntegrationEventTypes.GovernanceApprovalApprovedV1,
        IntegrationEventTypes.GovernanceApprovalRejectedV1,
        IntegrationEventTypes.GovernancePromotionActivatedV1,
        IntegrationEventTypes.GovernancePolicyPackPublishedV1,
        IntegrationEventTypes.AlertFiredV1,
        IntegrationEventTypes.AlertAcknowledgedV1,
        IntegrationEventTypes.AlertResolvedV1,
        IntegrationEventTypes.AdvisoryScanCompletedV1,
        IntegrationEventTypes.ComplianceDriftEscalatedV1,
        IntegrationEventTypes.SeatReservationReleasedV1,
        IntegrationEventTypes.TrialLifecycleEmailV1,
        IntegrationEventTypes.BillingMarketplaceWebhookReceivedV1,
    };

    public static string ResolveEventType(string eventTypeAlias)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventTypeAlias);

        string normalized = eventTypeAlias.Trim();
        string canonicalLegacy = IntegrationEventTypes.MapToCanonical(normalized);

        return normalized switch
        {
            "RunCommitted" or "ManifestFinalized" or "manifest-finalized" =>
                IntegrationEventTypes.ManifestFinalizedV1,
            "RunCompleted" or "AuthorityRunCompleted" or "authority-run-completed" =>
                IntegrationEventTypes.AuthorityRunCompletedV1,
            "AuthorityRunFailed" or "authority-run-failed" =>
                IntegrationEventTypes.AuthorityRunFailedV1,
            "AuthorityRunQualityGateRejected" or "authority-run-quality-gate-rejected" =>
                IntegrationEventTypes.AuthorityRunQualityGateRejectedV1,
            "FindingsHighSeverityCaptured" or "findings-high-severity-captured" =>
                IntegrationEventTypes.FindingsHighSeverityCapturedV1,
            "FindingVerificationCompleted" or "finding-verification-completed" =>
                IntegrationEventTypes.FindingVerificationCompletedV1,
            "GovernanceApprovalSubmitted" or "governance-approval-submitted" =>
                IntegrationEventTypes.GovernanceApprovalSubmittedV1,
            "GovernanceApprovalApproved" or "governance-approval-approved" =>
                IntegrationEventTypes.GovernanceApprovalApprovedV1,
            "GovernanceApprovalRejected" or "governance-approval-rejected" =>
                IntegrationEventTypes.GovernanceApprovalRejectedV1,
            "GovernancePromotionActivated" or "governance-promotion-activated" =>
                IntegrationEventTypes.GovernancePromotionActivatedV1,
            "GovernancePolicyPackPublished" or "governance-policy-pack-published" =>
                IntegrationEventTypes.GovernancePolicyPackPublishedV1,
            "AlertFired" or "alert-fired" => IntegrationEventTypes.AlertFiredV1,
            "AlertAcknowledged" or "alert-acknowledged" => IntegrationEventTypes.AlertAcknowledgedV1,
            "AlertResolved" or "alert-resolved" => IntegrationEventTypes.AlertResolvedV1,
            "AdvisoryScanCompleted" or "advisory-scan-completed" =>
                IntegrationEventTypes.AdvisoryScanCompletedV1,
            "ComplianceDriftEscalated" or "compliance-drift-escalated" =>
                IntegrationEventTypes.ComplianceDriftEscalatedV1,
            "DataConsistencyCheckCompleted" or "data-consistency-check-completed" =>
                IntegrationEventTypes.DataConsistencyCheckCompletedV1,
            _ when TryResolveKnownEventType(normalized, out string knownCanonical) => knownCanonical,
            _ when TryResolveKnownEventType(canonicalLegacy, out string legacyCanonical) => legacyCanonical,
            _ => throw new ArgumentException(
                $"Unknown event type alias '{eventTypeAlias}'. "
                + "Try RunCommitted, RunCompleted, ManifestFinalized, or a com.archlucid.* (legacy vendor alias supported) constant.",
                nameof(eventTypeAlias))
        };
    }

    private static bool TryResolveKnownEventType(string candidate, out string canonical)
    {
        foreach (string known in KnownEventTypes)
        {
            if (string.Equals(known, candidate, StringComparison.OrdinalIgnoreCase))
            {
                canonical = known;

                return true;
            }
        }

        canonical = string.Empty;

        return false;
    }

    public static byte[] CreatePayloadUtf8(string resolvedEventType)
    {
        object payload = CreatePayload(resolvedEventType);

        return JsonSerializer.SerializeToUtf8Bytes(payload, IntegrationEventJson.Options);
    }

    public static object CreatePayload(string resolvedEventType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resolvedEventType);

        return resolvedEventType switch
        {
            IntegrationEventTypes.AuthorityRunCompletedV1 => CreateAuthorityRunCompleted(),
            IntegrationEventTypes.AuthorityRunFailedV1 => CreateAuthorityRunFailed(),
            IntegrationEventTypes.AuthorityRunQualityGateRejectedV1 => CreateAuthorityRunQualityGateRejected(),
            IntegrationEventTypes.FindingsHighSeverityCapturedV1 => CreateFindingsHighSeverityCaptured(),
            IntegrationEventTypes.FindingVerificationCompletedV1 => CreateFindingVerificationCompleted(),
            IntegrationEventTypes.ManifestFinalizedV1 => CreateManifestFinalized(),
            IntegrationEventTypes.GovernanceApprovalSubmittedV1 => CreateGovernanceApprovalSubmitted(),
            IntegrationEventTypes.GovernanceApprovalApprovedV1 => CreateGovernanceApprovalApproved(),
            IntegrationEventTypes.GovernanceApprovalRejectedV1 => CreateGovernanceApprovalRejected(),
            IntegrationEventTypes.GovernancePromotionActivatedV1 => CreateGovernancePromotionActivated(),
            IntegrationEventTypes.GovernancePolicyPackPublishedV1 => CreateGovernancePolicyPackPublished(),
            IntegrationEventTypes.AlertFiredV1 => CreateAlertFired(),
            IntegrationEventTypes.AlertAcknowledgedV1 => CreateAlertAcknowledged(),
            IntegrationEventTypes.AlertResolvedV1 => CreateAlertResolved(),
            IntegrationEventTypes.AdvisoryScanCompletedV1 => CreateAdvisoryScanCompleted(),
            IntegrationEventTypes.ComplianceDriftEscalatedV1 => CreateComplianceDriftEscalated(),
            IntegrationEventTypes.DataConsistencyCheckCompletedV1 => CreateDataConsistencyCheckCompleted(),
            IntegrationEventTypes.SeatReservationReleasedV1 => CreateSeatReservationReleased(),
            IntegrationEventTypes.TrialLifecycleEmailV1 => CreateTrialLifecycleEmail(),
            IntegrationEventTypes.BillingMarketplaceWebhookReceivedV1 => CreateBillingMarketplaceWebhookReceived(),
            _ => throw new ArgumentException(
                $"No synthetic payload is wired for event type '{resolvedEventType}'.",
                nameof(resolvedEventType))
        };
    }

    private static object CreateAuthorityRunCompleted()
    {
        Guid runId = Guid.NewGuid();
        IntegrationEventCareerPostureFields careerPosture = IntegrationEventCareerHonestyPresenter.Resolve(
            isSampleRun: false,
            StructuralExecutionMode.Simulator,
            WorkingCareerRehearsalDoorValues.Rehearsal);

        return new
        {
            schemaVersion = 1,
            runId,
            manifestId = Guid.NewGuid(),
            manifestHash = SyntheticManifestHash,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            previousRunId = (Guid?)Guid.NewGuid(),
            findings = new[]
            {
                new
                {
                    findingId = "finding-primary",
                    deepLinkUrl = $"https://archlucid.net/runs/{runId:D}/findings/finding-primary",
                    severity = "High"
                }
            },
            structuralExecutionMode = careerPosture.StructuralExecutionMode,
            workingCareerRehearsalDoor = careerPosture.WorkingCareerRehearsalDoor,
            careerComplete = careerPosture.CareerComplete
        };
    }

    private static object CreateAuthorityRunFailed()
    {
        return new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            runId = Guid.NewGuid(),
            failureClass = "AgentExecutionFailed",
        };
    }

    private static object CreateAuthorityRunQualityGateRejected()
    {
        return new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            runId = Guid.NewGuid(),
            traceId = "trace-synthetic",
            agentLabel = "Topology",
        };
    }

    private static object CreateFindingsHighSeverityCaptured()
    {
        Guid runId = Guid.NewGuid();

        return new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            runId,
            manifestHash = SyntheticManifestHash,
            findingsSnapshotId = Guid.NewGuid(),
            highSeverityCount = 1,
            findings = new[]
            {
                new
                {
                    findingId = "finding-primary",
                    title = "Synthetic high-severity finding",
                    severity = "Error",
                    deepLinkUrl = $"https://archlucid.net/runs/{runId:D}/findings/finding-primary",
                },
            },
        };
    }

    private static object CreateFindingVerificationCompleted()
    {
        Guid runId = Guid.NewGuid();

        return new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            runId,
            reportId = Guid.NewGuid(),
            reportHash = SyntheticManifestHash,
            manifestHash = SyntheticManifestHash,
            sourceFindingsSnapshotId = Guid.NewGuid(),
            resultCount = 1,
            statusCounts = new Dictionary<string, int> { ["NotVerifiable"] = 1 },
            createdUtc = TimeProvider.System.UtcNowDateTime(),
        };
    }

    private static object CreateManifestFinalized()
    {
        IntegrationEventCareerPostureFields careerPosture = IntegrationEventCareerHonestyPresenter.Resolve(
            isSampleRun: false,
            StructuralExecutionMode.Simulator,
            WorkingCareerRehearsalDoorValues.Rehearsal);

        return new
        {
            schemaVersion = 1,
            runId = Guid.NewGuid(),
            manifestId = Guid.NewGuid(),
            manifestHash = SyntheticManifestHash,
            decisionTraceId = Guid.NewGuid(),
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            findingsSnapshotId = Guid.NewGuid(),
            artifactBundleId = (Guid?)Guid.NewGuid(),
            manifestVersion = "v1",
            structuralExecutionMode = careerPosture.StructuralExecutionMode,
            workingCareerRehearsalDoor = careerPosture.WorkingCareerRehearsalDoor,
            careerComplete = careerPosture.CareerComplete
        };
    }

    private static object CreateGovernanceApprovalSubmitted()
    {
        return new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            approvalRequestId = Guid.NewGuid().ToString("D"),
            runId = Guid.NewGuid().ToString("D"),
            manifestHash = SyntheticManifestHash,
            manifestVersion = "v1",
            sourceEnvironment = "dev",
            targetEnvironment = "test",
            requestedBy = "cli-simulator@archlucid.local"
        };
    }


    private static object CreateGovernanceApprovalApproved()
    {
        return new
        {
            schemaVersion = 1,
            approvalRequestId = Guid.NewGuid().ToString("D"),
            runId = Guid.NewGuid(),
            manifestHash = SyntheticManifestHash,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            reviewedBy = "cli-simulator@archlucid.local",
            reviewedUtc = TimeProvider.System.GetUtcNow().ToString("O")
        };
    }

    private static object CreateGovernanceApprovalRejected()
    {
        return new
        {
            schemaVersion = 1,
            approvalRequestId = Guid.NewGuid().ToString("D"),
            runId = Guid.NewGuid(),
            manifestHash = SyntheticManifestHash,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            reviewedBy = "cli-simulator@archlucid.local",
            reviewedUtc = TimeProvider.System.GetUtcNow().ToString("O")
        };
    }
    private static object CreateGovernancePromotionActivated()
    {
        return new
        {
            schemaVersion = 1,
            promotionRecordId = Guid.NewGuid().ToString("D"),
            runId = Guid.NewGuid(),
            manifestHash = SyntheticManifestHash,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            targetEnvironment = "production"
        };
    }

    private static object CreateGovernancePolicyPackPublished()
    {
        return new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            policyPackId = Guid.NewGuid(),
            policyPackVersionId = Guid.NewGuid(),
            name = "Synthetic policy pack",
            packType = "BuiltIn",
            version = "1.0.0",
            publishedUtc = TimeProvider.System.GetUtcNow().ToString("O"),
        };
    }

    private static object CreateAlertFired()
    {
        return new
        {
            schemaVersion = 1,
            alertId = Guid.NewGuid().ToString("D"),
            tenantId = Guid.NewGuid(),
            severity = "Critical",
            title = "Synthetic alert fired (CLI simulate-webhook)"
        };
    }

    private static object CreateAlertResolved()
    {
        return new
        {
            schemaVersion = 1,
            alertId = Guid.NewGuid().ToString("D"),
            tenantId = Guid.NewGuid(),
            resolvedUtc = TimeProvider.System.GetUtcNow().ToString("O")
        };
    }

    private static object CreateAlertAcknowledged()
    {
        return new
        {
            schemaVersion = 1,
            alertId = Guid.NewGuid().ToString("D"),
            tenantId = Guid.NewGuid(),
            acknowledgedByUserId = "cli-simulator@archlucid.local",
        };
    }

    private static object CreateAdvisoryScanCompleted()
    {
        Guid runId = Guid.NewGuid();

        return new
        {
            schemaVersion = 1,
            scanId = Guid.NewGuid(),
            tenantId = Guid.NewGuid(),
            runId,
            manifestHash = SyntheticManifestHash,
            findingsCount = 3
        };
    }

    private static object CreateComplianceDriftEscalated()
    {
        return new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            openFindingsCount = 12,
            threshold = 10,
            escalatedUtc = TimeProvider.System.GetUtcNow().ToString("O")
        };
    }

    private static object CreateDataConsistencyCheckCompleted()
    {
        return new
        {
            schemaVersion = 1,
            checkId = Guid.NewGuid(),
            orphanGoldenManifestCount = 0,
            orphanFindingsSnapshotCount = 0,
            completedUtc = TimeProvider.System.GetUtcNow().ToString("O")
        };
    }

    private static object CreateSeatReservationReleased()
    {
        return new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            reservationId = Guid.NewGuid(),
            releasedUtc = TimeProvider.System.UtcNowDateTime(),
            releaseReason = "expired"
        };
    }

    private static object CreateTrialLifecycleEmail()
    {
        return new
        {
            schemaVersion = 1,
            trigger = "midTrialDay7",
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            runId = (Guid?)Guid.NewGuid(),
            targetTier = (string?)null
        };
    }

    private static object CreateBillingMarketplaceWebhookReceived()
    {
        MarketplaceWebhookReceivedIntegrationPayload payload = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            ProviderDedupeKey = "sub|Subscribe|ABCD1234",
            Action = "Subscribe",
            SubscriptionId = "guid-from-marketplace",
            BillingProvider = BillingProviderNames.AzureMarketplace
        };

        return new
        {
            schemaVersion = 1,
            tenantId = payload.TenantId,
            workspaceId = payload.WorkspaceId,
            projectId = payload.ProjectId,
            providerDedupeKey = payload.ProviderDedupeKey,
            action = payload.Action,
            subscriptionId = payload.SubscriptionId,
            billingProvider = payload.BillingProvider
        };
    }
}
