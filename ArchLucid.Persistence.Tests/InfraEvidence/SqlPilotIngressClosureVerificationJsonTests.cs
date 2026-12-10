using ArchLucid.Application.InfraEvidence.PilotIngress;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.PilotIngress;
using ArchLucid.Core.Scoping;
using Dapper;
using FluentAssertions;
using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

/// <summary>
/// FND-202: disposable SQL proof that pilot closure decisions persist on remediation verification JSON
/// and authorize (or block) automatic close reads at the application boundary.
/// </summary>
[Collection(nameof(SqlServerDisposablePersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
[Trait("Category", SqlServerDisposablePersistenceFixture.Category)]
[Trait("Category", "Integration")]
[Trait("FND", "202")]
public sealed class SqlPilotIngressClosureVerificationJsonTests(SqlServerDisposablePersistenceFixture fixture)
{
    [SkippableTheory]
    [InlineData(false, PilotTicketClosureDenialCodes.ProofStale)]
    [InlineData(true, null)]
    public async Task Persisted_verification_json_round_trips_pilot_close_authorization(
        bool automaticClosureAllowed,
        string? expectedDenialWhenBlocked)
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);

        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid instanceId = Guid.NewGuid();
        DateTime now = new(2026, 12, 10, 22, 30, 0, DateTimeKind.Utc);

        PilotTicketClosureDecisionV1 decision = new()
        {
            FindingId = Guid.NewGuid(),
            InstanceId = instanceId,
            AutomaticClosureAllowed = automaticClosureAllowed,
            DenialCode = automaticClosureAllowed ? null : expectedDenialWhenBlocked,
            OperatorMessage = automaticClosureAllowed ? null : "Proof is stale.",
            DecidedUtc = now,
        };

        string verificationJson = PilotIngressVerificationResultJson.Augment(
            """{"passed":true,"failures":[]}""",
            pathAnalysisEvidence: null,
            decision);

        await using SqlConnection connection = new(fixture.ConnectionString);
        await connection.OpenAsync();
        await SeedMinimalVerifiedInstanceAsync(connection, scope, instanceId, verificationJson, now);

        string? storedJson = await connection.ExecuteScalarAsync<string?>(
            "SELECT VerificationResultJson FROM dbo.RemediationInstances WHERE InstanceId = @instanceId",
            new { instanceId });

        storedJson.Should().NotBeNullOrWhiteSpace();
        storedJson.Should().Contain("pilotTicketClosureDecision");

        bool authorized = PilotIngressCloseAuthorization.TryAuthorizeAutomaticClose(storedJson, out string? failure);
        authorized.Should().Be(automaticClosureAllowed);

        if (!automaticClosureAllowed)
            failure.Should().Contain("stale");
    }

    private static async Task SeedMinimalVerifiedInstanceAsync(
        SqlConnection connection,
        ProjectScopeKey scope,
        Guid instanceId,
        string verificationJson,
        DateTime now)
    {
        Guid findingId = Guid.NewGuid();
        Guid patternId = Guid.NewGuid();
        Guid versionId = Guid.NewGuid();

        await connection.ExecuteAsync(
            """
            INSERT INTO dbo.OperationalSecurityFindings
                (FindingId, TenantId, WorkspaceId, ProjectId, Provider, SourceSystem, SourceFindingId,
                 Title, FirstObservedUtc, LastObservedUtc, Status, PayloadHashSha256, CreatedUtc, UpdatedUtc)
            VALUES (@FindingId, @TenantId, @WorkspaceId, @ProjectId, 1,
                    N'fixture', N'source-1', N'Pilot', @Now, @Now, 0, @PayloadHash, @Now, @Now);
            INSERT INTO dbo.RemediationPatterns
                (PatternId, TenantId, PatternKey, DisplayName, CreatedByActorKey, CreatedUtc, UpdatedUtc)
            VALUES (@PatternId, @TenantId, @PatternKey, N'Pilot', N'author', @Now, @Now);
            INSERT INTO dbo.RemediationPatternVersions
                (VersionId, PatternId, TenantId, Version, Status, ControlObjective, ContentJson,
                 AutomationLevel, AuthorActorKey, ApprovedByActorKey, ApprovedUtc, CreatedUtc, UpdatedUtc)
            VALUES (@VersionId, @PatternId, @TenantId, N'1.0.0', 2,
                    N'Pilot', N'{}', 0, N'author', N'approver', @Now, @Now, @Now);
            INSERT INTO dbo.RemediationInstances
                (InstanceId, TenantId, WorkspaceId, ProjectId, FindingId, PatternId,
                 PatternVersionId, PatternKey, FrozenPatternVersion, AutomationLevel,
                 Status, VerificationSnapshotId, VerificationResultJson, VerifiedUtc,
                 CreatedByActorKey, CreatedUtc, UpdatedUtc)
            VALUES (@InstanceId, @TenantId, @WorkspaceId, @ProjectId, @FindingId, @PatternId,
                    @VersionId, @PatternKey, N'1.0.0', 0, @VerifiedStatus, @SnapshotId, @VerificationJson,
                    @Now, N'author', @Now, @Now);
            """,
            new
            {
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                findingId,
                patternId,
                versionId,
                instanceId,
                SnapshotId = Guid.NewGuid(),
                VerificationJson = verificationJson,
                now,
                PayloadHash = Enumerable.Repeat((byte)3, 32).ToArray(),
                PatternKey = "pilot.ingress." + patternId.ToString("N"),
                VerifiedStatus = (int)RemediationInstanceStatus.Verified,
            });
    }
}