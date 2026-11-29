using System.Text.Json;

using ArchLucid.Application.Replay.Historical;
using ArchLucid.Application.Replay.Historical.Campaigns;
using ArchLucid.Application.Replay.Historical.Execution;

using static ArchLucid.Application.Replay.Historical.Execution.RecordedReplayRecipe;
using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;
using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;
using static ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalCampaign;

namespace ArchLucid.Application.Tests.Replay.Campaigns;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SelectiveHistoricalReplayTests
{
    [Theory]
    [InlineData("match")]
    [InlineData("disagreement")]
    [InlineData("erased")]
    [InlineData("revoked")]
    [InlineData("unapproved")]
    public async Task Verified_pins_and_an_uncached_control_are_required_before_any_corrected_output_is_released(string test)
    {
        var f = new RecordedHistoricalReplayTests.Fixture(HistoricalReplayProduct.ArchLucid,
            HistoricalReplayMode.RecordedRaw, withTool: true);
        var correction = NewCorrection(f.Approval);
        using var ct = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var service = f.Service(correction: test == "unapproved" ? null : correction);
        int count = 0;
        f.OnExecute = input =>
        {
            count++;
            Assert.Equal(f.Descriptor.RecordedUtc, input.RecordedUtc);
            if (count == 1)
            {
                Assert.Contains("checkpoint:" + AgentStage, input.Inputs.Keys);
                Assert.Contains("checkpoint:" + ToolStage, input.Inputs.Keys);
                Assert.DoesNotContain("raw", input.Inputs.Keys);
                Assert.DoesNotContain("typed", input.Inputs.Keys);
                Assert.DoesNotContain("tool", input.Inputs.Keys);
                f.Authorized = test != "revoked";
                return f.ExpectedOutput;
            }

            Assert.Contains("raw", input.Inputs.Keys);
            Assert.Contains("typed", input.Inputs.Keys);
            Assert.Contains("tool", input.Inputs.Keys);
            Assert.DoesNotContain(input.Inputs.Keys, key => key.StartsWith("checkpoint:", StringComparison.Ordinal));
            return test == "disagreement"
                ? f.ExpectedOutput with { Final = JsonSerializer.SerializeToElement(new { independentDifference = true }) }
                : f.ExpectedOutput;
        };

        if (test == "erased")
            f.CommittedErased = true;

        var source = new IHistoricalCampaignAuthority.SourceEvidence(f.Trust, f.Descriptor, f.Grant, f.GovernedReader(),
            correction, new Dictionary<string, string>());
        var result = await service.RevalidateAsync(source, new([AuthorityStage], [AgentStage, ToolStage]), null, ct.Token);

        Assert.Equal(test switch
        {
            "match" => RecordedReplayOutcome.SelectiveVerified,
            "disagreement" => RecordedReplayOutcome.SelectiveDisagreed,
            "erased" => RecordedReplayOutcome.Unavailable,
            _ => RecordedReplayOutcome.Rejected
        }, result.Outcome);
        Assert.Equal(test is "match" or "disagreement" ? 2 : test == "revoked" ? 1 : 0, count);
        Assert.Equal(test == "match", result.VerifiedOutput is not null);
        if (test == "match")
        {
            Assert.True(await result.CanPublish!(ct.Token));
            f.CommittedErased = true;
            Assert.False(await result.CanPublish!(ct.Token));
        }
    }

    [Theory]
    [InlineData("valid")]
    [InlineData("unknown_checkpoint")]
    [InlineData("unexpected_stage")]
    [InlineData("model_change")]
    public void Selective_plan_requires_an_exact_map_and_known_unaffected_upstreams(string test)
    {
        var f = new RecordedHistoricalReplayTests.Fixture(HistoricalReplayProduct.ArchLucid);
        var item = new Item(Guid.NewGuid(), Product.Authority, f.Grant.Run.RunId, ImpactState.ConfirmedExposure,
            new(false, false, null),
            test switch { "unexpected_stage" => ["unknown"], "model_change" => ["agent"], _ => ["authority"] },
            test == "unknown_checkpoint" ? [] : ["agent"], false);
        var map = new Dictionary<string, string> { [AgentStage] = "agent", [AuthorityStage] = "authority" };
        var result = SelectiveStagePlan.Build(item, f.Descriptor, map);

        if (test == "valid")
        {
            Assert.NotNull(result);
            Assert.Equal([AuthorityStage], result.Recomputed);
            Assert.Equal([AgentStage], result.Reused);
        }
        else
            Assert.Null(result);
    }

    [SkippableTheory]
    [InlineData(HistoricalReplayMode.RecordedTyped)]
    [InlineData(HistoricalReplayMode.RecordedRaw)]
    public async Task Real_worker_matches_uncached_execution_after_reusing_exact_checkpoint_bytes(HistoricalReplayMode mode)
    {
        var dll = Environment.GetEnvironmentVariable("FND095_TEST_WORKER_DLL");
        var image = Environment.GetEnvironmentVariable("FND095_TEST_IMAGE");
        Skip.If(dll is null && image is null, "Requires the isolated worker or a local network namespace.");
        var f = new RecordedHistoricalReplayTests.Fixture(HistoricalReplayProduct.ArchLucid, mode, image, withTool: true);
        var correction = NewCorrection(f.Approval) with { ImageId = f.Approval.ImageId };
        var source = new IHistoricalCampaignAuthority.SourceEvidence(f.Trust, f.Descriptor, f.Grant, f.GovernedReader(),
            correction, new Dictionary<string, string>());
        IRecordedReplayWorker worker = dll is null ? new IsolatedRecordedReplayWorker()
            : new RecordedReplayWorkerIntegrationTests.NamespaceWorker(dll);
        using var time = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var result = await f.Service(worker, correction: correction).RevalidateAsync(source,
            new([AuthorityStage], [AgentStage, ToolStage]), null, time.Token);
        Assert.Equal(RecordedReplayOutcome.SelectiveVerified, result.Outcome);
        Assert.True(JsonElement.DeepEquals(f.ExpectedOutput.Final, result.VerifiedOutput!.Final));
    }

    internal static RecordedReplayImage NewCorrection(RecordedReplayImage source) =>
        source with { ImageId = "sha256:" + new string('b', 64), Versions = source.Versions with { EngineBuild = "corrected" } };
}
