namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>Common-mode loss hypotheses for SecureNow contingency propagation (TB-2413).</summary>
public enum SecureNowContingencyKind
{
    ManagedIdentity = 0,
    RegionalHub = 1,
    DnsZone = 2,
    KeyVault = 3,
    MessageBroker = 4,
    CustomNode = 5,
}