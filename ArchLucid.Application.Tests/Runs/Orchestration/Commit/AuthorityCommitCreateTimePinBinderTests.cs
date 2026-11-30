using ArchLucid.Application.Runs.Orchestration.Commit;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Manifest;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Application.Tests.Runs.Orchestration.Commit;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AuthorityCommitCreateTimePinBinderTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("[]")]
    public void Header_binding_keeps_non_evidence_pins_when_no_evidence_package_was_pinned(string? evidenceJson)
    {
        RunRecord header = new()
        {
            PinnedEvidencePackagePinsJson = evidenceJson,
            PinnedArchitectureVersionContentHashSha256 = [0xAB, 0xCD],
            PinnedKnowledgeModelContentHashSha256 = [0xEF, 0x12],
            PinnedFocusedPilotModeEnabled = true,
            PinnedFocusedPilotCloudProvider = 1,
            PackageOrigin = "reviewed",
            ArchitectureRequestId = "request-1",
            StructuralExecutionMode = StructuralExecutionMode.Mixed,
            PilotAoaiDeploymentSnapshot = "configured-deployment",
        };
        ManifestDocument manifest = new() { CreateTimeEvidencePackagePinsHashSha256 = "stale" };

        AuthorityCommitCreateTimePinBinder.BindFromRunHeader(manifest, header);

        Assert.Empty(manifest.CreateTimeEvidencePackagePins);
        Assert.Null(manifest.CreateTimeEvidencePackagePinsHashSha256);
        Assert.Equal("ABCD", manifest.CreateTimeArchitectureVersionContentHashSha256);
        Assert.Equal("EF12", manifest.CreateTimeKnowledgeModelContentHashSha256);
        Assert.True(manifest.CreateTimeFocusedPilotModeEnabled);
        Assert.Equal(1, manifest.CreateTimeFocusedPilotCloudProvider);
        Assert.Equal("reviewed", manifest.CreateTimePackageOrigin);
        Assert.Equal("request-1", manifest.CreateTimeArchitectureRequestId);
        Assert.Equal((int)StructuralExecutionMode.Mixed, manifest.CreateTimeStructuralExecutionMode);
        Assert.Equal("configured-deployment", manifest.CreateTimePilotAoaiDeploymentSnapshot);
    }

    [Fact]
    public void Header_binding_rejects_present_but_malformed_evidence_pin_json()
    {
        Assert.Throws<ConflictException>(() => AuthorityCommitCreateTimePinBinder.BindFromRunHeader(
            new ManifestDocument(),
            new RunRecord { PinnedEvidencePackagePinsJson = "{" }));
    }
}
