using Microsoft.Extensions.Configuration;

namespace ArchLucid.Host.Composition.Composition;

/// <summary>
///     FND-196 boot proof: three capabilities without <c>AddAuthorityCapability</c>.
///     Production hosts leave <see cref="SectionKey"/> unset or false.
/// </summary>
internal static class CompositionAuthorityOmissionMode
{
    internal const string SectionKey = "ArchLucid:Composition:AuthorityCapabilityOmitted";

    internal static bool IsActive(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        return configuration.GetValue<bool>(SectionKey);
    }

}