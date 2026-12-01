using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.ArchitectureIntelligence;

/// <summary>
///     Loads κ as-of a run (run-scoped row first) and saves append-only versions that advance
///     <see cref="ArchitectureIdentityRecord.CurrentModelId" />.
/// </summary>
public interface IArchitectureKnowledgeModelAccess
{
    Task<ArchitectureKnowledgeModel?> GetForRunAsync(
        ScopeContext scope,
        Guid runId,
        CancellationToken cancellationToken = default);

    /// <summary>Uses an already loaded scoped header without rereading it outside its unit of work.</summary>
    Task<ArchitectureKnowledgeModel?> GetForLoadedRunAsync(
        ScopeContext scope,
        RunRecord run,
        CancellationToken cancellationToken = default);

    /// <summary>Persists the model and attaches its pin to the Authority-owned header for the later seal write.</summary>
    Task SaveForNewAuthorityRunAsync(
        ScopeContext scope,
        RunRecord run,
        ArchitectureKnowledgeModel model,
        IArchLucidUnitOfWork unitOfWork,
        CancellationToken cancellationToken);

    Task SaveForRunAsync(
        ScopeContext scope,
        Guid runId,
        ArchitectureKnowledgeModel model,
        CancellationToken cancellationToken = default);
}
