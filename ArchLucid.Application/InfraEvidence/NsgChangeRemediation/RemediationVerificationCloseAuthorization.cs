using ArchLucid.Application.InfraEvidence.PilotIngress;

namespace ArchLucid.Application.InfraEvidence.NsgChangeRemediation;

/// <summary>Composes pilot ingress and NSG session-containment close gates on persisted verification JSON.</summary>
public static class RemediationVerificationCloseAuthorization
{
    public static bool TryAuthorizeAutomaticClose(string? verificationResultJson, out string? failureMessage)
    {
        if (!NsgChangeRemediationCloseAuthorization.TryAuthorizeAutomaticClose(verificationResultJson, out failureMessage))
            return false;

        if (!PilotIngressCloseAuthorization.TryAuthorizeAutomaticClose(verificationResultJson, out failureMessage))
            return false;

        failureMessage = null;

        return true;
    }
}