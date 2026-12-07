using ArchLucid.AgentRuntime;
using ArchLucid.Application.Ask;
using ArchLucid.Application.Common;
using ArchLucid.Core.Ask;
using ArchLucid.Core.Conversation;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.Ask;
using ArchLucid.Host.Core.Services.Ask;
using ArchLucid.Core.Manifest;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Queries;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Host.Core.Tests.Ask;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AskServiceAskAboutFindingTests
{
    [Fact]
    public async Task AskAboutFindingAsync_returns_parsed_response()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Guid runId = Guid.NewGuid();
        Guid findingId = Guid.NewGuid();
        ConversationThread thread = new()
        {
            ThreadId = Guid.NewGuid(),
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            RunId = runId,
        };

        Mock<IConversationService> conversationService = new();
        conversationService
            .Setup(c => c.GetOrCreateThreadAsync(
                null,
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                runId,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(thread);
        conversationService
            .Setup(c => c.GetVerifiedAskHistoryAsync(It.IsAny<ScopeContext>(), thread.ThreadId, It.IsAny<int>(),
                It.IsAny<string>(), It.IsAny<IReadOnlySet<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        Mock<IFindingInspectReadRepository> findingRepository = new();
        findingRepository
            .Setup(r => r.GetRunIdByFindingIdAsync(scope, findingId.ToString("N"), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid?)runId);
        findingRepository
            .Setup(r => r.GetInspectAsync(scope, findingId.ToString("N"), It.IsAny<CancellationToken>(),
                It.Is<FindingInspectReadOptions>(o => o.ExpectedRunId == runId)))
            .ReturnsAsync(new Contracts.Findings.FindingInspectResponse
            {
                FindingId = Guid.NewGuid().ToString("N"),
                RunId = runId,
                Severity = Contracts.Findings.FindingSeverity.Warning,
                Evidence =
                [
                    new Contracts.Findings.FindingInspectEvidenceItem { Excerpt = "evidence-line" }
                ]
            });

        ManifestDocument goldenManifest = new()
        {
            RunId = runId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            ManifestId = Guid.NewGuid(),
        };
        AskSealedManifestTestSupport.ApplySealedManifestDefaults(goldenManifest);

        Mock<IAuthorityQueryService> authority = new();
        authority
            .Setup(query => query.GetRunDetailForManifestCompareAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto { GoldenManifest = goldenManifest });

        Mock<IAgentCompletionClient> llm = new();
        llm.Setup(c => c.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(), null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync("""
                          {
                            "answer": "Use private endpoint.",
                            "referencedDecisions": [],
                            "referencedFindings": ["finding-1"],
                            "referencedArtifacts": []
                          }
                          """);

        Mock<IFindingAskConversationPersistService> findingAskPersist = new();
        findingAskPersist
            .Setup(p => p.PersistAssistantTurnWithRequiredAuditAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IActorContext> actor = new();
        actor.Setup(a => a.GetActor()).Returns("operator@test");

        AskService sut = AskServiceTestFactory.Create(
            llm: llm.Object,
            conversationService: conversationService.Object,
            findingInspectReadRepository: findingRepository.Object,
            query: authority.Object,
            findingAskConversationPersistService: findingAskPersist.Object,
            actorContext: actor.Object);

        AskResponse response = await sut.AskAboutFindingAsync(
            new FindingAskRequest
            {
                FindingId = findingId,
                Question = "How do I fix this?"
            },
            scope,
            CancellationToken.None);

        response.ThreadId.Should().Be(thread.ThreadId);
        response.Answer.Should().Be("Use private endpoint.");
        response.ReferencedFindings.Should().Contain("finding-1");

        findingAskPersist.Verify(
            p => p.PersistAssistantTurnWithRequiredAuditAsync(
                scope,
                "operator@test",
                findingId.ToString("N"),
                runId,
                thread.ThreadId,
                "Use private endpoint.",
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
