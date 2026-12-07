using System.Data;
using System.Diagnostics.CodeAnalysis;

using ArchLucid.Core.Feedback;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.Transactions;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Feedback;

[ExcludeFromCodeCoverage(Justification = "SQL Server–dependent repository.")]
public sealed class SqlFindingFeedbackRepository(ISqlConnectionFactory connectionFactory) : IFindingFeedbackRepository
{
    private readonly ISqlConnectionFactory _connectionFactory =
        connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));

    /// <inheritdoc />
    public async Task InsertAsync(
        FindingFeedbackSubmission submission,
        CancellationToken cancellationToken = default,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null)
    {
        EnlistedConnectionTransactionPair.RequireBothOrNeither(connection, transaction);
        ArgumentNullException.ThrowIfNull(submission);

        const string sql = """
                           INSERT INTO dbo.FindingFeedback (
                               FeedbackId,
                               TenantId, WorkspaceId, ProjectId,
                               RunId, FindingId, Score, Comment, CreatedUtc)
                           VALUES (
                               @FeedbackId,
                               @TenantId, @WorkspaceId, @ProjectId,
                               @RunId, @FindingId, @Score, @Comment, SYSUTCDATETIME());
                           """;

        object args = new
        {
            FeedbackId = Guid.NewGuid(),
            submission.TenantId,
            submission.WorkspaceId,
            submission.ProjectId,
            submission.RunId,
            submission.FindingId,
            submission.Score,
            submission.Comment
        };

        if (connection is not null)
        {
            await connection.ExecuteAsync(
                new CommandDefinition(sql, args, transaction, cancellationToken: cancellationToken));

            return;
        }

        await using SqlConnection owned = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await owned.ExecuteAsync(new CommandDefinition(sql, args, cancellationToken: cancellationToken));
    }
}