using ArchLucid.Core.InfraEvidence.NsgChangeRemediation;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

public sealed partial class RemediationInstanceService
{
    private static NsgChangeRemediationEvidenceV1? TryLoadNsgSupplementalEvidence(
        IReadOnlyList<OperationalSecurityFindingMetadataRecord> findingMetadata)
    {
        if (findingMetadata is null || findingMetadata.Count == 0)
            return null;

        OperationalSecurityFindingMetadataRecord? row = findingMetadata.FirstOrDefault(
            candidate => string.Equals(
                candidate.MetadataKey,
                NsgChangeRemediationEvidenceV1.SupplementalMetadataKey,
                StringComparison.OrdinalIgnoreCase));

        if (row is null || string.IsNullOrWhiteSpace(row.MetadataValue))
            return null;

        return NsgChangeRemediationSupplementalEvidenceJson.TryDeserialize(row.MetadataValue, out NsgChangeRemediationEvidenceV1? evidence)
            ? evidence
            : null;
    }
}