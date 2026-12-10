using ArchLucid.Application.InfraEvidence.OperationalSecurityFindings;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.TestSupport.InfraEvidence;

/// <summary>
///     Single construction seam for <see cref="OperationalSecurityFindingIngestService"/> in tests.
///     Prefer this over scattered <c>new OperationalSecurityFindingIngestService(...)</c> so ctor
///     arity changes (logger, unit-of-work, crosswalk) update one place and stop FND-061 CS7036 cascades.
/// </summary>
public static class OperationalSecurityFindingIngestTestFactory
{
    public static OperationalSecurityFindingIngestService Create(
        IOperationalSecurityFindingRepository repository,
        ISecurityEvidencePathRepository? pathRepository = null,
        ISecurityEvidencePathSearchCoverageRepository? searchCoverageRepository = null,
        IAuditService? auditService = null,
        IArchLucidUnitOfWorkFactory? unitOfWorkFactory = null,
        ILogger<OperationalSecurityFindingIngestService>? logger = null,
        ISecurityCrosswalkService? crosswalk = null)
    {
        ArgumentNullException.ThrowIfNull(repository);

        IAuditService resolvedAudit = auditService ?? CreateCompletingAuditService();

        return new OperationalSecurityFindingIngestService(
            repository,
            pathRepository ?? EmptyPathRepository(),
            searchCoverageRepository ?? SecurityEvidencePathSearchCoverageTestDoubles.Empty(),
            resolvedAudit,
            unitOfWorkFactory ?? ArchLucidUnitOfWorkTestDoubles.InMemoryModeFactory(),
            logger ?? NullLogger<OperationalSecurityFindingIngestService>.Instance,
            crosswalk);
    }

    public static ISecurityEvidencePathRepository EmptyPathRepository() => new Mock<ISecurityEvidencePathRepository>().Object;

    private static IAuditService CreateCompletingAuditService()
    {
        Mock<IAuditService> auditService = new();
        auditService
            .Setup(service => service.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return auditService.Object;
    }
}
