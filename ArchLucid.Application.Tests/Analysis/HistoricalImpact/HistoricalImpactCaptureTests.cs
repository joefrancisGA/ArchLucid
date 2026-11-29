using ArchLucid.Application.Analysis.HistoricalImpact;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalImpact;
using ArchLucid.Core.Scoping;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;

namespace ArchLucid.Application.Tests.Analysis.HistoricalImpact;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class HistoricalImpactCaptureTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Capture_selects_the_scoped_product_reader_and_rejects_a_mismatched_source(bool matching)
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        ProjectScopeKey key = ProjectScopeKey.From(scope);
        Guid id = Guid.NewGuid();
        Source projection = new(id, matching ? Product.SecureNow : Product.Authority, new string('A', 64), []);
        Mock<IScopeContextProvider> scopeProvider = new(MockBehavior.Strict);
        scopeProvider.Setup(provider => provider.GetCurrentScope()).Returns(scope);
        Mock<IHistoricalImpactStore> store = new(MockBehavior.Strict);
        if (matching)
            store.Setup(index => index.AppendAsync(key, projection, It.IsAny<CancellationToken>()))
                .ReturnsAsync(WriteResult.Created);

        Mock<IHistoricalImpactProjectionReader> authority = new(MockBehavior.Strict);
        authority.SetupGet(reader => reader.ProductKind).Returns(Product.Authority);
        Mock<IHistoricalImpactProjectionReader> secureNow = new(MockBehavior.Strict);
        secureNow.SetupGet(reader => reader.ProductKind).Returns(Product.SecureNow);
        secureNow.Setup(reader => reader.ReadAsync(scope, id, It.IsAny<CancellationToken>())).ReturnsAsync(projection);

        HistoricalImpactCapture capture = new(store.Object, scopeProvider.Object,
            [authority.Object, secureNow.Object], NullLogger<HistoricalImpactCapture>.Instance);
        await capture.CapturePublishedAsync(Product.SecureNow, id, CancellationToken.None);

        authority.Verify(reader => reader.ReadAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        secureNow.Verify(reader => reader.ReadAsync(scope, id, It.IsAny<CancellationToken>()), Times.Once);
        store.Verify(index => index.AppendAsync(It.IsAny<ProjectScopeKey>(), It.IsAny<Source>(), It.IsAny<CancellationToken>()),
            matching ? Times.Once() : Times.Never());
    }
}
