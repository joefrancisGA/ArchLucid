using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Moq;

namespace ArchLucid.TestSupport.InfraEvidence;

public static class SecurityEvidencePathSearchCoverageTestDoubles
{
    public static ISecurityEvidencePathSearchCoverageRepository Empty()
    {
        Mock<ISecurityEvidencePathSearchCoverageRepository> repository = new();

        repository
            .Setup(item => item.ListBySnapshotAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        return repository.Object;
    }
}