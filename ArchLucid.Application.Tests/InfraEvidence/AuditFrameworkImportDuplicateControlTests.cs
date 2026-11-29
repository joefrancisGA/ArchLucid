using ArchLucid.Application.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Application")]
[Trait("Category", "Unit")]
public sealed class AuditFrameworkImportDuplicateControlTests
{
    [Theory]
    [InlineData("EX-01")]
    [InlineData("ex-01")]
    public async Task Import_rejects_duplicate_control_numbers_before_persistence(string secondNumber)
    {
        var repository = new Mock<IAuditFrameworkRepository>();
        Guid tenantId = Guid.NewGuid();
        repository.Setup(repo => repo.ImportAsync(
                tenantId,
                It.IsAny<AuditFrameworkRecord>(),
                It.IsAny<IReadOnlyList<AuditControlRecord>>(),
                It.IsAny<IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, string>>>(),
                It.IsAny<IReadOnlyList<AuditEvidenceRequirementRecord>>(),
                CancellationToken.None))
            .ReturnsAsync(new AuditFrameworkImportResult { Succeeded = true });

        string json = $$"""
                        {
                          "version": "1.0",
                          "sourceReference": "synthetic-fixture://example",
                          "controls": [
                            { "controlNumber": "EX-01", "title": "First" },
                            { "controlNumber": "{{secondNumber}}", "title": "Second" }
                          ]
                        }
                        """;

        AuditFrameworkImportResult result =
            await new AuditFrameworkImportService(repository.Object).ImportJsonAsync(tenantId, "unit-test", json);

        Assert.False(result.Succeeded);
        Assert.Equal("DuplicateControlNumber", result.ErrorCode);
        Assert.Empty(repository.Invocations);
    }
}
