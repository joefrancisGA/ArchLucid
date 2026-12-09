using ArchLucid.Core.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class CloudResourceIdentityAiWorkloadKindResolverTests
{
    [Fact]
    public void ResolveForExplorer_prefers_persisted_kind_over_resource_type_classification()
    {
        string? resolved = CloudResourceIdentityAiWorkloadKindResolver.ResolveForExplorer(
            persistedKind: "customPersistedKind",
            resourceType: "Microsoft.Search/searchServices");

        resolved.Should().Be("customPersistedKind");
    }

    [Fact]
    public void MergeOnUpsert_classifies_from_resource_type_when_incoming_kind_absent()
    {
        string? merged = CloudResourceIdentityAiWorkloadKindResolver.MergeOnUpsert(
            existingKind: null,
            incomingKind: null,
            resourceTypeForClassify: "Microsoft.CognitiveServices/accounts");

        merged.Should().Be(AzureAiWorkloadKindWireNames.CognitiveServicesAccount);
    }
}