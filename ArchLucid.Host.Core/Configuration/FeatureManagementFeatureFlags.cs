using ArchLucid.Core.Configuration;

using Microsoft.Extensions.Configuration;
using Microsoft.FeatureManagement;

namespace ArchLucid.Host.Core.Configuration;

/// <summary>Delegates to <see cref="IFeatureManager"/>, honoring the product's explicit authority queue override.</summary>
public sealed class FeatureManagementFeatureFlags(
    IFeatureManager featureManager,
    IConfiguration? authorityQueueOverride) : IFeatureFlags
{
    public FeatureManagementFeatureFlags(IFeatureManager featureManager) : this(featureManager, null)
    {
    }

    private readonly IFeatureManager _featureManager =
        featureManager ?? throw new ArgumentNullException(nameof(featureManager));

    /// <inheritdoc />
    public Task<bool> IsEnabledAsync(string featureName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(featureName);

        if (string.Equals(featureName, AuthorityPipelineFeatureFlags.AsyncAuthorityPipeline, StringComparison.OrdinalIgnoreCase)
            && bool.TryParse(authorityQueueOverride?[AuthorityPipelineFeatureFlags.AsyncAuthorityPipeline], out bool enabled))
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(enabled);
        }

        return _featureManager.IsEnabledAsync(featureName, cancellationToken);
    }
}
