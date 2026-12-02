using ArchLucid.AgentRuntime;
using ArchLucid.Application.Drafts;
using ArchLucid.Contracts.Drafts;
using ArchLucid.Core.Configuration;
using ArchLucid.Host.Core.Services.Drafts;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Host.Core.Tests.Services;

[Trait("Category", "Unit")]
public sealed class HostDraftSemanticAdmissionEvaluatorTests
{
    [Theory]
    [InlineData(true, DraftSemanticAdmissionDispositionKind.EvaluatorUnavailable, null)]
    [InlineData(false, DraftSemanticAdmissionDispositionKind.Redirect,
        "Semantic admission is temporarily unavailable. Add more architecture context or retry shortly.")]
    public async Task EvaluateAsync_applies_configured_unavailable_policy_to_unsupported_disposition(
        bool failOpen,
        DraftSemanticAdmissionDispositionKind expected,
        string? expectedReason)
    {
        HostDraftSemanticAdmissionEvaluator evaluator = Create("undetermined", failOpen);

        DraftSemanticAdmissionEvaluation result = await evaluator.EvaluateAsync(new DraftRequestDocument(), CancellationToken.None);

        Assert.Equal(expected, result.Disposition);
        Assert.Equal(expectedReason, result.RedirectReason);
    }

    [Theory]
    [InlineData("admitted", DraftSemanticAdmissionDispositionKind.Admitted)]
    [InlineData("redirect", DraftSemanticAdmissionDispositionKind.Redirect)]
    [InlineData("non_architecture", DraftSemanticAdmissionDispositionKind.NonArchitecture)]
    public async Task EvaluateAsync_preserves_known_model_dispositions(
        string disposition,
        DraftSemanticAdmissionDispositionKind expected)
    {
        HostDraftSemanticAdmissionEvaluator evaluator = Create(disposition, failOpen: true);

        DraftSemanticAdmissionEvaluation result = await evaluator.EvaluateAsync(new DraftRequestDocument(), CancellationToken.None);

        Assert.Equal(expected, result.Disposition);
        Assert.Equal(expected == DraftSemanticAdmissionDispositionKind.Admitted ? null : "Provider reason.", result.RedirectReason);
    }

    private static HostDraftSemanticAdmissionEvaluator Create(string disposition, bool failOpen)
    {
        Mock<IAgentCompletionClient> completion = new();
        completion.Setup(c => c.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(System.Text.Json.JsonSerializer.Serialize(new { disposition, reason = "Provider reason." }));
        Mock<IOptionsMonitor<DraftSemanticAdmissionOptions>> options = new();
        options.Setup(o => o.CurrentValue).Returns(new DraftSemanticAdmissionOptions
        {
            Enabled = true,
            FailOpenOnEvaluatorUnavailable = failOpen,
        });

        return new HostDraftSemanticAdmissionEvaluator(
            completion.Object, options.Object, NullLogger<HostDraftSemanticAdmissionEvaluator>.Instance);
    }
}
