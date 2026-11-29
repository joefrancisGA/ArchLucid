namespace ArchLucid.Application.Common;

/// <summary>Shared capacity limits for cited semantic verification, independent of product policy.</summary>
public sealed record SemanticVerificationLimits(
    int TokenAllowance,
    decimal EstimatedUsdAllowance,
    TimeSpan CallTimeout)
{
    public static SemanticVerificationLimits Default { get; } = new(16_384, 0.25m, TimeSpan.FromSeconds(10));
}
