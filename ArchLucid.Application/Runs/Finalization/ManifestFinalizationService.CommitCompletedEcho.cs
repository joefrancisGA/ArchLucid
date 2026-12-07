using ArchLucid.Application.Common;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Runs.Finalization;

public sealed partial class ManifestFinalizationService
{
    private async Task PersistCommitCompletedEchoAsync(
        ManifestFinalizationRequest request,
        ManifestDocument persisted,
        IArchLucidUnitOfWork uow,
        bool enlistBeforeCommit,
        CancellationToken cancellationToken)
    {
        string runId = request.RunId.ToString("N");
        string details = BaselineMutationAuditGovernedRunCompletedEchoWriter.BuildAuthorityCommitCompletedDetails(
            request.Contract.Metadata.ManifestVersion,
            request.Contract.SystemName,
            persisted.Warnings.Count);

        IArchLucidUnitOfWork? enlist = enlistBeforeCommit ? uow : null;

        await BaselineMutationAuditGovernedRunCompletedEchoWriter.WriteAsync(
            request.ActorUserId,
            runId,
            details,
            auditService,
            scopeContextProvider,
            _logger,
            enlist,
            cancellationToken);
    }
}