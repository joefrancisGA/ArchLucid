using ArchLucid.Application.InfraEvidence.EvidenceContradictions;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Findings;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Configuration;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class EvidenceContradictionRetentionWorkPlannerTests
{
    [Fact]
    public async Task TryEnqueueForAuthorityRun_enqueues_sample_work_when_run_matches_configured_sample_id()
    {
        Guid runId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var run = new RunRecord
        {
            RunId = runId,
            TenantId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            WorkspaceId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
            ScopeProjectId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
        };
        var ledger = new HeldCheckLedger();
        FindingAnalysisContext context = new()
        {
            RunId = runId,
            ContextSnapshotId = Guid.Parse("55555555-5555-5555-5555-555555555555"),
            ContextCanonicalFingerprint = new string('a', 64),
            HeldCheckLedger = ledger,
        };
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [EvidenceContradictionRetentionWorkPlanner.SampleRunIdKey] = runId.ToString("D"),
            })
            .Build();
        var sut = new EvidenceContradictionRetentionWorkPlanner(configuration);

        await sut.TryEnqueueForAuthorityRunAsync(run, context, CancellationToken.None);

        Assert.Single(ledger.DrainEvidenceContradictionRetentionWork());
    }

    [Fact]
    public async Task TryEnqueueForAuthorityRun_does_not_synthesize_receipts_for_legacy_material_run_list()
    {
        var run = new RunRecord
        {
            RunId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ScopeProjectId = Guid.NewGuid(),
        };
        var ledger = new HeldCheckLedger();
        FindingAnalysisContext context = new()
        {
            RunId = run.RunId,
            ContextCanonicalFingerprint = new string('b', 64),
            HeldCheckLedger = ledger,
        };
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AnalysisExecution:EvidenceContradictionRetentionMaterialRunIds"] = run.RunId.ToString("D"),
        }).Build();
        var sut = new EvidenceContradictionRetentionWorkPlanner(configuration);

        await sut.TryEnqueueForAuthorityRunAsync(run, context, CancellationToken.None);

        Assert.Empty(ledger.DrainEvidenceContradictionRetentionWork());
    }

    [Theory]
    [InlineData("exact")]
    [InlineData("foreign-assessment")]
    [InlineData("same-source")]
    [InlineData("same-receipt")]
    [InlineData("same-value")]
    [InlineData("low-materiality")]
    [InlineData("unverified")]
    [InlineData("stale")]
    public async Task Current_independent_material_observations_queue_without_a_configured_run(string variant)
    {
        var run = new RunRecord { RunId = Guid.NewGuid(), TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ScopeProjectId = Guid.NewGuid() };
        var ledger = new HeldCheckLedger();
        FindingAnalysisContext context = new()
        {
            RunId = run.RunId, ContextSnapshotId = Guid.NewGuid(), ContextCanonicalFingerprint = new string('a', 64), HeldCheckLedger = ledger,
        };
        var source = new Source(variant);
        var sut = new EvidenceContradictionRetentionWorkPlanner(new ConfigurationBuilder().Build(), [source]);

        await sut.TryEnqueueForAuthorityRunAsync(run, context, CancellationToken.None);
        var queued = ledger.DrainEvidenceContradictionRetentionWork();
        if (variant != "exact")
        {
            Assert.Empty(queued);
            return;
        }

        var accepted = Assert.IsType<EvidenceContradictionRetentionWorkItem>(Assert.Single(queued));
        Assert.Equal(run.RunId, accepted.Pin.AssessmentId);
        Assert.Equal(run.ScopeProjectId, accepted.Pin.Binding.Scope.Project.ProjectId);
        Assert.Equal(context.ContextSnapshotId, accepted.Pin.EvidenceArtifactId);
        Assert.Equal(2, accepted.Evidence.Select(row => row.Assertion.EvidenceReference).Distinct().Count());
    }

    private sealed class Source(string variant) : IAuthorityContradictionObservationSource
    {
        public Task<IReadOnlyList<EvidenceContradictionRetentionWorkItem>> ReadAsync(
            EvidenceContradictionReporter.EvidencePin expected, CancellationToken cancellationToken)
        {
            var work = EvidenceContradictionRetentionAuthoritySample.TryCreate(expected.Binding.Scope.Project,
                expected.AssessmentId, expected.EvidenceArtifactId, expected.Binding.EvidenceFingerprint)!;
            var alternative = work.Evidence[1].Assertion;
            var original = work.Evidence[0].Assertion;
            work = variant switch
            {
                "foreign-assessment" => work with { Pin = work.Pin with { AssessmentId = Guid.NewGuid() } },
                "low-materiality" => work with { PlausibleSeverity = FindingSeverity.Info, Materiality = ConsequenceMateriality.Limited },
                "same-source" => Alter(alternative with { Source = original.Source }),
                "same-receipt" => Alter(alternative with { EvidenceReference = original.EvidenceReference }),
                "same-value" => Alter(alternative with { Value = original.Value }),
                "unverified" => Alter(alternative with { CollectionPermissionVerified = false }),
                "stale" => Alter(alternative with { ApplicableUntil = work.Request.Authority.AsOf }),
                _ => work,
            };
            return Task.FromResult<IReadOnlyList<EvidenceContradictionRetentionWorkItem>>([work, work]);

            EvidenceContradictionRetentionWorkItem Alter(ArchLucid.Application.ArchitectureIntelligence.ScopedEvidenceAssertions.Assertion row) =>
                work with { Evidence = [work.Evidence[0], work.Evidence[1] with { Assertion = row }] };
        }
    }
}
