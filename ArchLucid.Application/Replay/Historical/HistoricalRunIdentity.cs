using System.Text.Json.Serialization;

using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Replay.Historical;

public sealed record HistoricalRunIdentity
{
    public HistoricalRunIdentity(ProjectScopeKey scope, HistoricalReplayProduct product, Guid runId, Guid? snapshotId, Guid? findingId)
    {
        Scope = scope ?? throw new ArgumentNullException(nameof(scope));
        Product = product;
        RunId = runId;
        SnapshotId = snapshotId;
        FindingId = findingId;
    }

    [JsonConstructor]
    public HistoricalRunIdentity(Guid tenantId, Guid workspaceId, Guid projectId, HistoricalReplayProduct product,
        Guid runId, Guid? snapshotId, Guid? findingId)
        : this(ProjectScopeKey.Create(tenantId, workspaceId, projectId), product, runId, snapshotId, findingId)
    {
    }

    [JsonIgnore]
    public ProjectScopeKey Scope { get; }
    public Guid TenantId => Scope.TenantId;
    public Guid WorkspaceId => Scope.WorkspaceId;
    public Guid ProjectId => Scope.ProjectId;
    public HistoricalReplayProduct Product { get; }
    public Guid RunId { get; }
    public Guid? SnapshotId { get; }
    public Guid? FindingId { get; }
}
