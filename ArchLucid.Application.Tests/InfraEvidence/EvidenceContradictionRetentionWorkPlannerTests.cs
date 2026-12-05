using ArchLucid.Application.InfraEvidence.EvidenceContradictions;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Findings;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Configuration;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class EvidenceContradictionRetentionWorkPlannerTests
{
    [Fact]
    public void TryEnqueueForAuthorityRun_enqueues_sample_work_when_run_matches_configured_sample_id()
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

        sut.TryEnqueueForAuthorityRun(run, context);

        Assert.Single(ledger.DrainEvidenceContradictionRetentionWork());
    }

    [Fact]
    public void TryEnqueueForAuthorityRun_skips_when_run_is_not_configured_for_retention()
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
        IConfiguration configuration = new ConfigurationBuilder().Build();
        var sut = new EvidenceContradictionRetentionWorkPlanner(configuration);

        sut.TryEnqueueForAuthorityRun(run, context);

        Assert.Empty(ledger.DrainEvidenceContradictionRetentionWork());
    }
}