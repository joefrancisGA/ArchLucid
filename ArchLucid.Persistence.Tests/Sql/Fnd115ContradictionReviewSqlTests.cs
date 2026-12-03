using ArchLucid.Core.Analysis;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.IntegrationOutbox;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Tests.Sql;

[Collection(nameof(SqlServerDisposablePersistenceCollection))]
[Trait("Category", "SqlServerContainer")]
[Trait("Category", SqlServerDisposablePersistenceFixture.Category)]
public sealed class Fnd115ContradictionReviewSqlTests(SqlServerDisposablePersistenceFixture fixture)
{
    [SkippableFact]
    public async Task Only_case_linked_citations_are_appended_and_neither_disposition_becomes_proof()
    {
        Skip.IfNot(fixture.IsSqlServerAvailable, SqlServerPersistenceFixture.SqlServerUnavailableSkipReason);
        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(90));
        CancellationToken ct = budget.Token;
        SqlConnectionFactory factory = new(fixture.ConnectionString);
        DapperCoverageEngineeringRepository repository = new(factory, new DapperIntegrationEventOutboxRepository(factory));
        ProjectScopeKey scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        ProjectScopeKey otherProject = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, Guid.NewGuid());
        DateTime at = new(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);
        const string reviewer = "jwt:fnd115-disposable-sql-reviewer";
        const string rationale = "Both captures are credible. The safer interim disposition is advisory.";
        const string unresolvedRationale = "The same pinned evidence still leaves the effective value unresolved.";

        // Supply machine signals through the live repository rather than seeding the review tables.
        CoverageEngineeringSignal linked = Signal(new string('a', 64), at);
        CoverageEngineeringSignal anotherCase = Signal(new string('b', 64), at);
        CoverageEngineeringSignal anotherProject = Signal(linked.SubjectKey, at);
        await repository.ObserveAsync(scope, linked, ct);
        await repository.ObserveAsync(scope, anotherCase, ct);
        await repository.ObserveAsync(otherProject, anotherProject, ct);
        CoverageEngineeringCase item = Assert.Single(await repository.ListCasesAsync(scope, ct),
            candidate => candidate.SubjectKey == linked.SubjectKey);
        Assert.Equal("open", item.Status);
        CoverageEngineeringImpact original = Assert.Single(await repository.ListImpactsAsync(scope, item.CaseId, ct));
        Assert.Equal(linked.AssessmentId, original.AssessmentId);
        Assert.Equal(linked.EvidenceArtifactId, original.EvidenceArtifactId);
        Assert.Equal(item.CaseId, await repository.FindOpenContradictionCaseIdAsync(scope, linked.SubjectKey,
            linked.Product, linked.AssessmentId, linked.EvidenceArtifactId, ct));
        Assert.Null(await repository.FindOpenContradictionCaseIdAsync(scope, linked.SubjectKey,
            linked.Product, linked.AssessmentId, anotherCase.EvidenceArtifactId, ct));
        Assert.Null(await repository.FindOpenContradictionCaseIdAsync(scope, linked.SubjectKey,
            linked.Product, anotherCase.AssessmentId, anotherCase.EvidenceArtifactId, ct));
        Assert.Null(await repository.FindOpenContradictionCaseIdAsync(scope, anotherCase.SubjectKey,
            linked.Product, linked.AssessmentId, linked.EvidenceArtifactId, ct));
        Assert.Null(await repository.FindOpenContradictionCaseIdAsync(scope, linked.SubjectKey,
            "securenow", linked.AssessmentId, linked.EvidenceArtifactId, ct));
        Assert.Null(await repository.FindOpenContradictionCaseIdAsync(otherProject, linked.SubjectKey,
            linked.Product, linked.AssessmentId, linked.EvidenceArtifactId, ct));
        ProjectScopeKey otherTenant = ProjectScopeKey.Create(Guid.NewGuid(), scope.WorkspaceId, scope.ProjectId);
        Assert.Null(await repository.FindOpenContradictionCaseIdAsync(otherTenant, linked.SubjectKey,
            linked.Product, linked.AssessmentId, linked.EvidenceArtifactId, ct));
        CoverageEngineeringMetrics before = await repository.GetMetricsAsync(scope, ct);
        Assert.Equal(new CoverageEngineeringMetrics(2, 0, 2, 0), before);

        CoverageEngineeringReview judgment = new(null, CoverageEngineeringReviewPolicy.ExpertJudgment, null, linked.AssessmentId, rationale);
        DateTime reviewedAt = at.AddMinutes(1);
        Assert.False(await repository.ReviewAsync(scope, item.CaseId, reviewer, judgment with { Rationale = " " }, reviewedAt, ct));
        Assert.False(await repository.ReviewAsync(scope, item.CaseId, reviewer,
            judgment with { ProofAssessmentId = anotherCase.AssessmentId }, reviewedAt, ct));
        Assert.False(await repository.ReviewAsync(scope, item.CaseId, reviewer,
            judgment with { ProofAssessmentId = anotherProject.AssessmentId }, reviewedAt, ct));
        Assert.False(await repository.ReviewAsync(otherProject, item.CaseId, reviewer, judgment, reviewedAt, ct));
        Assert.False(await repository.ReviewAsync(scope, item.CaseId, reviewer,
            judgment with { Code = "support_verified", FixtureDigest = new string('c', 64) }, reviewedAt, ct));

        await using SqlConnection connection = await factory.CreateOpenConnectionAsync(ct);
        var key = new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, item.CaseId };
        const string history = """
            SELECT ReviewCode, ReviewerId, Rationale, ProofAssessmentId, FixtureDigest
            FROM dbo.CoverageEngineeringReviews
            WHERE TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId AND CaseId = @CaseId
            ORDER BY RecordedUtc, ReviewId;
            """;
        Assert.Empty(await connection.QueryAsync<ReviewEntry>(new CommandDefinition(history, key, cancellationToken: ct)));
        Assert.Equal("open", Assert.Single(await repository.ListCasesAsync(scope, ct),
            candidate => candidate.CaseId == item.CaseId).Status);

        Assert.True(await repository.ReviewAsync(scope, item.CaseId, reviewer, judgment, reviewedAt, ct));
        await AssertStillUnverifiedAsync(CoverageEngineeringReviewPolicy.ExpertJudgment);
        CoverageEngineeringReview unresolved = judgment with { Code = "unresolved", Rationale = unresolvedRationale };
        Assert.False(await repository.ReviewAsync(scope, item.CaseId, reviewer,
            unresolved with { ProofAssessmentId = anotherCase.AssessmentId }, reviewedAt.AddMinutes(1), ct));
        Assert.True(await repository.ReviewAsync(scope, item.CaseId, reviewer, unresolved, reviewedAt.AddMinutes(1), ct));
        await AssertStillUnverifiedAsync("unresolved");

        var entries = await connection.QueryAsync<ReviewEntry>(new CommandDefinition(history, key, cancellationToken: ct));
        Assert.Collection(entries,
            entry => Assert.Equal(new ReviewEntry(CoverageEngineeringReviewPolicy.ExpertJudgment, reviewer, rationale, linked.AssessmentId, null), entry),
            entry => Assert.Equal(new ReviewEntry("unresolved", reviewer, unresolvedRationale, linked.AssessmentId, null), entry));

        async Task AssertStillUnverifiedAsync(string disposition)
        {
            CoverageEngineeringCase saved = Assert.Single(await repository.ListCasesAsync(scope, ct),
                candidate => candidate.CaseId == item.CaseId);
            Assert.Equal("triaged", saved.Status);
            Assert.Equal(disposition, saved.ReviewCode);
            Assert.Equal(reviewer, saved.ReviewerId);
            Assert.Null(saved.ProofAssessmentId);
            Assert.Null(saved.ProofDimension);
            Assert.Null(saved.FixtureDigest);
            Assert.Null(saved.VerifiedAssessmentId);
            Assert.Equal(before, await repository.GetMetricsAsync(scope, ct));
            Assert.Equal(original, Assert.Single(await repository.ListImpactsAsync(scope, item.CaseId, ct)));
        }
    }

    private static CoverageEngineeringSignal Signal(string subject, DateTime observedUtc) =>
        new(subject, "authority", "microsoft.storage/storageaccounts", CoverageEngineeringSignalPolicy.ContradictionDimension,
            null, CoverageEngineeringSignalPolicy.UnresolvedContradiction, 3, "synthetic", Guid.NewGuid(), Guid.NewGuid(),
            observedUtc, TriageSeverity: 3);

    private sealed record ReviewEntry(string ReviewCode, string ReviewerId, string Rationale, Guid? ProofAssessmentId, string? FixtureDigest);
}
