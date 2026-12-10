using System.Text.Json;

using ArchLucid.Core.Hosting;

using FluentAssertions;

namespace ArchLucid.Architecture.Tests.ModularDeployment;

/// <summary>FND-199: hosting-mode Terraform leaf declaration, plan guard, and host bindings.</summary>
[Trait("Suite", "Architecture")]
public sealed class Fnd199HostingModeTerraformLeavesTests
{
    [Fact]
    [Trait("Category", "Unit")]
    public void Embedded_declaration_matches_repo_json_and_archlucid_hosted_required_leaves()
    {
        string repoJson = File.ReadAllText(GetRepoPath("docs/architecture/data/hosting-mode-terraform-leaves.v1.json"));
        HostingModeTerraformLeavesDocument embedded = HostingModeTerraformLeavesCatalog.Document;

        embedded.SchemaVersion.Should().Be(1);
        embedded.DocumentId.Should().Be("hosting-mode-terraform-leaves");
        embedded.HostingModes.Should().ContainKeys("ArchLucidHosted", "InTenant");

        HostingModeTerraformLeavesDocument? fromDisk =
            JsonSerializer.Deserialize<HostingModeTerraformLeavesDocument>(
                repoJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        fromDisk.Should().NotBeNull();
        fromDisk!.HostingModes["ArchLucidHosted"].RequiredLeaves.Should()
            .BeEquivalentTo(embedded.HostingModes["ArchLucidHosted"].RequiredLeaves);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Plan_guard_fails_when_required_hosted_leaf_is_dropped()
    {
        HostingModeTerraformLeavesEntry hosted = HostingModeTerraformLeavesCatalog.GetModeEntry(SecureNowHostingModes.ArchLucidHosted);
        List<string> selected = hosted.RequiredLeaves.ToList();
        selected.Remove("infra/terraform-private");

        IReadOnlyList<string> errors = HostingModeTerraformLeafPlanValidator.CollectPlanErrors(
            SecureNowHostingModes.ArchLucidHosted,
            selected);

        errors.Should().Contain(error => error.Contains("infra/terraform-private", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Plan_guard_rejects_hosted_leaves_on_in_tenant_mode()
    {
        IReadOnlyList<string> errors = HostingModeTerraformLeafPlanValidator.CollectPlanErrors(
            SecureNowHostingModes.InTenant,
            ["infra/terraform-securenow-in-tenant", "infra/terraform-container-apps"]);

        errors.Should().Contain(error => error.Contains("infra/terraform-container-apps", StringComparison.Ordinal));
    }

    private static string GetRepoPath(string relativePath) =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", relativePath));
}