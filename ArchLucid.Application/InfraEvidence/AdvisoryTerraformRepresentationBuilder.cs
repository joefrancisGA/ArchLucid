using ArchLucid.ArtifactSynthesis.Packaging;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;
public static class AdvisoryTerraformRepresentationBuilder
{
    // These published bytes are hashed and must not depend on host or checkout line endings.
    private const string ArtifactNewLine = "\n";

    public static AdvisoryTerraformBuildResult Build(
        AzureInventorySnapshotDetailReadModel snapshot,
        bool aztfexportAvailable)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        AdvisoryTerraformGenerationMethod generationMethod = aztfexportAvailable
            ? AdvisoryTerraformGenerationMethod.HybridAztfexportAndReconstruction
            : AdvisoryTerraformGenerationMethod.SnapshotReconstruction;

        List<AdvisoryTerraformResourceMappingRecord> mappings = [];
        Dictionary<string, List<string>> folderBlocks = new(StringComparer.OrdinalIgnoreCase);

        foreach (AzureInventoryResourceRecord resource in snapshot.Resources
                     .OrderBy(r => r.AzureResourceId, StringComparer.Ordinal))
        {
            AdvisoryTerraformAddressInfo address = AdvisoryTerraformAddressBuilder.Build(resource);
            string uncertainty = generationMethod == AdvisoryTerraformGenerationMethod.SnapshotReconstruction
                ? "Reconstructed from inventory snapshot; verify resource arguments before apply."
                : "Hybrid: prefer aztfexport output when available; reconstruction fills gaps only.";

            mappings.Add(new AdvisoryTerraformResourceMappingRecord
            {
                MappingId = Guid.NewGuid(),
                SnapshotId = snapshot.Header.SnapshotId,
                CloudResourceId = resource.CloudResourceId,
                AzureResourceId = resource.AzureResourceId,
                TerraformAddress = address.TerraformAddress,
                CategoryFolder = address.CategoryFolder,
                GenerationMethod = generationMethod,
                UncertaintyNotes = uncertainty,
            });

            if (!folderBlocks.TryGetValue(address.CategoryFolder, out List<string>? blocks))
            {
                blocks = [];
                folderBlocks[address.CategoryFolder] = blocks;
            }

            blocks.Add(
                "# arm.id=" + resource.AzureResourceId + ArtifactNewLine
                + "# arm.type=" + resource.ResourceType + ArtifactNewLine
                + "# reconstruction-only — not original Terraform" + ArtifactNewLine
                + "# " + uncertainty + ArtifactNewLine
                + "# resource \"" + address.TerraformResourceType + "\" \"" + address.TerraformName + "\" {" + ArtifactNewLine
                + "#   # TODO: populate from snapshot properties or aztfexport" + ArtifactNewLine
                + "# }" + ArtifactNewLine);
        }

        Dictionary<string, string> files = new(StringComparer.OrdinalIgnoreCase)
        {
            ["providers.tf"] = BuildProvidersTf(),
            ["versions.tf"] = BuildVersionsTf(),
            ["ADVISORY.md"] = TerraformAdvisoryExportCopy.AdvisoryMarkdownBody.Trim().ReplaceLineEndings(ArtifactNewLine) + ArtifactNewLine,
        };

        foreach (KeyValuePair<string, List<string>> folder in folderBlocks.OrderBy(f => f.Key, StringComparer.Ordinal))
        {
            files[$"{folder.Key}/reconstruction.tf"] = string.Join(ArtifactNewLine, folder.Value) + ArtifactNewLine;
        }

        byte[] hash = AdvisoryTerraformContentHasher.Compute(files);

        return new AdvisoryTerraformBuildResult
        {
            Mappings = mappings,
            Files = files,
            ContentHashSha256 = hash,
            GenerationMethod = generationMethod,
        };
    }

    private static string BuildProvidersTf() =>
        """
        # ArchLucid advisory reconstruction — review before apply.
        # Provider version pins were not stored on the inventory snapshot.
        terraform {
          required_providers {
            azurerm = {
              source = "hashicorp/azurerm"
            }
          }
        }

        provider "azurerm" {
          features {}
        }
        """.ReplaceLineEndings(ArtifactNewLine) + ArtifactNewLine;

    private static string BuildVersionsTf() =>
        """
        # ArchLucid advisory reconstruction — Terraform CLI version was not stored on the inventory snapshot.
        """.ReplaceLineEndings(ArtifactNewLine) + ArtifactNewLine;
}

public sealed class AdvisoryTerraformBuildResult
{
    public IReadOnlyList<AdvisoryTerraformResourceMappingRecord> Mappings
    {
        get;
        init;
    } = [];

    public IReadOnlyDictionary<string, string> Files
    {
        get;
        init;
    } = new Dictionary<string, string>();

    public byte[] ContentHashSha256
    {
        get;
        init;
    } = [];

    public AdvisoryTerraformGenerationMethod GenerationMethod
    {
        get;
        init;
    }
}
