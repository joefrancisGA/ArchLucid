using System.Data;

namespace ArchLucid.Core.Feedback;

public interface IFindingFeedbackRepository
{
    Task InsertAsync(
        FindingFeedbackSubmission submission,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);
}
