using ArchLucid.Application.Governance;
using ArchLucid.Application.Governance.RiskExceptions;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.ApplicationPorts.Data.Repositories;
using ArchLucid.Persistence.Data.Repositories;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.TestSupport.Governance;

/// <summary>
///     Moq cannot substitute <see cref="RiskExceptionConditionalApprovalRecordingService"/> (sealed primary constructor).
/// </summary>
public static class RiskExceptionConditionalApprovalRecordingTestSupport
{
    public static RiskExceptionConditionalApprovalRecordingService Create(
        IRiskExceptionRepository? riskExceptionRepository = null,
        IRiskExceptionConditionalApprovalReader? conditionalApprovalReader = null,
        IRiskExceptionConditionalApprovalWriter? conditionalApprovalWriter = null,
        RiskExceptionConditionalApprovalRecordedPublisher? recordedPublisher = null,
        IAuditService? auditService = null)
    {
        IRiskExceptionConditionalApprovalRecordedListener listener =
            Mock.Of<IRiskExceptionConditionalApprovalRecordedListener>();

        return new RiskExceptionConditionalApprovalRecordingService(
            riskExceptionRepository ?? Mock.Of<IRiskExceptionRepository>(),
            conditionalApprovalReader ?? Mock.Of<IRiskExceptionConditionalApprovalReader>(),
            conditionalApprovalWriter ?? Mock.Of<IRiskExceptionConditionalApprovalWriter>(),
            recordedPublisher ?? new RiskExceptionConditionalApprovalRecordedPublisher(listener),
            auditService ?? Mock.Of<IAuditService>(),
            NullLogger<RiskExceptionConditionalApprovalRecordingService>.Instance);
    }
}