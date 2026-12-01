using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.ArchitectureIntelligence;

public interface IAuthorityClosedLoopStrengtheningPass
{
    bool CanPrepareInlinePublication(RunRecord run, ContextIngestionRequest request);

    Task<AuthorityClosedLoopPublication?> PrepareInlinePublicationAsync(
        ScopeContext scope, RunRecord run, ContextIngestionRequest request,
        IArchLucidUnitOfWork unitOfWork, CancellationToken cancellationToken);

    void MergePreparedPublication(ManifestDocument manifest, AuthorityClosedLoopPublication publication);

    Task TryStrengthenManifestAsync(
        ScopeContext scope,
        RunRecord run,
        ContextIngestionRequest request,
        ManifestDocument manifest,
        CancellationToken cancellationToken,
        IArchLucidUnitOfWork? unitOfWork = null);
}

/// <summary>Trust-gated material for the current Authority create transaction. It is not published yet.</summary>
public sealed record AuthorityClosedLoopPublication(ClosedLoopReasoningResult Result, ArchitectureRequest? Request);
