using System.Text.Json;

using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance.PolicyPacks;
using ArchLucid.Persistence.Models;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class AgenticAiMcpRunAzureEvidencePackageResolverTests
{
    [Fact]
    public void TryGetAzureEvidencePackageId_reads_azure_extractor_pin()
    {
        Guid packageId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        PinnedEvidencePackageRow[] pins =
        [
            new PinnedEvidencePackageRow(RunEvidencePackagePinService.AzureProvider, packageId, DateTime.UtcNow),
        ];

        string json = JsonSerializer.Serialize(pins, ContractJson.CamelCaseIgnoreNullCompact);

        RunRecord run = new() { PinnedEvidencePackagePinsJson = json };

        AgenticAiMcpRunAzureEvidencePackageResolver.TryGetAzureEvidencePackageId(run).Should().Be(packageId);
    }
}