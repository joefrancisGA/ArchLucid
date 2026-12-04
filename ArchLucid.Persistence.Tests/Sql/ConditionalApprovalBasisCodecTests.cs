using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Persistence.Tests.Sql;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ConditionalApprovalBasisCodecTests
{
    [Fact]
    public void Reads_exact_version_without_rewriting_approval_facts()
    {
        var scope = NewScope();
        var basis = NewBasis(scope, Guid.NewGuid());
        var (json, hash) = Encode(basis);
        Assert.Equal(basis, ConditionalApprovalBasisCodec.Read(scope, basis.RiskExceptionId, basis.FindingId, 1, null, 1, json, hash));
    }

    [Theory]
    [InlineData("foreign")]
    [InlineData("unknown-schema")]
    [InlineData("wrong-predecessor")]
    [InlineData("wrong-finding")]
    [InlineData("duplicate-field")]
    [InlineData("wrong-digest")]
    [InlineData("missing-assumption")]
    [InlineData("same-approver")]
    public void Unverified_basis_never_yields_coverage_facts(string defect)
    {
        var scope = NewScope();
        var basis = NewBasis(scope, Guid.NewGuid());
        var value = defect switch
        {
            "foreign" => basis with { ProjectId = Guid.NewGuid() },
            "unknown-schema" => basis with { SchemaVersion = 2 },
            "wrong-predecessor" => basis with { Revision = 3, PreviousRevision = 1 },
            "wrong-finding" => basis with { FindingId = "other-finding" },
            "missing-assumption" => basis with { AcceptedEvidenceReference = "" },
            "same-approver" => basis with { ApproverUserId = basis.OwnerUserId.ToUpperInvariant() },
            _ => basis,
        };
        var (json, hash) = Encode(value);
        if (defect == "duplicate-field")
        {
            json = "{\"revision\":1," + json[1..];
            hash = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        }
        if (defect == "wrong-digest")
            hash[0] ^= 1;

        Assert.Null(ConditionalApprovalBasisCodec.Read(scope, basis.RiskExceptionId, basis.FindingId,
            value.Revision, value.PreviousRevision, value.SchemaVersion, json, hash));
    }

    internal static ProjectScopeKey NewScope() => ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    internal static RiskExceptionConditionalApprovalBasis NewBasis(ProjectScopeKey scope, Guid exceptionId) =>
        new(1, 1, null, exceptionId, scope.TenantId, scope.WorkspaceId, scope.ProjectId, "test-finding",
            "owner", "approver", Guid.NewGuid(), new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero), "policy-v1", "rule:waiver-maximum",
            "Preserve the approved compatibility window", FindingSeverity.Warning,
            "Known affected workload", "business-critical", "reviewed-evidence", new string('a', 64),
            "control-01", Guid.NewGuid());

    internal static (string Json, byte[] Hash) Encode(RiskExceptionConditionalApprovalBasis basis)
    {
        string json = JsonSerializer.Serialize(basis, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        return (json, SHA256.HashData(Encoding.UTF8.GetBytes(json)));
    }
}
