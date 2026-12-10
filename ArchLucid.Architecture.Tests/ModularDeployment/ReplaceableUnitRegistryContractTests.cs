using ArchLucid.AgentRuntime;
using ArchLucid.Core.Llm;
using ArchLucid.Core.Persistence.ApplicationPorts.BlobStore;
using ArchLucid.Core.Secrets;
using ArchLucid.Host.Composition.Startup;
using ArchLucid.Persistence.BlobStore;

using FluentAssertions;

namespace ArchLucid.Architecture.Tests.ModularDeployment;

[Trait("Suite", "Architecture")]
public sealed class ReplaceableUnitRegistryContractTests
{
    private static readonly string[] ExpectedUnitIds =
    [
        "chat-completion-provider",
        "secret-provider",
        "object-store",
        "catalog-engine",
        "product-line-host",
    ];

    [Fact]
    [Trait("Category", "Unit")]
    public void Registry_lists_five_replaceable_units_with_INV_006_door()
    {
        File.Exists(ReplaceableUnitRegistryPaths.RegistryFilePath).Should().BeTrue();

        ReplaceableUnitRegistryDocument document = ReplaceableUnitRegistryLoader.Load();

        document.SchemaVersion.Should().Be(1);
        document.RegistrationDoor.InvariantId.Should().Be("INV-006");
        document.RegistrationDoor.EntryType.Should().Be(typeof(ServiceCollectionExtensions).FullName);
        document.RegistrationDoor.OrchestratorMethod.Should().Be(nameof(ServiceCollectionExtensions.AddArchLucidApplicationServices));

        string[] unitIds = document.Units.Select(static unit => unit.Id).ToArray();
        unitIds.Should().BeEquivalentTo(ExpectedUnitIds);
        unitIds.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Registry_port_types_resolve_to_existing_contracts()
    {
        ReplaceableUnitRegistryDocument document = ReplaceableUnitRegistryLoader.Load();

        document.Units.Should().Contain(static unit => unit.Id == "chat-completion-provider");
        typeof(ILlmProvider).FullName.Should().Be("ArchLucid.AgentRuntime.ILlmProvider");
        typeof(ILlmProviderFactory).FullName.Should().Be("ArchLucid.Core.Llm.ILlmProviderFactory");

        document.Units.Should().Contain(static unit => unit.Id == "secret-provider");
        ArchLucidSecretOptions.SectionName.Should().Be("ArchLucid:Secrets");
        Enum.GetNames(typeof(SecretProviderKind)).Should().Contain("KeyVault");

        document.Units.Should().Contain(static unit => unit.Id == "object-store");
        typeof(IArtifactBlobStore).Should().NotBeNull();
        typeof(ITenantRegionalArtifactBlobClients).Should().NotBeNull();

        document.Units.Single(static unit => unit.Id == "catalog-engine")
            .ConfigurationKeys.Should().Contain("ArchLucid:StorageProvider");

        document.Units.Single(static unit => unit.Id == "product-line-host")
            .CompositionFacadeMethods.Should().BeEquivalentTo(
                ["AddPlatformCapability", "AddAuthorityCapability", "AddInfraEvidenceCapability", "AddGovernanceCapability"]);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Registry_records_explicit_out_of_scope_items()
    {
        ReplaceableUnitRegistryDocument document = ReplaceableUnitRegistryLoader.Load();

        document.ExplicitlyOutOfScope.Should().NotBeEmpty();
        document.ExplicitlyOutOfScope.Should().Contain(static item => item.Contains("FND-003", StringComparison.Ordinal));
        document.ExplicitlyOutOfScope.Should().Contain(static item => item.Contains("FND-197", StringComparison.Ordinal));
    }
}