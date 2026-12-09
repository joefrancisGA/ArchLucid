using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Persistence.ApplicationPorts.Data.Repositories;
using ArchLucid.Persistence.Connections;

using Dapper;

using Microsoft.Data.SqlClient;

namespace ArchLucid.Persistence.Data.Repositories;

public sealed class SqlRiskExceptionConditionalApprovalWriter(
    IConditionalApprovalWriterSqlConnectionFactory writerConnectionFactory) : IRiskExceptionConditionalApprovalWriter
{
    private const string InsertSql = """
        INSERT INTO dbo.RiskExceptionConditionalApprovals
          (RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId, Revision, PreviousRevision, SchemaVersion, BasisJson, BasisHash)
        VALUES
          (@RiskExceptionId, @TenantId, @WorkspaceId, @ProjectId, @FindingId, @Revision, @PreviousRevision, @SchemaVersion, @BasisJson, @BasisHash);
        """;

    public async Task AppendBasisAsync(RiskExceptionConditionalApprovalBasis basis, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(basis);
        cancellationToken.ThrowIfCancellationRequested();

        if (!ConditionalApprovalBasisCodec.TryEncode(basis, out string json, out byte[] hash))
            throw new ArgumentException("Conditional approval basis failed encode validation.", nameof(basis));

        await using SqlConnection connection = await writerConnectionFactory.CreateOpenConnectionAsync(cancellationToken);

        try
        {
            await connection.ExecuteAsync(
                new CommandDefinition(
                    InsertSql,
                    new
                    {
                        basis.RiskExceptionId,
                        basis.TenantId,
                        basis.WorkspaceId,
                        basis.ProjectId,
                        basis.FindingId,
                        basis.Revision,
                        basis.PreviousRevision,
                        basis.SchemaVersion,
                        BasisJson = json,
                        BasisHash = hash,
                    },
                    cancellationToken: cancellationToken));
        }
        catch (SqlException ex) when (ex.Number is 2627 or 547 or 515)
        {
            throw new InvalidOperationException("Conditional approval basis could not be appended.", ex);
        }
    }
}