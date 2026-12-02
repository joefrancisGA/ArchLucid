using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.ArchitectureIntelligence;

public interface IClosedLoopArchitectureReasoningOrchestrator
{
    Task<ClosedLoopReasoningResult> RunAsync(
        ClosedLoopReasoningRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Executes strengthening without taking independent ownership of a new Authority run header.</summary>
    Task<ClosedLoopReasoningResult> RunForNewAuthorityRunAsync(
        ClosedLoopReasoningRequest request,
        ScopeContext scope,
        RunRecord run,
        IArchLucidUnitOfWork unitOfWork,
        CancellationToken cancellationToken);

    /// <summary>Prepares inline review output without saving the model or publishing to the run.</summary>
    Task<AuthorityClosedLoopPreparation> PrepareForNewAuthorityRunAsync(
        ClosedLoopReasoningRequest request, ScopeContext scope, RunRecord run,
        IArchLucidUnitOfWork unitOfWork, CancellationToken cancellationToken);
}

public sealed record AuthorityClosedLoopPreparation(ClosedLoopReasoningResult Review, ArchitectureKnowledgeModel? ModelToSave);
