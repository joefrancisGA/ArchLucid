using ArchLucid.Core.Runs;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Api.Configuration;

/// <summary>Explicit operator opt-in by tenant, workspace and project. No implicit or wildcard scopes.</summary>
public sealed class FindingDeduplicationPreviewOptions
{
    public const string SectionName = "Findings:EvidenceBoundDeduplicationPreview";

    public bool Enabled { get; set; }

    public ScopeContext[] AllowedScopes { get; set; } = [];

    public bool Allows(ScopeContext scope) =>
        CommittedRunEvidenceBinding.HasExplicitScope(scope) &&
        AllowedScopes?.Any(allowed =>
            allowed is not null && allowed.TenantId == scope.TenantId &&
            allowed.WorkspaceId == scope.WorkspaceId && allowed.ProjectId == scope.ProjectId) == true;
}
