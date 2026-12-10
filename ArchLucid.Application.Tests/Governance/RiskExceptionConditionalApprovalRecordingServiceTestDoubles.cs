using ArchLucid.Application.Governance;
using ArchLucid.Application.Governance.RiskExceptions;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Persistence.ApplicationPorts.Data.Repositories;
using ArchLucid.Persistence.Data.Repositories;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

internal static class RiskExceptionConditionalApprovalRecordingServiceTestDoubles
{
    public static RiskExceptionConditionalApprovalRecordingService CreateIdle()
    {
        return new RiskExceptionConditionalApprovalRecordingService(
            Mock.Of<IRiskExceptionRepository>(),
            Mock.Of<IRiskExceptionConditionalApprovalReader>(),
            Mock.Of<IRiskExceptionConditionalApprovalWriter>(),
            new RiskExceptionConditionalApprovalRecordedPublisher(Mock.Of<IRiskExceptionConditionalApprovalRecordedListener>()),
            Mock.Of<IAuditService>(),
            NullLogger<RiskExceptionConditionalApprovalRecordingService>.Instance);
    }
}