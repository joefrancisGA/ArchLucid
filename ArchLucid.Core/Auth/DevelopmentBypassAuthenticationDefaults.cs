namespace ArchLucid.Core.Auth;

/// <summary>
///     Single source of truth for the DevelopmentBypass authentication scheme name
///     (Api handler + Host.Core scope-identity binding).
/// </summary>
public static class DevelopmentBypassAuthenticationDefaults
{
    public const string AuthenticationScheme = "DevelopmentBypass";
}
