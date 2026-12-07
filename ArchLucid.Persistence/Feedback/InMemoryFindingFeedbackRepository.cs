using System.Data;

using ArchLucid.Core.Feedback;
using ArchLucid.Persistence.Transactions;

namespace ArchLucid.Persistence.Feedback;

public sealed class InMemoryFindingFeedbackRepository : IFindingFeedbackRepository
{
    public Task InsertAsync(
        FindingFeedbackSubmission submission,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null)
    {
        EnlistedConnectionTransactionPair.RequireBothOrNeither(connection, transaction);
        ArgumentNullException.ThrowIfNull(submission);
        cancellationToken.ThrowIfCancellationRequested();

        return Task.CompletedTask;
    }
}