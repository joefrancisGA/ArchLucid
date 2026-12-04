using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.User;
using ArchLucid.Core.Integration;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Integration;

/// <summary>
///     Guards JSON shapes for outbound integration events (additive fields allowed; required names/types should stay
///     stable).
/// </summary>
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class IntegrationEventPayloadContractTests
{
    [Fact]
    public void AuthorityRunCompleted_payload_has_expected_contract()
    {
        Guid runId = Guid.NewGuid();
        IntegrationEventCareerPostureFields careerPosture = IntegrationEventCareerHonestyPresenter.Resolve(
            isSampleRun: false,
            StructuralExecutionMode.Real,
            WorkingCareerRehearsalDoorValues.Career);

        object payload = new
        {
            schemaVersion = 1,
            runId,
            manifestId = Guid.NewGuid(),
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            previousRunId = (Guid?)Guid.NewGuid(),
            findings = new[]
            {
                new
                {
                    findingId = "finding-primary",
                    deepLinkUrl = new Uri($"https://archlucid.net/runs/{runId:D}/findings/finding-primary")
                        .ToString(),
                    severity = "High"
                }
            },
            structuralExecutionMode = careerPosture.StructuralExecutionMode,
            workingCareerRehearsalDoor = careerPosture.WorkingCareerRehearsalDoor,
            careerComplete = careerPosture.CareerComplete
        };

        careerPosture.CareerComplete.Should().BeTrue();
        AssertPayloadMatchesCommittedSchema("authority-run-completed.v1.schema.json", payload);
    }

    [Fact]
    public void ManifestFinalized_payload_has_expected_contract()
    {
        IntegrationEventCareerPostureFields careerPosture = IntegrationEventCareerHonestyPresenter.Resolve(
            isSampleRun: false,
            StructuralExecutionMode.Simulator,
            WorkingCareerRehearsalDoorValues.Rehearsal);

        object payload = new
        {
            schemaVersion = 1,
            runId = Guid.NewGuid(),
            manifestId = Guid.NewGuid(),
            decisionTraceId = Guid.NewGuid(),
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            findingsSnapshotId = Guid.NewGuid(),
            artifactBundleId = Guid.NewGuid(),
            manifestVersion = "v1",
            structuralExecutionMode = careerPosture.StructuralExecutionMode,
            workingCareerRehearsalDoor = careerPosture.WorkingCareerRehearsalDoor,
            careerComplete = careerPosture.CareerComplete
        };

        careerPosture.CareerComplete.Should().BeFalse();
        AssertPayloadMatchesCommittedSchema("manifest-finalized.v1.schema.json", payload);
    }

    [Fact]
    public void GovernanceApprovalSubmitted_payload_has_expected_contract()
    {
        object payload = new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            approvalRequestId = "a",
            runId = "r",
            manifestVersion = "v",
            sourceEnvironment = "dev",
            targetEnvironment = "test",
            requestedBy = "u"
        };

        AssertPayloadMatchesCommittedSchema("governance-approval-submitted.v1.schema.json", payload);
    }    [Fact]
    public void GovernanceApprovalApproved_payload_has_expected_contract()
    {
        object payload = new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            approvalRequestId = "a",
            runId = "r",
            manifestVersion = "v",
            sourceEnvironment = "dev",
            targetEnvironment = "test",
            reviewedBy = "u",
            reviewedUtc = TimeProvider.System.UtcNowDateTime(),
            reviewComment = (string?)null
        };

        AssertPayloadMatchesCommittedSchema("governance-approval-approved.v1.schema.json", payload);
    }

    [Fact]
    public void GovernanceApprovalRejected_payload_has_expected_contract()
    {
        object payload = new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            approvalRequestId = "a",
            runId = "r",
            manifestVersion = "v",
            sourceEnvironment = "dev",
            targetEnvironment = "test",
            reviewedBy = "u",
            reviewedUtc = TimeProvider.System.UtcNowDateTime(),
            reviewComment = "returned"
        };

        AssertPayloadMatchesCommittedSchema("governance-approval-rejected.v1.schema.json", payload);
    }


    [Fact]
    public void GovernancePromotionActivated_payload_has_expected_contract()
    {
        object payload = new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            activationId = "x",
            runId = "r",
            manifestVersion = "v",
            environment = "prod",
            activatedBy = "u",
            activatedUtc = TimeProvider.System.UtcNowDateTime()
        };

        AssertPayloadMatchesCommittedSchema("governance-promotion-activated.v1.schema.json", payload);
    }

    [Fact]
    public void AuthorityRunFailed_payload_has_expected_contract()
    {
        object payload = new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            runId = Guid.NewGuid(),
            failureClass = "AgentExecutionFailed",
            agentType = "Topology",
            reasonCode = "timeout",
        };

        AssertPayloadMatchesCommittedSchema("authority-run-failed.v1.schema.json", payload);
    }

    [Fact]
    public void AuthorityRunQualityGateRejected_payload_has_expected_contract()
    {
        object payload = new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            runId = Guid.NewGuid(),
            traceId = "trace-1",
            agentLabel = "Topology",
            rejectReasonCategory = "structure",
        };

        AssertPayloadMatchesCommittedSchema("authority-run-quality-gate-rejected.v1.schema.json", payload);
    }

    [Fact]
    public void FindingsHighSeverityCaptured_payload_has_expected_contract()
    {
        Guid runId = Guid.NewGuid();

        object payload = new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            runId,
            findingsSnapshotId = Guid.NewGuid(),
            highSeverityCount = 1,
            findings = new[]
            {
                new
                {
                    findingId = "finding-1",
                    title = "Missing backup policy",
                    severity = "Error",
                    category = "Resilience",
                    deepLinkUrl = $"https://archlucid.net/runs/{runId:D}/findings/finding-1",
                },
            },
        };

        AssertPayloadMatchesCommittedSchema("findings-high-severity-captured.v1.schema.json", payload);
    }

    [Fact]
    public void GovernancePolicyPackPublished_payload_has_expected_contract()
    {
        object payload = new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            policyPackId = Guid.NewGuid(),
            policyPackVersionId = Guid.NewGuid(),
            name = "SOC 2 baseline",
            packType = "BuiltIn",
            version = "1.0.0",
            publishedUtc = TimeProvider.System.UtcNowDateTime(),
        };

        AssertPayloadMatchesCommittedSchema("governance-policy-pack-published.v1.schema.json", payload);
    }

    [Fact]
    public void AlertFired_payload_has_expected_contract()
    {
        object payload = new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            alertId = Guid.NewGuid(),
            runId = (Guid?)Guid.NewGuid(),
            comparedToRunId = (Guid?)null,
            ruleId = "rule",
            category = "c",
            severity = "High",
            title = "t",
            deduplicationKey = "k"
        };

        AssertPayloadMatchesCommittedSchema("alert-fired.v1.schema.json", payload);
    }    [Fact]
    public void AlertAcknowledged_payload_has_expected_contract()
    {
        object payload = new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            alertId = Guid.NewGuid(),
            runId = (Guid?)null,
            deduplicationKey = "composite:rule:scope",
            acknowledgedByUserId = "u",
            comment = (string?)null
        };

        AssertPayloadMatchesCommittedSchema("alert-acknowledged.v1.schema.json", payload);
    }


    [Fact]
    public void AlertResolved_payload_has_expected_contract()
    {
        object payload = new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            alertId = Guid.NewGuid(),
            runId = (Guid?)null,
            deduplicationKey = "composite:rule:scope",
            resolvedByUserId = "u",
            comment = (string?)null
        };

        AssertPayloadMatchesCommittedSchema("alert-resolved.v1.schema.json", payload);
    }

    [Fact]
    public void AdvisoryScanCompleted_payload_has_expected_contract()
    {
        object payload = new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            scheduleId = Guid.NewGuid(),
            executionId = Guid.NewGuid(),
            hasRuns = true,
            runId = (Guid?)null,
            comparedToRunId = (Guid?)null,
            digestId = (Guid?)null,
            completedUtc = TimeProvider.System.UtcNowDateTime()
        };

        AssertPayloadMatchesCommittedSchema("advisory-scan-completed.v1.schema.json", payload);
    }

    [Fact]
    public void FindingVerificationCompleted_payload_has_expected_contract()
    {
        object payload = new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            runId = Guid.NewGuid(),
            reportId = Guid.NewGuid(),
            reportHash = "sha256-report-hash",
            manifestHash = "sha256-manifest-hash",
            sourceFindingsSnapshotId = Guid.NewGuid(),
            verificationFindingsSnapshotId = (Guid?)null,
            resultCount = 2,
            statusCounts = new Dictionary<string, int>
            {
                ["NotVerifiable"] = 1,
                ["Materialized"] = 1,
            },
            createdUtc = TimeProvider.System.UtcNowDateTime(),
        };

        AssertPayloadMatchesCommittedSchema("finding-verification-completed.v1.schema.json", payload);
    }

    [Fact]
    public void ComplianceDriftEscalated_payload_has_expected_contract()
    {
        object payload = new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            driftSignalId = Guid.NewGuid(),
            escalatedUtc = TimeProvider.System.UtcNowDateTime(),
            metricKey = "policyPackStaleHours",
            thresholdValue = 72.0,
            observedValue = 96.0
        };

        AssertPayloadMatchesCommittedSchema("compliance-drift-escalated.v1.schema.json", payload);
    }

    [Fact]
    public void SeatReservationReleased_payload_has_expected_contract()
    {
        object payload = new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            reservationId = Guid.NewGuid(),
            releasedUtc = TimeProvider.System.UtcNowDateTime(),
            releaseReason = "expired"
        };

        AssertPayloadMatchesCommittedSchema("seat-reservation-released.v1.schema.json", payload);
    }

    [Fact]
    public void TrialLifecycleEmail_payload_has_expected_contract()
    {
        object payload = new
        {
            schemaVersion = 1,
            trigger = "midTrialDay7",
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            runId = (Guid?)Guid.NewGuid(),
            targetTier = (string?)null
        };

        AssertPayloadMatchesCommittedSchema("trial-lifecycle-email.v1.schema.json", payload);
    }

    [Fact]
    public void BillingMarketplaceWebhookReceived_payload_has_expected_contract()
    {
        object payload = new
        {
            schemaVersion = 1,
            tenantId = Guid.NewGuid(),
            workspaceId = Guid.NewGuid(),
            projectId = Guid.NewGuid(),
            providerDedupeKey = "sub|Subscribe|ABCD1234",
            action = "Subscribe",
            subscriptionId = "guid-from-marketplace",
            billingProvider = "AzureMarketplace"
        };

        AssertPayloadMatchesCommittedSchema("billing-marketplace-webhook-received.v1.schema.json", payload);
    }

    [Fact]
    public void Recipe_fixture_authority_run_completed_validates_against_committed_schema()
    {
        string root = TestRepositoryPaths.ResolveRepositoryRoot();
        string jsonPath = Path.Combine(
            root,
            "tests",
            "integration-recipe-fixtures",
            "authority-run-completed.recipe-sample.data.v1.json");

        using JsonDocument fixture = JsonDocument.Parse(File.ReadAllBytes(jsonPath));

        AssertPayloadMatchesCommittedSchema("authority-run-completed.v1.schema.json", fixture.RootElement);
    }

    [Fact]
    public void Recipe_fixture_alert_fired_validates_against_committed_schema()
    {
        string root = TestRepositoryPaths.ResolveRepositoryRoot();
        string jsonPath = Path.Combine(root, "tests", "integration-recipe-fixtures", "alert-fired.recipe-sample.data.v1.json");

        using JsonDocument fixture = JsonDocument.Parse(File.ReadAllBytes(jsonPath));

        AssertPayloadMatchesCommittedSchema("alert-fired.v1.schema.json", fixture.RootElement);
    }

    [Fact]
    public void Catalog_entries_match_schema_files_on_disk()
    {
        string integrationEventsDir = Path.Combine(AppContext.BaseDirectory, "schemas", "integration-events");
        Directory.Exists(integrationEventsDir).Should().BeTrue();

        string[] schemaFilesOnDisk = Directory.GetFiles(integrationEventsDir, "*.v1.schema.json")
            .Select(Path.GetFileName)
            .OfType<string>()
            .OrderBy(static f => f, StringComparer.Ordinal)
            .ToArray();

        string catalogPath = Path.Combine(integrationEventsDir, "catalog.json");
        File.Exists(catalogPath).Should().BeTrue();

        string catalogText = File.ReadAllText(catalogPath);
        using JsonDocument catalogDoc = JsonDocument.Parse(catalogText);
        JsonElement catalogRoot = catalogDoc.RootElement;
        JsonElement events = catalogRoot.GetProperty("events");

        Dictionary<string, string> expectedFileToEventType = new(StringComparer.Ordinal)
        {
            ["authority-run-completed.v1.schema.json"] = IntegrationEventTypes.AuthorityRunCompletedV1,
            ["authority-run-failed.v1.schema.json"] = IntegrationEventTypes.AuthorityRunFailedV1,
            ["authority-run-quality-gate-rejected.v1.schema.json"] =
                IntegrationEventTypes.AuthorityRunQualityGateRejectedV1,
            ["findings-high-severity-captured.v1.schema.json"] =
                IntegrationEventTypes.FindingsHighSeverityCapturedV1,
            ["finding-verification-completed.v1.schema.json"] =
                IntegrationEventTypes.FindingVerificationCompletedV1,
            ["manifest-finalized.v1.schema.json"] = IntegrationEventTypes.ManifestFinalizedV1,
            ["governance-approval-submitted.v1.schema.json"] = IntegrationEventTypes.GovernanceApprovalSubmittedV1,
            ["governance-approval-approved.v1.schema.json"] = IntegrationEventTypes.GovernanceApprovalApprovedV1,
            ["governance-approval-rejected.v1.schema.json"] = IntegrationEventTypes.GovernanceApprovalRejectedV1,
            ["governance-promotion-activated.v1.schema.json"] =
                IntegrationEventTypes.GovernancePromotionActivatedV1,
            ["governance-policy-pack-published.v1.schema.json"] =
                IntegrationEventTypes.GovernancePolicyPackPublishedV1,
            ["alert-fired.v1.schema.json"] = IntegrationEventTypes.AlertFiredV1,
            ["alert-acknowledged.v1.schema.json"] = IntegrationEventTypes.AlertAcknowledgedV1,
            ["alert-resolved.v1.schema.json"] = IntegrationEventTypes.AlertResolvedV1,
            ["advisory-scan-completed.v1.schema.json"] = IntegrationEventTypes.AdvisoryScanCompletedV1,
            ["compliance-drift-escalated.v1.schema.json"] = IntegrationEventTypes.ComplianceDriftEscalatedV1,
            ["coverage-engineering-escalated.v1.schema.json"] = IntegrationEventTypes.CoverageEngineeringEscalatedV1,
            ["seat-reservation-released.v1.schema.json"] = IntegrationEventTypes.SeatReservationReleasedV1,
            ["trial-lifecycle-email.v1.schema.json"] = IntegrationEventTypes.TrialLifecycleEmailV1,
            ["billing-marketplace-webhook-received.v1.schema.json"] =
                IntegrationEventTypes.BillingMarketplaceWebhookReceivedV1,
            ["data-consistency-check-completed.v1.schema.json"] =
                IntegrationEventTypes.DataConsistencyCheckCompletedV1
        };

        HashSet<string> catalogSchemaFiles = new(StringComparer.Ordinal);

        foreach (JsonElement eventEntry in events.EnumerateArray())
        {
            string schemaFile = eventEntry.GetProperty("schemaFile").GetString()!;
            catalogSchemaFiles.Add(schemaFile);

            string schemaPath = Path.Combine(integrationEventsDir, schemaFile);
            File.Exists(schemaPath).Should().BeTrue($"catalog entry references missing file: {schemaFile}");

            eventEntry.GetProperty("schemaVersion").GetInt32().Should().Be(1);

            string eventType = eventEntry.GetProperty("eventType").GetString()!;
            expectedFileToEventType.TryGetValue(schemaFile, out string? expectedType).Should().BeTrue(
                $"unexpected schemaFile in catalog: {schemaFile}");
            eventType.Should().Be(expectedType);
        }

        catalogSchemaFiles.Should().BeEquivalentTo(schemaFilesOnDisk);
    }

    private static void AssertPayloadMatchesCommittedSchema(string schemaFileName, object payload)
    {
        byte[] utf8 = JsonSerializer.SerializeToUtf8Bytes(payload, IntegrationEventJson.Options);

        using JsonDocument payloadDoc = JsonDocument.Parse(utf8);

        AssertPayloadMatchesCommittedSchema(schemaFileName, payloadDoc.RootElement);
    }

    private static void AssertPayloadMatchesCommittedSchema(string schemaFileName, JsonElement payloadRoot)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "schemas", "integration-events", schemaFileName);

        File.Exists(path).Should().BeTrue($"schema file must be copied to test output: {path}");

        string schemaJson = File.ReadAllText(path);
        using JsonDocument schemaDoc = JsonDocument.Parse(schemaJson);
        JsonElement schemaRoot = schemaDoc.RootElement;

        payloadRoot.ValueKind.Should().Be(JsonValueKind.Object);

        if (schemaRoot.TryGetProperty("required", out JsonElement requiredElement)
            && requiredElement.ValueKind == JsonValueKind.Array)
        {
            foreach (string? name in requiredElement.EnumerateArray().Select(nameElement => nameElement.GetString()))
            {
                name.Should().NotBeNullOrWhiteSpace();

                payloadRoot.TryGetProperty(name, out JsonElement _).Should().BeTrue(
                    $"required property '{name}' must exist in serialized payload for {schemaFileName}");
            }
        }

        if (!schemaRoot.TryGetProperty("properties", out JsonElement propertiesElement)
            || propertiesElement.ValueKind != JsonValueKind.Object)
            return;

        foreach (JsonProperty payloadProperty in payloadRoot.EnumerateObject())
        {
            propertiesElement.TryGetProperty(payloadProperty.Name, out JsonElement _).Should().BeTrue(
                $"serialized payload property '{payloadProperty.Name}' must be declared in schema {schemaFileName} (catch typos; additional payload fields require a schema update)");
        }
    }

    [Fact]
    public void IntegrationEventJson_keeps_an_explicit_zero_distinct_from_an_omitted_count()
    {
        using JsonDocument document = JsonDocument.Parse(
            JsonSerializer.SerializeToUtf8Bytes(
                new { ChangeCount = 0, ComparisonComplete = false, RecordedNote = (string?)null },
                IntegrationEventJson.Options));

        JsonElement payload = document.RootElement;
        payload.GetProperty("changeCount").GetInt32().Should().Be(0);
        payload.GetProperty("comparisonComplete").GetBoolean().Should().BeFalse();
        payload.TryGetProperty("recordedNote", out _).Should().BeFalse();
    }
}
