using ArchLucid.Application.Authority;
using ArchLucid.Core.Transactions;
using ArchLucid.Decisioning.Models;

namespace ArchLucid.Application.Runs.Finalization;

public sealed partial class ManifestFinalizationService
{
    private Task EmitAuthorityCommittedChainRequiredAuditAsync(
        ManifestFinalizationRequest request,
        ManifestDocument persisted,
        IArchLucidUnitOfWork unitOfWork,
        bool enlistInUnitOfWork,
        CancellationToken cancellationToken)
    {
        if (!request.EmitAuthorityCommittedChainRequiredAudit)
            return Task.CompletedTask;

        string actor = string.IsNullOrWhiteSpace(request.ActorUserId)
            ? request.ActorUserName
            : request.ActorUserId;
        AuthorityManifestPersistResult chain =
            AuthorityCommittedChainDurableAudit.FromManifestDocument(persisted);

        if (enlistInUnitOfWork)
        {
            return AuthorityCommittedChainDurableAudit.LogRequiredInUnitOfWorkAsync(
                _auditService,
                _scopeContextProvider,
                actor,
                _logger,
                request.RunId,
                request.Contract.SystemName,
                chain,
                "authority-career-commit",
                richFindingsAndGraph: true,
                unitOfWork,
                cancellationToken);
        }

        return AuthorityCommittedChainDurableAudit.LogRequiredAsync(
            _auditService,
            _scopeContextProvider,
            actor,
            _logger,
            request.RunId,
            request.Contract.SystemName,
            chain,
            "authority-career-commit",
            richFindingsAndGraph: true,
            cancellationToken);
    }
}
