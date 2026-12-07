using ArchLucid.AgentRuntime;
using ArchLucid.Contracts.Drafts;
using ArchLucid.Core.Conversation;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.Ask;
using ArchLucid.Host.Core.Services.Ask;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Conversation;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Host.Core.Tests.Ask;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class DraftIntakeReasoningServiceTests
{
    private readonly ScopeContext _scope = new()
    {
        TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
    };

    [Fact]
    public async Task ReasonAsync_CreatesThread_PersistsOnDraft_AndReturnsAnswer()
    {
        Guid draftId = Guid.Parse("44444444-4444-4444-4444-444444444444");
        Guid threadId = Guid.Parse("55555555-5555-5555-5555-555555555555");

        DraftRequestResponse draft = new()
        {
            DraftId = draftId,
            TenantId = _scope.TenantId,
            WorkspaceId = _scope.WorkspaceId,
            ProjectId = _scope.ProjectId,
            CreatedByUserId = "operator@test",
            Status = DraftRequestStatus.Drafting,
            Document = new DraftRequestDocument
            {
                FreeTextIntent = "Build a compliance workflow for internal analysts.",
            },
        };

        Mock<IDraftRequestRepository> repository = new();
        SetUpAuthorizedDraft(repository, draft);
        repository
            .Setup(r => r.TryBindConversationThreadAsync(draft, threadId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((DraftRequestResponse expected, Guid id, CancellationToken _) =>
            {
                expected.Document.ConversationThreadId = id;
                return expected;
            });

        Mock<IConversationService> conversation = new();
        conversation
            .Setup(static c => c.GetOrCreateThreadAsync(
                null,
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                null,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConversationThread
            {
                ThreadId = threadId,
                TenantId = _scope.TenantId,
                WorkspaceId = _scope.WorkspaceId,
                ProjectId = _scope.ProjectId,
            });
        conversation
            .Setup(c => c.GetVerifiedDraftHistoryAsync(It.IsAny<ScopeContext>(), threadId, It.IsAny<int>(),
                It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<string>(), It.IsAny<IReadOnlySet<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        conversation
            .Setup(c => c.AppendUserMessageAsync(threadId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        conversation
            .Setup(c => c.AppendAssistantMessageAsync(
                threadId,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IAgentCompletionClient> llm = new();
        llm
            .Setup(static c => c.CompleteJsonAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync("""{"answer":"Who are the primary human and machine actors?"}""");

        DraftIntakeReasoningService sut = new(
            repository.Object,
            conversation.Object,
            llm.Object,
            NullLogger<DraftIntakeReasoningService>.Instance,
            CreateAccess(),
            Mock.Of<IConversationThreadRepository>());

        DraftIntakeReasonResponse? result = await sut.ReasonAsync(
            draftId,
            new DraftIntakeReasonRequest { Message = "What should I clarify first?" },
            _scope,
            CancellationToken.None);

        result.Should().NotBeNull();
        result!.ConversationThreadId.Should().Be(threadId);
        result.Answer.Should().Contain("actors");

        repository.Verify(r => r.TryBindConversationThreadAsync(draft, threadId,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ReasonAsync_static_prefix_is_byte_stable_across_volatile_draft_fields()
    {
        const string intentA = "Build a compliance workflow for internal analysts.";
        const string intentB = "Migrate billing ledgers onto Azure SQL.";
        const string messageA = "What should I clarify first about compliance?";
        const string messageB = "Which ledger tables matter for migration?";

        List<string> capturedUserPrompts = [];

        async Task CapturePromptAsync(
            Guid draftId,
            Guid threadId,
            string freeTextIntent,
            string message)
        {
            DraftRequestResponse draft = new()
            {
                DraftId = draftId,
                TenantId = _scope.TenantId,
                WorkspaceId = _scope.WorkspaceId,
                ProjectId = _scope.ProjectId,
                CreatedByUserId = "operator@test",
                Status = DraftRequestStatus.Drafting,
                Document = new DraftRequestDocument
                {
                    FreeTextIntent = freeTextIntent,
                },
            };

            Mock<IDraftRequestRepository> repository = new();
            SetUpAuthorizedDraft(repository, draft);
            repository
                .Setup(r => r.TryBindConversationThreadAsync(draft, threadId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((DraftRequestResponse expected, Guid id, CancellationToken _) =>
                {
                    expected.Document.ConversationThreadId = id;
                    return expected;
                });

            Mock<IConversationService> conversation = new();
            conversation
                .Setup(static c => c.GetOrCreateThreadAsync(
                    null,
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    null,
                    null,
                    null,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ConversationThread
                {
                    ThreadId = threadId,
                    TenantId = _scope.TenantId,
                    WorkspaceId = _scope.WorkspaceId,
                    ProjectId = _scope.ProjectId,
                });
            conversation
                .Setup(c => c.GetVerifiedDraftHistoryAsync(It.IsAny<ScopeContext>(), threadId, It.IsAny<int>(),
                    It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<string>(), It.IsAny<IReadOnlySet<Guid>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);
            conversation
                .Setup(c => c.AppendUserMessageAsync(threadId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            conversation
                .Setup(c => c.AppendAssistantMessageAsync(
                    threadId,
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            Mock<IAgentCompletionClient> llm = new();
            llm
                .Setup(c => c.CompleteJsonAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>(),
                    It.IsAny<float?>(),
                    It.IsAny<CancellationToken>()))
                .Callback<string, string, int?, float?, CancellationToken>(
                    (_, userPrompt, _, _, _) => capturedUserPrompts.Add(userPrompt))
                .ReturnsAsync("""{"answer":"ok"}""");

            DraftIntakeReasoningService sut = new(
                repository.Object,
                conversation.Object,
                llm.Object,
                NullLogger<DraftIntakeReasoningService>.Instance,
                CreateAccess(),
                Mock.Of<IConversationThreadRepository>());

            DraftIntakeReasonResponse? result = await sut.ReasonAsync(
                draftId,
                new DraftIntakeReasonRequest { Message = message },
                _scope,
                CancellationToken.None);

            result.Should().NotBeNull();
        }

        await CapturePromptAsync(
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            intentA,
            messageA);
        await CapturePromptAsync(
            Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
            Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
            intentB,
            messageB);

        capturedUserPrompts.Should().HaveCount(2);
        string first = capturedUserPrompts[0];
        string second = capturedUserPrompts[1];
        string expectedPrefix = AskUserPromptStaticPrefix.IntakeUserPrefix;
        int prefixLength = expectedPrefix.Length;

        first.Should().StartWith(expectedPrefix);
        second.Should().StartWith(expectedPrefix);
        first[..prefixLength].Should().Be(second[..prefixLength]);

        first.IndexOf(intentA, StringComparison.Ordinal)
            .Should()
            .BeGreaterThan(prefixLength);
        first.IndexOf(messageA, StringComparison.Ordinal)
            .Should()
            .BeGreaterThan(prefixLength);
        second.IndexOf(intentB, StringComparison.Ordinal)
            .Should()
            .BeGreaterThan(prefixLength);
        second.IndexOf(messageB, StringComparison.Ordinal)
            .Should()
            .BeGreaterThan(prefixLength);
    }

    [Fact]
    public async Task ReasonAsync_Throws_WhenDraftStatusDoesNotAllowReasoning()
    {
        Guid draftId = Guid.Parse("66666666-6666-6666-6666-666666666666");

        Mock<IDraftRequestRepository> repository = new();
        SetUpAuthorizedDraft(repository, new DraftRequestResponse
        {
            DraftId = draftId,
            TenantId = _scope.TenantId,
            WorkspaceId = _scope.WorkspaceId,
            ProjectId = _scope.ProjectId,
            CreatedByUserId = "operator@test",
            Status = DraftRequestStatus.RunSpawned,
            Document = new DraftRequestDocument(),
        });

        DraftIntakeReasoningService sut = new(
            repository.Object,
            Mock.Of<IConversationService>(),
            Mock.Of<IAgentCompletionClient>(),
            NullLogger<DraftIntakeReasoningService>.Instance,
            CreateAccess(),
            Mock.Of<IConversationThreadRepository>());

        Func<Task> act = () => sut.ReasonAsync(
            draftId,
            new DraftIntakeReasonRequest { Message = "Hello" },
            _scope,
            CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*does not accept reasoning*");
    }

    [Fact]
    public async Task ReasonAsync_UsesRawText_WhenJsonHasNoAnswerKey()
    {
        Guid draftId = Guid.Parse("77777777-7777-7777-7777-777777777777");
        Guid threadId = Guid.Parse("88888888-8888-8888-8888-888888888888");

        DraftRequestResponse draft = new()
        {
            DraftId = draftId,
            TenantId = _scope.TenantId,
            WorkspaceId = _scope.WorkspaceId,
            ProjectId = _scope.ProjectId,
            CreatedByUserId = "operator@test",
            Status = DraftRequestStatus.Drafting,
            Document = new DraftRequestDocument
            {
                FreeTextIntent = "Migration platform for enterprise tenants.",
            },
        };

        Mock<IDraftRequestRepository> repository = new();
        SetUpAuthorizedDraft(repository, draft);
        repository
            .Setup(r => r.TryBindConversationThreadAsync(draft, threadId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((DraftRequestResponse expected, Guid id, CancellationToken _) =>
            {
                expected.Document.ConversationThreadId = id;
                return expected;
            });

        Mock<IConversationService> conversation = new();
        conversation
            .Setup(static c => c.GetOrCreateThreadAsync(
                null,
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                null,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConversationThread
            {
                ThreadId = threadId,
                TenantId = _scope.TenantId,
                WorkspaceId = _scope.WorkspaceId,
                ProjectId = _scope.ProjectId,
            });
        conversation
            .Setup(c => c.GetVerifiedDraftHistoryAsync(It.IsAny<ScopeContext>(), threadId, It.IsAny<int>(),
                It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<string>(), It.IsAny<IReadOnlySet<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        conversation
            .Setup(c => c.AppendUserMessageAsync(threadId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        conversation
            .Setup(c => c.AppendAssistantMessageAsync(
                threadId,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IAgentCompletionClient> llm = new();
        llm
            .Setup(static c => c.CompleteJsonAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync("Performance risk: cutover windows and back-pressure on shared services.");

        DraftIntakeReasoningService sut = new(
            repository.Object,
            conversation.Object,
            llm.Object,
            NullLogger<DraftIntakeReasoningService>.Instance,
            CreateAccess(),
            Mock.Of<IConversationThreadRepository>());

        DraftIntakeReasonResponse? result = await sut.ReasonAsync(
            draftId,
            new DraftIntakeReasonRequest { Message = "what are your concerns about performance" },
            _scope,
            CancellationToken.None);

        result.Should().NotBeNull();
        result!.Answer.Should().Contain("Performance risk");
    }

    [Fact]
    public async Task ReasonAsync_UnwrapsMarkdownFencedJson()
    {
        Guid draftId = Guid.Parse("99999999-9999-9999-9999-999999999999");
        Guid threadId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        DraftRequestResponse draft = new()
        {
            DraftId = draftId,
            TenantId = _scope.TenantId,
            WorkspaceId = _scope.WorkspaceId,
            ProjectId = _scope.ProjectId,
            CreatedByUserId = "operator@test",
            Status = DraftRequestStatus.Drafting,
            Document = new DraftRequestDocument(),
        };

        Mock<IDraftRequestRepository> repository = new();
        SetUpAuthorizedDraft(repository, draft);
        repository
            .Setup(r => r.TryBindConversationThreadAsync(draft, threadId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((DraftRequestResponse expected, Guid id, CancellationToken _) =>
            {
                expected.Document.ConversationThreadId = id;
                return expected;
            });

        Mock<IConversationService> conversation = new();
        conversation
            .Setup(static c => c.GetOrCreateThreadAsync(
                null,
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                null,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConversationThread
            {
                ThreadId = threadId,
                TenantId = _scope.TenantId,
                WorkspaceId = _scope.WorkspaceId,
                ProjectId = _scope.ProjectId,
            });
        conversation
            .Setup(c => c.GetVerifiedDraftHistoryAsync(It.IsAny<ScopeContext>(), threadId, It.IsAny<int>(),
                It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<string>(), It.IsAny<IReadOnlySet<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        conversation
            .Setup(c => c.AppendUserMessageAsync(threadId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        conversation
            .Setup(c => c.AppendAssistantMessageAsync(
                threadId,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IAgentCompletionClient> llm = new();
        llm
            .Setup(static c => c.CompleteJsonAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync("""```json\n{"answer":"Confirm RTO/RPO targets with operations."}\n```""");

        DraftIntakeReasoningService sut = new(
            repository.Object,
            conversation.Object,
            llm.Object,
            NullLogger<DraftIntakeReasoningService>.Instance,
            CreateAccess(),
            Mock.Of<IConversationThreadRepository>());

        DraftIntakeReasonResponse? result = await sut.ReasonAsync(
            draftId,
            new DraftIntakeReasonRequest { Message = "What should I clarify first?" },
            _scope,
            CancellationToken.None);

        result.Should().NotBeNull();
        result!.Answer.Should().Contain("RTO/RPO");
    }

    [Fact]
    public async Task ReasonAsync_when_live_completion_unavailable_returns_actionable_message()
    {
        Guid draftId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        Guid threadId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

        DraftRequestResponse draft = new()
        {
            DraftId = draftId,
            TenantId = _scope.TenantId,
            WorkspaceId = _scope.WorkspaceId,
            ProjectId = _scope.ProjectId,
            CreatedByUserId = "operator@test",
            Status = DraftRequestStatus.Drafting,
            Document = new DraftRequestDocument(),
        };

        Mock<IDraftRequestRepository> repository = new();
        SetUpAuthorizedDraft(repository, draft);
        repository
            .Setup(r => r.TryBindConversationThreadAsync(draft, threadId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((DraftRequestResponse expected, Guid id, CancellationToken _) =>
            {
                expected.Document.ConversationThreadId = id;
                return expected;
            });

        Mock<IConversationService> conversation = new();
        conversation
            .Setup(static c => c.GetOrCreateThreadAsync(
                null,
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                null,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConversationThread
            {
                ThreadId = threadId,
                TenantId = _scope.TenantId,
                WorkspaceId = _scope.WorkspaceId,
                ProjectId = _scope.ProjectId,
            });
        conversation
            .Setup(c => c.GetVerifiedDraftHistoryAsync(It.IsAny<ScopeContext>(), threadId, It.IsAny<int>(),
                It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<string>(), It.IsAny<IReadOnlySet<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        conversation
            .Setup(c => c.AppendUserMessageAsync(threadId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        conversation
            .Setup(c => c.AppendAssistantMessageAsync(
                threadId,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Mock<IAgentCompletionClient> llm = new();
        llm
            .Setup(static c => c.CompleteJsonAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException(DevSwitchableAgentCompletionClient.LiveCompletionUnavailableMessage));

        DraftIntakeReasoningService sut = new(
            repository.Object,
            conversation.Object,
            llm.Object,
            NullLogger<DraftIntakeReasoningService>.Instance,
            CreateAccess(),
            Mock.Of<IConversationThreadRepository>());

        DraftIntakeReasonResponse? result = await sut.ReasonAsync(
            draftId,
            new DraftIntakeReasonRequest { Message = "What gaps should I close?" },
            _scope,
            CancellationToken.None);

        result.Should().NotBeNull();
        result!.Answer.Should().Be(DevSwitchableAgentCompletionClient.LiveCompletionUnavailableMessage);
    }

    private static void SetUpAuthorizedDraft(Mock<IDraftRequestRepository> repository, DraftRequestResponse draft)
    {
        repository.Setup(r => r.GetAccessMetadataAsync(draft.TenantId, draft.WorkspaceId, draft.ProjectId,
                draft.DraftId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DraftRequestAccessMetadata(draft.DraftId, draft.TenantId, draft.WorkspaceId,
                draft.ProjectId, draft.ArchitectureId, draft.CreatedByUserId, draft.Document.PriorRunId,
                draft.SpawnedRunId, draft.UpdatedUtc));
        repository.Setup(r => r.GetAtAccessRevisionAsync(draft.TenantId, draft.WorkspaceId, draft.ProjectId,
                draft.DraftId, draft.UpdatedUtc, It.IsAny<CancellationToken>()))
            .ReturnsAsync(draft);
    }

    private static IAskEvidenceAccess CreateAccess()
    {
        Mock<IAskEvidenceAccess> access = new();
        access.Setup(a => a.GetAuthorizedDraftActorId()).Returns("operator@test");
        return access.Object;
    }

}
