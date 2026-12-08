using ArchLucid.Core.Integration;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Integrations.GitHub.Tests;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AuthorityRunCompletedGitHubIntegrationEventHandlerTests
{
    [Fact]
    public void EventType_is_authority_run_completed_v1()
    {
        AuthorityRunCompletedGitHubIntegrationEventHandler sut = CreateSut(new Mock<IGitHubCheckRunPublisher>(), new GitHubIntegrationOptions());

        Assert.Equal(IntegrationEventTypes.AuthorityRunCompletedV1, sut.EventType);
    }

    [Fact]
    public async Task HandleAsync_no_ops_when_disabled()
    {
        Mock<IGitHubCheckRunPublisher> publisher = new();
        GitHubIntegrationOptions options = new() { Enabled = false };
        AuthorityRunCompletedGitHubIntegrationEventHandler sut = CreateSut(publisher, options);

        await sut.HandleAsync("{\"SchemaVersion\":1}"u8.ToArray(), CancellationToken.None);

        publisher.Verify(
            p => p.PublishAuthorityRunCompletedAsync(It.IsAny<GitHubAuthorityRunCheckRunRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static AuthorityRunCompletedGitHubIntegrationEventHandler CreateSut(
        Mock<IGitHubCheckRunPublisher> publisher,
        GitHubIntegrationOptions options)
    {
        Mock<IGitHubCheckRunPublisherFactory> factory = new();
        factory.Setup(f => f.Create()).Returns(publisher.Object);

        return new AuthorityRunCompletedGitHubIntegrationEventHandler(
            factory.Object,
            Options.Create(options),
            NullLogger<AuthorityRunCompletedGitHubIntegrationEventHandler>.Instance);
    }
}
