using ArchLucid.Application.Governance;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceAuditControlRevalidationTouchIdsTests
{
    [Fact]
    public async Task Collect_includes_guid_and_catalog_control_number_when_present()
    {
        Guid tenantId = Guid.NewGuid();
        Guid frameworkId = Guid.NewGuid();
        Guid controlId = Guid.NewGuid();

        Mock<IAuditFrameworkRepository> frameworks = new(MockBehavior.Strict);
        frameworks.Setup(r => r.ListControlsAsync(tenantId, frameworkId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new AuditControlRecord
                {
                    ControlId = controlId,
                    FrameworkId = frameworkId,
                    TenantId = tenantId,
                    ControlNumber = "control-a",
                    Title = "title",
                },
            ]);

        IReadOnlyList<string> touchIds = await ConditionalRiskAcceptanceAuditControlRevalidationTouchIds.CollectAsync(
            frameworks.Object,
            tenantId,
            frameworkId,
            controlId,
            CancellationToken.None);

        touchIds.Should().BeEquivalentTo([controlId.ToString("D"), "control-a"]);
    }

    [Fact]
    public async Task Collect_returns_guid_only_when_framework_repository_is_null()
    {
        Guid controlId = Guid.NewGuid();

        IReadOnlyList<string> touchIds = await ConditionalRiskAcceptanceAuditControlRevalidationTouchIds.CollectAsync(
            auditFrameworkRepository: null,
            tenantId: Guid.NewGuid(),
            frameworkId: Guid.NewGuid(),
            controlId,
            CancellationToken.None);

        touchIds.Should().ContainSingle().Which.Should().Be(controlId.ToString("D"));
    }
}