namespace ArchLucid.Core.InfraEvidence;

/// <summary>
///     Whether management-plane key retrieval can enable data-plane access when <c>disableLocalAuth</c> is false or unset.
/// </summary>
public enum AzureInventoryDisableLocalAuthPosture
{
    /// <summary>Keys are disabled; Contributor list-keys does not create a data-plane path.</summary>
    LocalAuthDisabled = 0,

    /// <summary><c>disableLocalAuth</c> is explicitly false.</summary>
    LocalAuthEnabled = 1,

    /// <summary>Property is absent or unreadable; platform default allows key auth until proven otherwise.</summary>
    LocalAuthAllowedPlatformDefault = 2,
}