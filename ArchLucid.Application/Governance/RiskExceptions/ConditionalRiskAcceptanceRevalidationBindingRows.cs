using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceRevalidationBindingRows
{
    internal static ConditionalRiskAcceptanceRevalidationBindingRow FromSelectorBinding(
        ConditionalRiskAcceptanceRevalidationSelector.Binding binding)
    {
        ArgumentNullException.ThrowIfNull(binding);

        if (!Guid.TryParse(binding.ResourceId, out Guid resourceId))
            resourceId = Guid.Empty;

        if (!Guid.TryParse(binding.AcceptanceId, out Guid riskExceptionId))
            riskExceptionId = Guid.Empty;

        DateTimeOffset expiresAtUtc = DateTimeOffset.FromUnixTimeSeconds(binding.ExpiresAtTick);

        return new ConditionalRiskAcceptanceRevalidationBindingRow(
            riskExceptionId,
            binding.FindingId,
            binding.ControlId,
            resourceId,
            binding.SurfaceTokens,
            expiresAtUtc,
            binding.PolicyRevision);
    }

    internal static ConditionalRiskAcceptanceRevalidationSelector.Binding ToSelectorBinding(
        ConditionalRiskAcceptanceRevalidationBindingRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        return new ConditionalRiskAcceptanceRevalidationSelector.Binding(
            AcceptanceId: row.RiskExceptionId.ToString("D"),
            FindingId: row.FindingId,
            ControlId: row.ControlId,
            ResourceId: row.ResourceId.ToString("D"),
            SurfaceTokens: row.SurfaceTokens,
            ExpiresAtTick: ConditionalRiskAcceptanceRevalidationBindingMapper.ToUtcTick(row.ExpiresAtUtc),
            PolicyRevision: row.PolicyRevision);
    }
}