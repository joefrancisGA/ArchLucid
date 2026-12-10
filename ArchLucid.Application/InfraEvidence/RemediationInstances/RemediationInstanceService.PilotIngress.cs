using ArchLucid.Application.InfraEvidence.PilotIngress;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.InfraEvidence.PilotIngress;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.Extensions.Options;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

public sealed partial class RemediationInstanceService
{
    private readonly SecureNowCoverageReceiptReader _pilotIngressCoverageReceiptReader =
        pilotIngressCoverageReceiptReader ?? new();

    private readonly IOptionsMonitor<AnalysisStageExecutionOptions>? _pilotIngressExecutionOptions =
        pilotIngressExecutionOptions;

    private readonly PilotIngressTicketClosureGate _pilotIngressClosureGate = new();

    private PilotTicketClosureDecisionV1 EvaluatePilotClosure(
        RemediationInstanceRecord instance,
        PilotIngressPathIdentityV1 originalIdentity,
        PathAnalysisEvidenceRecordV1 evidence,
        bool verificationPassed,
        DateTime? executionCapturedUtc,
        DateTime? verificationCapturedUtc,
        DateTime decidedUtc) =>
        _pilotIngressClosureGate.Evaluate(
            instance.FindingId,
            instance.InstanceId,
            originalIdentity,
            evidence,
            verificationPassed,
            executionCapturedUtc,
            verificationCapturedUtc,
            decidedUtc);
}