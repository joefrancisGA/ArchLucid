namespace ArchLucid.Core.InfraEvidence.PilotIngress;

/// <summary>Stable ingress path identity for the public load-balancer pilot (FND-200).</summary>
public sealed class PilotIngressPathIdentityV1
{
    public Guid PathId
    {
        get;
        init;
    }

    public string CanonicalHopHashHex
    {
        get;
        init;
    } = string.Empty;

    public Guid? IngressCloudResourceId
    {
        get;
        init;
    }

    public Guid? TargetCloudResourceId
    {
        get;
        init;
    }

    public string ProtocolPortFingerprint
    {
        get;
        init;
    } = string.Empty;
}