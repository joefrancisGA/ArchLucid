using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.AzureExtractorChunkUpload;

namespace ArchLucid.Core.Tests.Persistence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AzureExtractorChunkSessionDescriptorTests
{
    [Fact]
    public void Session_metadata_uses_the_inputs_at_descriptor_construction()
    {
        Guid workspaceId = Guid.NewGuid();
        ScopeContext initial = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = workspaceId,
            ProjectId = Guid.NewGuid(),
        };
        AzureExtractorChunkSessionDescriptor descriptor = new(initial, "  inventory.zip  ", 3, 12L);
        initial.WorkspaceId = Guid.NewGuid();
        DateTimeOffset createdUtc = new(2026, 11, 20, 8, 30, 0, TimeSpan.Zero);

        AzureExtractorChunkSessionMetadata metadata = AzureExtractorChunkSessionMetadata.FromDescriptor(descriptor, createdUtc);

        Assert.Equal(initial.TenantId, metadata.TenantId);
        Assert.Equal(workspaceId, metadata.WorkspaceId);
        Assert.Equal(initial.ProjectId, metadata.ProjectId);
        Assert.Equal("inventory.zip", metadata.OriginalFileName);
        Assert.Equal(3, metadata.TotalChunks);
        Assert.Equal(12L, metadata.DeclaredTotalBytes);
        Assert.Equal(createdUtc, metadata.CreatedUtc);
    }

    [Fact]
    public void Scope_returns_a_detached_value()
    {
        Guid projectId = Guid.NewGuid();
        AzureExtractorChunkSessionDescriptor descriptor = new(
            new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = projectId },
            "inventory.zip", 1, null);

        ScopeContext detached = descriptor.Scope;
        detached.ProjectId = Guid.NewGuid();

        Assert.Equal(projectId, descriptor.Scope.ProjectId);
    }
}
