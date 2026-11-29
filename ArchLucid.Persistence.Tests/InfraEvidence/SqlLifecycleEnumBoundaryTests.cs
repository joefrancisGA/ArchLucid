using ArchLucid.Contracts.Common;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scim.Models;
using ArchLucid.Core.SecureNow;
using ArchLucid.Core.Tenancy;
using ArchLucid.Persistence.Architecture;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Scim;
using ArchLucid.Persistence.SecureNow;
using ArchLucid.Persistence.Tenancy;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Persistence")]
public sealed class SqlLifecycleEnumBoundaryTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(42)]
    public void Missing_or_undefined_required_remediation_fields_fail_materialization(int? invalid)
    {
        Assert.Throws<InvalidDataException>(() => SqlRemediationWaveRepository.MapWave(new() { Status = invalid }));
        Assert.Throws<InvalidDataException>(() => SqlRemediationPatternRepository.MapVersion(new() { Status = invalid, AutomationLevel = 0 }));
        Assert.Throws<InvalidDataException>(() => SqlRemediationPatternRepository.MapVersion(new() { Status = 0, AutomationLevel = invalid }));
        Assert.Throws<InvalidDataException>(() => SqlRemediationInstanceRepository.MapInstance(new() { Status = invalid, AutomationLevel = 0 }));
        Assert.Throws<InvalidDataException>(() => SqlRemediationInstanceRepository.MapInstance(new() { Status = 0, AutomationLevel = invalid }));
        Assert.Throws<InvalidDataException>(() => SqlRemediationInstanceRepository.MapEvidence(new() { Phase = invalid }));
        Assert.Throws<InvalidDataException>(() => SqlRemediationInstanceRepository.ReadCountStatus(invalid));
        Assert.Throws<InvalidDataException>(() => SqlRemediationPatternMatchRepository.MapMatchResult(new() { MatchKind = invalid, MatchSource = 0 }));
        Assert.Throws<InvalidDataException>(() => SqlRemediationPatternMatchRepository.MapMatchResult(new() { MatchKind = 0, MatchSource = invalid }));
        Assert.Throws<InvalidDataException>(() => SqlRemediationPatternMatchRepository.MapConflict(new() { ConflictType = invalid }));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(42)]
    public void Finding_state_and_provider_do_not_fabricate_a_record(int? invalid)
    {
        Assert.Throws<InvalidDataException>(() => SqlOperationalSecurityFindingRepository.MapFinding(new() { Provider = invalid, Status = 0 }));
        Assert.Throws<InvalidDataException>(() => SqlOperationalSecurityFindingRepository.MapFinding(new() { Provider = 1, Status = invalid }));
        Assert.Throws<InvalidDataException>(() => SqlOperationalSecurityFindingRepository.MapObservation(new() { Status = invalid }));
    }

    [Fact]
    public void Explicit_remediation_and_finding_values_retain_their_meaning()
    {
        Assert.Equal(RemediationWaveStatus.Draft, SqlRemediationWaveRepository.MapWave(new() { Status = 0 }).Status);
        var pattern = SqlRemediationPatternRepository.MapVersion(new() { Status = 2, AutomationLevel = 0 });
        Assert.Equal(RemediationPatternStatus.Approved, pattern.Status);
        Assert.Equal(RemediationAutomationLevel.Manual, pattern.AutomationLevel);
        Assert.Null(pattern.MatchProvider);
        Assert.Equal(CloudProvider.Aws, SqlRemediationPatternRepository.MapVersion(
            new() { Status = 0, AutomationLevel = 0, MatchProvider = 2 }).MatchProvider);
        Assert.Throws<InvalidDataException>(() => SqlRemediationPatternRepository.MapVersion(
            new() { Status = 0, AutomationLevel = 0, MatchProvider = 42 }));
        Assert.Equal(RemediationInstanceStatus.Verified, SqlRemediationInstanceRepository.MapInstance(
            new() { Status = 6, AutomationLevel = 0 }).Status);
        Assert.Equal(RemediationEvidencePhase.Before, SqlRemediationInstanceRepository.MapEvidence(new() { Phase = 0 }).Phase);
        Assert.Equal("Closed", SqlRemediationInstanceRepository.ReadCountStatus(8));
        var match = SqlRemediationPatternMatchRepository.MapMatchResult(new() { MatchKind = 0, MatchSource = 1 });
        Assert.Equal(RemediationPatternMatchKind.ExactMatch, match.MatchKind);
        Assert.Equal(RemediationPatternMatchSource.AIProposed, match.MatchSource);
        Assert.Equal(RemediationPatternMatchConflictType.VersionSkew,
            SqlRemediationPatternMatchRepository.MapConflict(new() { ConflictType = 2 }).ConflictType);
        var finding = SqlOperationalSecurityFindingRepository.MapFinding(new() { Provider = 1, Status = 0 });
        Assert.Equal(CloudProvider.Azure, finding.Provider);
        Assert.Equal(OperationalSecurityFindingStatus.Open, finding.Status);
        Assert.Equal(OperationalSecurityFindingStatus.Closed,
            SqlOperationalSecurityFindingRepository.MapObservation(new() { Status = 2 }).Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(42)]
    public void Tenant_binding_requires_an_explicit_declared_state(int? invalid)
    {
        byte? stored = invalid.HasValue ? checked((byte)invalid.Value) : null;
        Assert.Throws<InvalidDataException>(() => new DapperTenantDatabaseBindingRepository.BindingRow { ProvisioningState = stored }.ToRecord());
        Assert.Equal(TenantDatabaseProvisioningState.Active,
            new DapperTenantDatabaseBindingRepository.BindingRow { ProvisioningState = 1 }.ToRecord().ProvisioningState);
    }

    [Fact]
    public void Scim_legacy_absence_is_unknown_not_manual_or_group_authority()
    {
        Assert.Equal(ScimResolvedRoleOrigin.Unknown, new DapperScimUserRepository.UserRow().ToRecord().ResolvedRoleOrigin);
        Assert.Equal(ScimResolvedRoleOrigin.Manual, new DapperScimUserRepository.UserRow { ResolvedRoleOrigin = 1 }.ToRecord().ResolvedRoleOrigin);
        Assert.Throws<InvalidDataException>(() => new DapperScimUserRepository.UserRow { ResolvedRoleOrigin = 42 }.ToRecord());
    }

    [Theory]
    [InlineData(null)]
    [InlineData(42)]
    public void Corrupt_runtime_statuses_use_existing_conservative_modes(int? invalid)
    {
        byte? stored = invalid.HasValue ? checked((byte)invalid.Value) : null;
        Assert.Equal(CollectionRunStatus.Failed, new SqlCollectionRunRepository.CollectionRunRow { Status = invalid }.ToModel().Status);
        Assert.Equal(CollectionRunStatus.Running, new SqlCollectionRunRepository.CollectionRunRow { Status = 0 }.ToModel().Status);
        Assert.Equal(QuickScanSafetyOperationalMode.EmergencyDisabled,
            DapperQuickScanSafetyOperationalStateStore.Map(new() { Mode = stored }).Mode);
        Assert.Equal(QuickScanSafetyOperationalMode.Normal,
            DapperQuickScanSafetyOperationalStateStore.Map(new() { Mode = 0 }).Mode);
    }
}
