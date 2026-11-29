using System.Text.Json;

using ArchLucid.Contracts.Findings;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.Findings;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SqlProvenanceEnumBoundaryTests
{
    [Theory]
    [InlineData(0, 0, SecurityEvidencePathRoutingRole.BusinessOwner, ProvenanceKind.ObservedFact)]
    [InlineData(5, 4, SecurityEvidencePathRoutingRole.RequiredApproval, ProvenanceKind.HumanAssertion)]
    public void RoutingPreservesDeclaredHistoricalOrdinals(
        int role, int provenance, SecurityEvidencePathRoutingRole expectedRole, ProvenanceKind expectedProvenance)
    {
        var row = new SqlSecurityEvidencePathRoutingRepository.RoutingRow
        {
            RoutingRole = role,
            ProvenanceKind = provenance,
        };

        SecurityEvidencePathRoutingRecord record = SqlSecurityEvidencePathRoutingRepository.MapRow(row);
        Assert.Equal(expectedRole, record.Role);
        Assert.Equal(expectedProvenance, record.ProvenanceKind);
    }

    [Theory]
    [InlineData(null, 0, "RoutingRole")]
    [InlineData(6, 0, "RoutingRole")]
    [InlineData(0, null, "ProvenanceKind")]
    [InlineData(0, -1, "ProvenanceKind")]
    public void RoutingRejectsMissingOrUndeclaredOrdinals(int? role, int? provenance, string column)
    {
        var row = new SqlSecurityEvidencePathRoutingRepository.RoutingRow
        {
            RoutingRole = role,
            ProvenanceKind = provenance,
        };

        InvalidDataException error = Assert.Throws<InvalidDataException>(
            () => SqlSecurityEvidencePathRoutingRepository.MapRow(row));
        Assert.Contains(column, error.Message);
    }

    [Theory]
    [InlineData(0, 0, BrandAssetType.LogoPrimary, BrandAssetStatus.Staged)]
    [InlineData(99, 3, BrandAssetType.Other, BrandAssetStatus.Disabled)]
    public void BrandingPreservesDeclaredHistoricalOrdinals(
        int type, int status, BrandAssetType expectedType, BrandAssetStatus expectedStatus)
    {
        var row = new SqlBrandAssetRepository.Row { AssetType = type, Status = status };

        BrandAssetRecord record = SqlBrandAssetRepository.Map(row);
        Assert.Equal(expectedType, record.AssetType);
        Assert.Equal(expectedStatus, record.Status);
    }

    [Theory]
    [InlineData(null, 0, "AssetType")]
    [InlineData(98, 0, "AssetType")]
    [InlineData(0, null, "Status")]
    [InlineData(0, 4, "Status")]
    public void BrandingRejectsMissingOrUndeclaredOrdinals(int? type, int? status, string column)
    {
        var row = new SqlBrandAssetRepository.Row { AssetType = type, Status = status };

        InvalidDataException error = Assert.Throws<InvalidDataException>(() => SqlBrandAssetRepository.Map(row));
        Assert.Contains(column, error.Message);
    }

    [Theory]
    [InlineData(0, FindingClassification.DecisionGradeFinding, FindingTreatment.Promote, FindingSemanticSupportBand.Supported)]
    [InlineData(1, FindingClassification.ChecklistCoverage, FindingTreatment.DemoteToChecklist, FindingSemanticSupportBand.Unchecked)]
    [InlineData(-1, null, null, null)]
    [InlineData(99, null, null, null)]
    public void HistoricalFindingPayloadKeepsDeclaredNumbersAndIgnoresUndeclaredMetadata(
        int ordinal,
        FindingClassification? classification,
        FindingTreatment? treatment,
        FindingSemanticSupportBand? band)
    {
        JsonElement payload = JsonSerializer.SerializeToElement(
            new { classification = ordinal, treatment = ordinal, semanticSupportBand = ordinal });

        Assert.Equal(classification, FindingInspectReadRepositoryCore.ResolveInspectClassification(null, payload));
        Assert.Equal(treatment, FindingInspectReadRepositoryCore.ResolveInspectTreatment(null, payload));
        Assert.Equal(band, FindingInspectReadRepositoryCore.ResolveInspectSemanticSupportBand(null, payload));
    }
}
