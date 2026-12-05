using ArchLucid.Application.Analysis.ReplayComparison;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class EndToEndReplayComparisonReportComposerTests
{
    [Fact]
    public async Task ComposeAsync_does_not_start_when_cancellation_was_already_requested()
    {
        using CancellationTokenSource source = new();
        source.Cancel();
        int calls = 0;
        EndToEndReplayComparisonReportComposer composer = new([new RecordingSlice(() => calls++)]);

        OperationCanceledException exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => composer.ComposeAsync(CreateContext(), source.Token));

        Assert.Equal(source.Token, exception.CancellationToken);
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task ComposeAsync_does_not_start_later_slices_after_cancellation()
    {
        using CancellationTokenSource source = new();
        int laterCalls = 0;
        EndToEndReplayComparisonReportComposer composer = new(
            [new RecordingSlice(source.Cancel), new RecordingSlice(() => laterCalls++)]);

        OperationCanceledException exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => composer.ComposeAsync(CreateContext(), source.Token));

        Assert.Equal(source.Token, exception.CancellationToken);
        Assert.Equal(0, laterCalls);
    }

    [Fact]
    public async Task ComposeAsync_does_not_return_success_after_the_final_slice_cancels()
    {
        using CancellationTokenSource source = new();
        EndToEndReplayComparisonReportComposer composer = new([new RecordingSlice(source.Cancel)]);

        OperationCanceledException exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => composer.ComposeAsync(CreateContext(), source.Token));

        Assert.Equal(source.Token, exception.CancellationToken);
    }

    [Fact]
    public async Task ComposeAsync_passes_the_original_context_and_token_in_registration_order()
    {
        using CancellationTokenSource source = new();
        List<int> calls = [];
        RecordingSlice first = new(() => calls.Add(1));
        RecordingSlice second = new(() => calls.Add(2));
        ReplayComparisonBuildContext context = CreateContext();
        EndToEndReplayComparisonReportComposer composer = new([first, second]);

        await composer.ComposeAsync(context, source.Token);

        Assert.Equal(new[] { 1, 2 }, calls);
        Assert.Same(context, first.Context);
        Assert.Same(context, second.Context);
        Assert.Equal(source.Token, first.Token);
        Assert.Equal(source.Token, second.Token);
    }

    [Theory]
    [InlineData(false, false, "resolved manifest bodies were not compared")]
    [InlineData(true, false, "resolved manifest comparison found no material changes")]
    [InlineData(true, true, "The resolved manifest changed, but agent outputs were not compared")]
    public async Task Interpret_manifest_version_change_according_to_available_comparison(
        bool compared, bool changed, string expected)
    {
        ReplayComparisonBuildContext context = CreateContext();
        context.Report.RunDiff.ManifestVersionsDiffer = true;
        if (compared)
        {
            context.Report.ManifestDiff = new() { AddedServices = changed ? ["orders-api"] : [] };
        }

        await new ReplayComparisonInterpretationDiffSlice().ApplyAsync(context);

        Assert.Contains(expected, Assert.Single(context.Report.InterpretationNotes));
    }

    private static ReplayComparisonBuildContext CreateContext() => new()
    {
        LeftRunId = "left",
        RightRunId = "right",
        LeftDetail = new(),
        RightDetail = new(),
        LeftExports = [],
        RightExports = [],
        Report = new(),
    };

    private sealed class RecordingSlice(Action apply) : IReplayComparisonDiffSlice
    {
        public ReplayComparisonBuildContext? Context { get; private set; }

        public CancellationToken Token { get; private set; }

        public Task ApplyAsync(ReplayComparisonBuildContext context, CancellationToken cancellationToken = default)
        {
            Context = context;
            Token = cancellationToken;
            apply();
            return Task.CompletedTask;
        }
    }
}
