using System.IO.Compression;
using System.Text.Json;

using ArchLucid.Application.InfraEvidence.SecureNowPolicy;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence.SecureNowPolicy;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AzurePolicyBaselineAssessmentTests
{
    private const string Subscription = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
    private const string Scope = "/subscriptions/" + Subscription;
    private const string Group = Scope + "/resourceGroups/platform";
    private const string Storage = Group + "/providers/Microsoft.Storage/storageAccounts/store";
    private const string Vault = Group + "/providers/Microsoft.KeyVault/vaults/vault";
    private const string DefinitionPrefix = "/providers/Microsoft.Authorization/policyDefinitions/";
    private const string SharedKey = DefinitionPrefix + "8c6a50c6-9ffd-4ae7-986f-5fa6111f9a54";
    private const string MinimumTls = DefinitionPrefix + "fe83a0eb-a853-422d-aac2-1bffd182c5d0";
    private const string VaultPublicNetwork = DefinitionPrefix + "405c5871-3e91-4644-8a63-58e19d68ff5b";
    private const string VaultSoftDelete = DefinitionPrefix + "1e66c121-a66a-4b1f-9b83-0fd99bf0fc2d";
    private const string VaultPublicNetworkReference = "blockKeyVaultPublicNetworkAccess";
    private const string Initiative =
        "/providers/Microsoft.Authorization/policySetDefinitions/48da5be7-5507-4c72-99a3-7b74141147c1";
    private const string SharedKeyReference = "blockStorageAccountSharedKeyAccess";
    private const string Captured = "2026-11-28T14:00:00Z";
    private const string StateTime = "2026-11-28T13:30:00Z";
    private static readonly DateTimeOffset AssessmentTime = new(2026, 11, 28, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Evaluates_all_seven_controls_independently_from_assignments()
    {
        using var storage = JsonDocument.Parse("""
            {"supportsHttpsTrafficOnly":true,"allowBlobPublicAccess":false,
             "minimumTlsVersion":"TLS1_2","allowSharedKeyAccess":false}
            """);
        using var vault = JsonDocument.Parse("""
            {"publicNetworkAccess":"Disabled","enableSoftDelete":true,"enablePurgeProtection":true}
            """);
        var report = AzurePolicyBaselineAssessment.Assess(Package(
            [Resource(Storage, storage.RootElement), Resource(Vault, vault.RootElement)]), AssessmentTime);
        report.Assessments.Select(a => a.Control).Should().BeEquivalentTo(Enum.GetValues<AzurePolicyBaselineControl>());
        report.Assessments.Should().OnlyContain(a => a.ActualConfiguration == AzurePolicyBaselineCompliance.Compliant
            && a.ObservedAssignments.Count == 0);
    }

    [Fact]
    public void Inherited_deny_does_not_make_an_existing_noncompliant_resource_compliant()
    {
        var row = AssessStorage(assignments: [Assignment(Scope)], normalized: [Normalized(Scope)],
            states: [State(Scope)]);
        row.ActualConfiguration.Should().Be(AzurePolicyBaselineCompliance.NonCompliant);
        var assignment = row.ObservedAssignments.Should().ContainSingle().Which;
        assignment.Inherited.Should().BeTrue();
        assignment.EffectivePolicy.Should().Be(AzurePolicyBaselineEnforcement.Deny);
        assignment.ReportedCompliance.Should().Be(AzurePolicyReportedCompliance.NonCompliant);
    }

    [Theory]
    [InlineData("Audit", "Default", AzurePolicyBaselineEnforcement.AuditOnly)]
    [InlineData("Deny", "DoNotEnforce", AzurePolicyBaselineEnforcement.NotEnforced)]
    [InlineData("Deny", "Enroll", AzurePolicyBaselineEnforcement.Unknown)]
    public void Separates_effect_from_enforcement_mode(string effect, string mode, AzurePolicyBaselineEnforcement expected)
    {
        var row = AssessStorage(assignments: [Assignment(Group, effect, mode)], states: [State(Group, effect)]);
        row.ObservedAssignments.Should().ContainSingle().Which.EffectivePolicy.Should().Be(expected);
    }

    [Fact]
    public void Uses_exact_management_group_policy_insights_evidence_to_establish_inheritance()
    {
        const string mg = "/providers/Microsoft.Management/managementGroups/platform";
        var row = AssessStorage(assignments: [Assignment(mg)], states: [State(mg)]);
        var assignment = row.ObservedAssignments.Should().ContainSingle().Which;
        assignment.Inherited.Should().BeTrue();
        assignment.EffectivePolicy.Should().Be(AzurePolicyBaselineEnforcement.Deny);
    }

    [Fact]
    public void Does_not_use_sibling_assignment_or_a_sibling_state_as_evidence()
    {
        var row = AssessStorage(
            assignments: [Assignment(Scope), Assignment(Group + "-other")],
            states: [State(Scope, resource: Storage + "-other"), State(Group + "-other")]);
        var assignment = row.ObservedAssignments.Should().ContainSingle().Which;
        assignment.EffectivePolicy.Should().Be(AzurePolicyBaselineEnforcement.Unknown);
        assignment.ReportedCompliance.Should().Be(AzurePolicyReportedCompliance.Unknown);
    }

    [Fact]
    public void State_item_for_another_definition_cannot_give_a_known_assignment_an_exemption()
    {
        var row = AssessStorage(assignments: [Assignment(Scope, definition: MinimumTls)],
            states: [State(Scope, compliance: "Exempt")]);

        row.ObservedAssignments.Should().BeEmpty("the captured assignment covers TLS, not Shared Key");
        row.ActualConfiguration.Should().Be(AzurePolicyBaselineCompliance.NonCompliant);
    }

    [Fact]
    public void Key_vault_keeps_observed_deny_audit_exemption_and_unknown_separate_from_configuration()
    {
        const string managementGroup = "/providers/Microsoft.Management/managementGroups/platform";
        var report = AzurePolicyBaselineAssessment.Assess(Package(
            [Resource(Vault, new { publicNetworkAccess = "Enabled" })],
            assignments: [Assignment(Scope, effect: null, definition: Initiative),
                Assignment(Group, effect: null, definition: Initiative), Assignment(Vault, effect: null, definition: Initiative),
                Assignment(managementGroup, "Audit", definition: VaultSoftDelete)],
            states: [
                State(Scope, resource: Vault, definition: VaultPublicNetwork, set: Initiative, reference: VaultPublicNetworkReference),
                State(Group, resource: Vault, definition: VaultPublicNetwork, set: Initiative, reference: VaultPublicNetworkReference,
                    compliance: "Exempt"),
                State(managementGroup, effect: "Audit", resource: Vault, definition: VaultSoftDelete),
            ]), AssessmentTime);

        var network = report.Assessments.Single(a => a.Control == AzurePolicyBaselineControl.KeyVaultPublicNetwork);
        network.ActualConfiguration.Should().Be(AzurePolicyBaselineCompliance.NonCompliant);
        network.ObservedAssignments.Select(a => a.EffectivePolicy).Should().BeEquivalentTo(
            [AzurePolicyBaselineEnforcement.Deny, AzurePolicyBaselineEnforcement.Exempt, AzurePolicyBaselineEnforcement.Unknown]);
        var softDelete = report.Assessments.Single(a => a.Control == AzurePolicyBaselineControl.KeyVaultSoftDelete);
        softDelete.ActualConfiguration.Should().Be(AzurePolicyBaselineCompliance.Unknown);
        softDelete.ObservedAssignments.Single(a => a.Scope == managementGroup.ToLowerInvariant()).EffectivePolicy
            .Should().Be(AzurePolicyBaselineEnforcement.AuditOnly);
    }

    [Fact]
    public void Exclusion_wins_even_when_an_older_policy_state_exists()
    {
        var row = AssessStorage(assignments: [Assignment(Scope, notScopes: [Group])], states: [State(Scope)]);
        row.ObservedAssignments.Should().ContainSingle().Which.EffectivePolicy
            .Should().Be(AzurePolicyBaselineEnforcement.Excluded);
        row.ActualConfiguration.Should().Be(AzurePolicyBaselineCompliance.NonCompliant);
    }

    [Theory]
    [InlineData("westus", AzurePolicyBaselineEnforcement.Excluded)]
    [InlineData(null, AzurePolicyBaselineEnforcement.Unknown)]
    public void Assignment_location_selector_cannot_be_bypassed_by_an_older_policy_state(
        string? location, AzurePolicyBaselineEnforcement expected)
    {
        var row = AssessStorage(assignments:
            [Assignment(Scope, selectors: Selectors("resourceLocation", "eastus"))],
            states: [State(Scope)], location: location);

        var assignment = row.ObservedAssignments.Should().ContainSingle().Which;
        assignment.Inherited.Should().BeTrue();
        assignment.ReportedCompliance.Should().Be(AzurePolicyReportedCompliance.NonCompliant);
        assignment.EffectivePolicy.Should().Be(expected);
        row.ActualConfiguration.Should().Be(AzurePolicyBaselineCompliance.NonCompliant);
    }

    [Theory]
    [InlineData("EastUS", AzurePolicyBaselineEnrollment.Enrolled, AzurePolicyBaselineEnforcement.Deny)]
    [InlineData("westus", AzurePolicyBaselineEnrollment.Unknown, AzurePolicyBaselineEnforcement.Unknown)]
    [InlineData(null, AzurePolicyBaselineEnrollment.Unknown, AzurePolicyBaselineEnforcement.Unknown)]
    public void Filtered_enrollment_requires_a_matching_location_and_resource_type(
        string? location, AzurePolicyBaselineEnrollment enrollment, AzurePolicyBaselineEnforcement enforcement)
    {
        object selectors = new[]
        {
            new { selectors = new object[] { new { kind = "resourceType", @in = new[] { "Microsoft.Compute/virtualMachines" } } } },
            new { selectors = new object[] { new { kind = "resourceType", @in = new[] { "Microsoft.Storage/storageAccounts" } },
                new { kind = "resourceLocation", notIn = new[] { "westus" } } } },
        };
        var row = AssessStorage(assignments: [Assignment(Scope, mode: "Enroll", definition: Initiative, effect: null)],
            states: [State(Scope, set: Initiative, reference: SharedKeyReference)], location: location,
            enrollments: [Link(Group, Scope, "policyEnrollments", SharedKeyReference, selectors: selectors)]);

        var assignment = row.ObservedAssignments.Should().ContainSingle().Which;
        assignment.Enrollment.Should().Be(enrollment);
        assignment.EffectivePolicy.Should().Be(enforcement);
        row.ActualConfiguration.Should().Be(AzurePolicyBaselineCompliance.NonCompliant);
    }

    [Theory]
    [InlineData("eastus", "resourceLocation", AzurePolicyBaselineEnforcement.Exempt)]
    [InlineData("westus", "resourceLocation", AzurePolicyBaselineEnforcement.Deny)]
    [InlineData(null, "resourceLocation", AzurePolicyBaselineEnforcement.Unknown)]
    [InlineData("eastus", "userPrincipalId", AzurePolicyBaselineEnforcement.Unknown)]
    public void Filtered_exemption_is_applied_only_when_proven_and_unresolved_exemption_blocks_a_deny_claim(
        string? location, string selectorKind, AzurePolicyBaselineEnforcement expected)
    {
        var row = AssessStorage(assignments: [Assignment(Scope, definition: Initiative, effect: null)],
            states: [State(Scope, set: Initiative, reference: SharedKeyReference)], location: location,
            exemptions: [Link(Storage, Scope, "policyExemptions", SharedKeyReference,
                selectors: Selectors(selectorKind, "eastus"))]);

        row.ObservedAssignments.Should().ContainSingle().Which.EffectivePolicy.Should().Be(expected);
        row.ActualConfiguration.Should().Be(AzurePolicyBaselineCompliance.NonCompliant);
    }

    [Fact]
    public void A_recent_exempt_state_does_not_override_the_captured_exemption_selector()
    {
        var row = AssessStorage(assignments: [Assignment(Scope, definition: Initiative, effect: null)],
            states: [State(Scope, compliance: "Exempt", set: Initiative, reference: SharedKeyReference)], location: "westus",
            exemptions: [Link(Storage, Scope, "policyExemptions", SharedKeyReference,
                selectors: Selectors("resourceLocation", "eastus"))]);

        var assignment = row.ObservedAssignments.Should().ContainSingle().Which;
        assignment.ReportedCompliance.Should().Be(AzurePolicyReportedCompliance.Exempt);
        assignment.EffectivePolicy.Should().Be(AzurePolicyBaselineEnforcement.Unknown);
    }

    [Fact]
    public void Exempt_policy_state_does_not_mean_resource_setting_is_compliant()
    {
        var row = AssessStorage(assignments: [Assignment(Scope)], states: [State(Scope, compliance: "Exempt")]);
        var assignment = row.ObservedAssignments.Should().ContainSingle().Which;
        assignment.ReportedCompliance.Should().Be(AzurePolicyReportedCompliance.Exempt);
        assignment.EffectivePolicy.Should().Be(AzurePolicyBaselineEnforcement.Exempt);
        row.ActualConfiguration.Should().Be(AzurePolicyBaselineCompliance.NonCompliant);
    }

    [Theory]
    [InlineData("2026-11-29T00:00:00Z", "blockStorageAccountSharedKeyAccess", AzurePolicyBaselineEnforcement.Exempt)]
    [InlineData("2026-11-28T15:00:00Z", "blockStorageAccountSharedKeyAccess", AzurePolicyBaselineEnforcement.Deny)]
    [InlineData("2026-11-29T00:00:00Z", "blockStorageAccountBelowMinimumTls", AzurePolicyBaselineEnforcement.Deny)]
    public void Initiative_enrollment_and_exemption_are_scoped_to_assignment_member_and_expiration(
        string expiresOn, string reference, AzurePolicyBaselineEnforcement expected)
    {
        var row = AssessStorage(
            assignments: [Assignment(Scope, mode: "Enroll", definition: Initiative, effect: null)],
            states: [State(Scope, set: Initiative, reference: SharedKeyReference)],
            enrollments: [Link(Group, Scope, "policyEnrollments", SharedKeyReference)],
            exemptions: [Link(Storage, Scope, "policyExemptions", reference, expiresOn)]);
        var assignment = row.ObservedAssignments.Should().ContainSingle().Which;
        assignment.DefinitionReferenceId.Should().Be(SharedKeyReference);
        assignment.Enrollment.Should().Be(AzurePolicyBaselineEnrollment.Enrolled);
        assignment.EffectivePolicy.Should().Be(expected);
    }

    [Fact]
    public void Recognizes_the_published_initiative_without_manufacturing_enrollment_or_evaluation()
    {
        var package = Package([Resource(Storage, new { allowSharedKeyAccess = true })],
            normalized: [Normalized(Scope, Initiative)]);
        var report = AzurePolicyBaselineAssessment.Assess(package, AssessmentTime);
        report.Assessments.Should().HaveCount(4).And.OnlyContain(a => a.ObservedAssignments.Count == 1
            && a.ObservedAssignments[0].EffectivePolicy == AzurePolicyBaselineEnforcement.Unknown);
        report.Assessments.Single(a => a.Control == AzurePolicyBaselineControl.StorageSharedKey)
            .ObservedAssignments[0].DefinitionReferenceId.Should().Be(SharedKeyReference);
    }

    [Fact]
    public void All_seven_Microsoft_initiative_members_are_bound_without_display_name_matching()
    {
        var report = AzurePolicyBaselineAssessment.Assess(Package([Resource(Storage, new { }), Resource(Vault, new { })],
            assignments: [Assignment(Scope, mode: "Enroll", definition: Initiative, effect: null)]), AssessmentTime);
        report.Assessments.Select(a => a.ObservedAssignments.Single().DefinitionReferenceId).Should().BeEquivalentTo(
            new[] { "blockStorageAccountInsecureTransfer", "blockStorageAccountPublicAccess",
                "blockStorageAccountBelowMinimumTls", "blockStorageAccountSharedKeyAccess",
                "blockKeyVaultPublicNetworkAccess", "blockKeyVaultWithoutSoftDelete", "blockKeyVaultWithoutPurgeProtection" });
        report.Assessments.Should().OnlyContain(a => a.ObservedAssignments[0].ConfiguredEffect == AzurePolicyBaselineEffect.Deny
            && a.ObservedAssignments[0].EffectivePolicy == AzurePolicyBaselineEnforcement.Unknown);
    }

    [Theory]
    [InlineData("1.0.0-preview", AzurePolicyBaselineEnforcement.Deny)]
    [InlineData("2.0.*", AzurePolicyBaselineEnforcement.Unknown)]
    public void Reported_deny_does_not_verify_an_unsupported_initiative_version(
        string definitionVersion, AzurePolicyBaselineEnforcement expected)
    {
        var row = AssessStorage(assignments: [
            new { id = AssignmentId(Scope), properties = new {
                scope = Scope, policyDefinitionId = Initiative, enforcementMode = "Default", definitionVersion,
            } },
        ], states: [State(Scope, set: Initiative, reference: SharedKeyReference)]);
        var assignment = row.ObservedAssignments.Should().ContainSingle().Which;
        assignment.ReportedCompliance.Should().Be(AzurePolicyReportedCompliance.NonCompliant);
        assignment.EffectivePolicy.Should().Be(expected);
        row.ActualConfiguration.Should().Be(AzurePolicyBaselineCompliance.NonCompliant);
    }

    [Fact]
    public void Reads_flattened_Az_Resources_policy_assignments_without_guessing_the_default_effect()
    {
        var row = AssessStorage(assignments:
        [
            new { Id = AssignmentId(Scope), Scope, PolicyDefinitionId = SharedKey, EnforcementMode = "Default" },
        ], states: [State(Scope, "Audit")]);
        var assignment = row.ObservedAssignments.Should().ContainSingle().Which;
        assignment.ConfiguredEffect.Should().Be(AzurePolicyBaselineEffect.Audit);
        assignment.EffectivePolicy.Should().Be(AzurePolicyBaselineEnforcement.AuditOnly);
    }

    [Fact]
    public void A_post_scan_assignment_change_invalidates_that_scan_for_current_enforcement()
    {
        var row = AssessStorage(assignments:
        [
            new
            {
                id = AssignmentId(Scope),
                systemData = new { lastModifiedAt = "2026-11-28T13:45:00Z" },
                properties = new { scope = Scope, policyDefinitionId = SharedKey, enforcementMode = "Default" },
            },
        ], states: [State(Scope)]);
        row.ObservedAssignments.Should().ContainSingle().Which.EffectivePolicy
            .Should().Be(AzurePolicyBaselineEnforcement.Unknown);
    }

    [Fact]
    public void A_wrong_initiative_reference_does_not_supply_enforcement_evidence()
    {
        var row = AssessStorage(assignments: [Assignment(Scope, definition: Initiative)],
            states: [State(Scope, set: Initiative, reference: "blockKeyVaultWithoutSoftDelete")]);
        var assignment = row.ObservedAssignments.Should().ContainSingle().Which;
        assignment.DefinitionReferenceId.Should().Be(SharedKeyReference);
        assignment.EffectivePolicy.Should().Be(AzurePolicyBaselineEnforcement.Unknown);
    }

    [Fact]
    public void Resource_state_proves_reported_compliance_but_not_missing_setting_or_missing_assignment_mode()
    {
        var row = AssessStorage(properties: new { }, normalized: [Normalized(Scope)], states: [State(Scope, compliance: "Compliant")]);
        row.ActualConfiguration.Should().Be(AzurePolicyBaselineCompliance.Unknown);
        var assignment = row.ObservedAssignments.Should().ContainSingle().Which;
        assignment.ReportedCompliance.Should().Be(AzurePolicyReportedCompliance.Compliant);
        assignment.EffectivePolicy.Should().Be(AzurePolicyBaselineEnforcement.Unknown);
    }

    [Fact]
    public void Stale_policy_state_does_not_turn_a_configured_deny_into_effective_enforcement()
    {
        var row = AssessStorage(assignments: [Assignment(Scope)], states: [State(Scope, timestamp: "2026-11-26T12:00:00Z")]);
        var assignment = row.ObservedAssignments.Should().ContainSingle().Which;
        assignment.ConfiguredEffect.Should().Be(AzurePolicyBaselineEffect.Deny);
        assignment.ReportedCompliance.Should().Be(AzurePolicyReportedCompliance.Unknown);
        assignment.EffectivePolicy.Should().Be(AzurePolicyBaselineEnforcement.Unknown);
    }

    [Fact]
    public void Conflicting_latest_states_are_unknown_and_a_weak_tls_policy_is_not_the_baseline()
    {
        var package = Package([Resource(Storage, new { minimumTlsVersion = "TLS1_1" })],
            assignments: [Assignment(Scope, definition: MinimumTls, minimumTls: "TLS1_1")],
            states: [State(Scope, definition: MinimumTls, compliance: "NonCompliant"),
                     State(Scope, definition: MinimumTls, compliance: "Compliant")]);
        var row = AzurePolicyBaselineAssessment.Assess(package, AssessmentTime).Assessments
            .Single(a => a.Control == AzurePolicyBaselineControl.StorageMinimumTls);
        row.ActualConfiguration.Should().Be(AzurePolicyBaselineCompliance.NonCompliant);
        var assignment = row.ObservedAssignments.Should().ContainSingle().Which;
        assignment.MatchesBaselineParameters.Should().BeFalse();
        assignment.ReportedCompliance.Should().Be(AzurePolicyReportedCompliance.Unknown);
    }

    [Theory]
    [InlineData("ServiceSas", AzurePolicyBaselineDependencyStatus.ObservedConflict, AzurePolicyBaselineDependencySignal.ServiceSas)]
    [InlineData("AccountSas", AzurePolicyBaselineDependencyStatus.ObservedConflict, AzurePolicyBaselineDependencySignal.AccountSas)]
    [InlineData("AccountKey", AzurePolicyBaselineDependencyStatus.ObservedConflict, AzurePolicyBaselineDependencySignal.AccountKey)]
    [InlineData("UserDelegationSas", AzurePolicyBaselineDependencyStatus.OnlyUnaffectedDependenciesObserved, AzurePolicyBaselineDependencySignal.UserDelegationSas)]
    [InlineData("SAS", AzurePolicyBaselineDependencyStatus.PotentialConflict, AzurePolicyBaselineDependencySignal.SasSigningMethodUnknown)]
    public void Shared_key_dependency_distinguishes_signing_methods(
        string auth, AzurePolicyBaselineDependencyStatus status, AzurePolicyBaselineDependencySignal signal)
    {
        var row = AssessStorage(dependencies: [Dependency(Storage, "storageBlob", authenticationType: auth)]);
        row.Dependencies.Status.Should().Be(status);
        row.Dependencies.Signals.Should().Equal(signal);
    }

    [Fact]
    public void Rejects_stale_unscoped_failed_and_malformed_evidence()
    {
        var row = AssessStorage(properties: new { allowSharedKeyAccess = "redacted" }, dependencies:
        [
            Dependency(Storage, "storageBlob", "ServiceSas", end: "2026-11-24T13:30:00Z"),
            Dependency(Storage + "-other", "storageBlob", "AccountKey"),
            Dependency(Storage, "storageBlob", "AccountKey", status: "Forbidden"),
        ]);
        row.ActualConfiguration.Should().Be(AzurePolicyBaselineCompliance.Unknown);
        row.Dependencies.Status.Should().Be(AzurePolicyBaselineDependencyStatus.Unknown);
        row.ObservedAssignments.Should().BeEmpty();

        var stale = AzurePolicyBaselineAssessment.Assess(Package([Resource(Storage, new { allowSharedKeyAccess = false })],
            assignments: [Assignment(Scope)], states: [State(Scope)]), AssessmentTime.AddDays(2));
        stale.PackageEvidenceFresh.Should().BeFalse();
        stale.Assessments.Should().OnlyContain(a => a.ActualConfiguration == AzurePolicyBaselineCompliance.Unknown
            && a.ObservedAssignments.Count == 0);
    }

    [Fact]
    public void Reports_observed_legacy_tls_and_public_network_dependencies()
    {
        var package = Package([Resource(Storage, new { }), Resource(Vault, new { })], dependencies:
        [
            Dependency(Storage, "storageBlob", tlsVersion: "TLS1_1"),
            Dependency(Vault, "keyVault", networkPath: "PublicNetworkRequired"),
        ]);
        var rows = AzurePolicyBaselineAssessment.Assess(package, AssessmentTime).Assessments;
        rows.Single(a => a.Control == AzurePolicyBaselineControl.StorageMinimumTls)
            .Dependencies.Signals.Should().Equal(AzurePolicyBaselineDependencySignal.LegacyTls);
        rows.Single(a => a.Control == AzurePolicyBaselineControl.KeyVaultPublicNetwork)
            .Dependencies.Status.Should().Be(AzurePolicyBaselineDependencyStatus.ObservedConflict);
    }

    private static AzurePolicyBaselineResourceAssessment AssessStorage(object? properties = null,
        object[]? assignments = null, object[]? normalized = null, object[]? states = null, object[]? dependencies = null,
        object[]? enrollments = null, object[]? exemptions = null, string? location = null) =>
        AzurePolicyBaselineAssessment.Assess(Package([Resource(Storage, properties ?? new { allowSharedKeyAccess = true }, location)],
            assignments, normalized, states, dependencies, enrollments, exemptions), AssessmentTime)
            .Assessments.Single(a => a.Control == AzurePolicyBaselineControl.StorageSharedKey);

    private static object Resource(string id, object properties, string? location = null) => new
    {
        resourceId = id,
        resourceType = id == Vault ? "Microsoft.KeyVault/vaults" : "Microsoft.Storage/storageAccounts",
        name = id == Vault ? "vault" : "store",
        location,
        properties,
    };

    private static string AssignmentId(string scope) => scope + "/providers/Microsoft.Authorization/policyAssignments/baseline";

    private static object Normalized(string scope, string definition = SharedKey) =>
        new { scope, assignmentId = AssignmentId(scope), policyDefinitionId = definition };

    private static object Assignment(string scope, string? effect = "Deny", string mode = "Default",
        string definition = SharedKey, string[]? notScopes = null, string? minimumTls = null, object? selectors = null)
    {
        Dictionary<string, object> parameters = [];
        if (effect is not null)
            parameters["effect"] = new { value = effect };
        if (minimumTls is not null)
            parameters["minimumTlsVersion"] = new { value = minimumTls };

        return new
        {
            id = AssignmentId(scope),
            properties = new { scope, policyDefinitionId = definition, enforcementMode = mode, parameters, notScopes,
                resourceSelectors = selectors },
        };
    }

    private static object State(string scope, string effect = "Deny", string compliance = "NonCompliant",
        string resource = Storage, string timestamp = StateTime, string definition = SharedKey,
        string? set = null, string? reference = null) => new
    {
        timestamp, resourceId = resource, policyAssignmentScope = scope, policyAssignmentId = AssignmentId(scope),
        policyDefinitionId = definition, policySetDefinitionId = set, policyDefinitionReferenceId = reference,
        complianceState = compliance, policyDefinitionAction = effect,
    };

    private static object Link(string scope, string assignmentScope, string kind, string reference, string? expiresOn = null,
        object? selectors = null) =>
        new
        {
            id = scope + "/providers/Microsoft.Authorization/" + kind + "/change",
            properties = new { policyAssignmentId = AssignmentId(assignmentScope), policyDefinitionReferenceIds = new[] { reference },
                expiresOn, resourceSelectors = selectors },
        };

    private static object Selectors(string kind, string value) => new[] { new { selectors = new[] { new { kind, @in = new[] { value } } } } };

    private static object Dependency(string target, string kind, string? authenticationType = null,
        string? tlsVersion = null, string? networkPath = null, string end = StateTime, string status = "Succeeded") => new
    {
        sourcePrincipalId = "workload", targetArmId = target, observationKind = kind, operationClass = "read",
        collectionStatus = status, eventCount = 1, windowStartUtc = "2026-11-28T12:00:00Z", windowEndUtc = end,
        authenticationType, tlsVersion, networkPath,
    };

    private static byte[] Package(object[] resources, object[]? assignments = null, object[]? normalized = null,
        object[]? states = null, object[]? dependencies = null, object[]? enrollments = null, object[]? exemptions = null)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            Write("manifest.json", new
            {
                schemaVersion = 2, scriptVersion = "policy-test", collectionTimestamp = Captured,
                subscriptionId = Subscription, scope = Scope, switchesUsed = Array.Empty<string>(), azModuleVersion = "test",
            });
            Write("resources.json", resources);
            if (normalized is not null)
                Write("policy-assignments.json", normalized);
            if (assignments is not null || exemptions is not null || enrollments is not null)
                Write("policy.json", new { policyAssignments = assignments, policyExemptions = exemptions, policyEnrollments = enrollments });
            if (states is not null)
                Write("policy-compliance.json", new
                {
                    policyComplianceSchemaVersion = 1, collectionTimestampUtc = Captured, scope = Scope, records = states,
                });
            if (dependencies is not null)
                Write("dependency-observations.json", dependencies);

            void Write(string name, object content)
            {
                using Stream entry = archive.CreateEntry(name).Open();
                JsonSerializer.Serialize(entry, content);
            }
        }
        return stream.ToArray();
    }
}
