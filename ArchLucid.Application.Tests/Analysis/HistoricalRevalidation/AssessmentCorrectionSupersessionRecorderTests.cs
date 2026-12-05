using ArchLucid.Application.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

using Moq;

namespace ArchLucid.Application.Tests.Analysis.HistoricalRevalidation;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AssessmentCorrectionSupersessionRecorderTests
{
    private static readonly Guid Tenant = Guid.Parse("11111111-1111-4111-8111-111111111111");
    private static readonly Guid Workspace = Guid.Parse("22222222-2222-4222-8222-222222222222");
    private static readonly Guid Project = Guid.Parse("33333333-3333-4333-8333-333333333333");
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Tenant, Workspace, Project);
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task RecordAsync_emits_required_audit_when_row_is_created()
    {
        AssessmentCorrectionSupersession row = CreateRow();
        Mock<IAssessmentCorrectionSupersessionStore> store = new(MockBehavior.Strict);
        store.Setup(s => s.AppendAsync(Scope, row, It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(AssessmentCorrectionSupersessionAppendOutcome.Created);
        Mock<IScopeContextProvider> scopes = new(MockBehavior.Strict);
        scopes.Setup(s => s.GetCurrentScope()).Returns(new ScopeContext { TenantId = Tenant, WorkspaceId = Workspace, ProjectId = Project });
        Mock<IAuditService> audit = new(MockBehavior.Strict);
        audit.Setup(a => a.LogAsync(
                It.Is<AuditEvent>(evt => evt.EventType == AuditEventTypes.AssessmentCorrectionSupersessionRecorded),
                It.IsAny<IArchLucidUnitOfWork>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Mock<IArchLucidUnitOfWork> work = new(MockBehavior.Loose);
        AssessmentCorrectionSupersessionRecorder recorder = new(store.Object, scopes.Object, audit.Object, TimeProvider.System);

        AssessmentCorrectionSupersessionAppendOutcome outcome =
            await recorder.RecordAsync(Scope, row, work.Object, CancellationToken.None);

        Assert.Equal(AssessmentCorrectionSupersessionAppendOutcome.Created, outcome);
        audit.VerifyAll();
    }

    [Fact]
    public async Task RecordAsync_skips_audit_on_idempotent_replay()
    {
        AssessmentCorrectionSupersession row = CreateRow();
        Mock<IAssessmentCorrectionSupersessionStore> store = new(MockBehavior.Strict);
        store.Setup(s => s.AppendAsync(Scope, row, It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(AssessmentCorrectionSupersessionAppendOutcome.Existing);
        Mock<IScopeContextProvider> scopes = new(MockBehavior.Strict);
        scopes.Setup(s => s.GetCurrentScope()).Returns(new ScopeContext { TenantId = Tenant, WorkspaceId = Workspace, ProjectId = Project });
        Mock<IAuditService> audit = new(MockBehavior.Strict);
        AssessmentCorrectionSupersessionRecorder recorder = new(store.Object, scopes.Object, audit.Object, TimeProvider.System);

        await recorder.RecordAsync(Scope, row, new Mock<IArchLucidUnitOfWork>(MockBehavior.Loose).Object, CancellationToken.None);

        audit.Verify(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static AssessmentCorrectionSupersession CreateRow() => new()
    {
        SupersessionId = Guid.NewGuid(),
        OriginalAssessmentId = Guid.NewGuid(),
        CorrectedAssessmentId = Guid.NewGuid(),
        OriginalDescriptorSha256 = new string('a', 64),
        CorrectedOutputSha256 = new string('b', 64),
        ActorPrincipalId = "operator",
        InvestigationState = AssessmentCorrectionInvestigationState.InvestigationPending,
        RecordedAtUtc = Now,
    };
}