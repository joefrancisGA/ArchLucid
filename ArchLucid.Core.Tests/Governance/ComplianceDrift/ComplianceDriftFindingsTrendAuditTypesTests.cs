using ArchLucid.Core.Audit;
using ArchLucid.Core.Governance.ComplianceDrift;

namespace ArchLucid.Core.Tests.Governance.ComplianceDrift;

[Trait("Category", "Unit")]
public sealed class ComplianceDriftFindingsTrendAuditTypesTests
{
    [Fact]
    public void Opened_exposes_a_read_only_catalog_with_the_original_event_id()
    {
        IReadOnlyList<string> eventTypes = ComplianceDriftFindingsTrendAuditTypes.Opened;

        Assert.IsNotType<string[]>(eventTypes);
        IList<string> list = Assert.IsAssignableFrom<IList<string>>(eventTypes);
        Assert.Throws<NotSupportedException>(() => { list[0] = eventTypes[0]; });
        Assert.Equal([AuditEventTypes.FindingsSnapshotSealed], eventTypes);
    }

    [Fact]
    public void Resolved_exposes_a_read_only_catalog_with_the_original_event_ids_in_order()
    {
        IReadOnlyList<string> eventTypes = ComplianceDriftFindingsTrendAuditTypes.Resolved;

        Assert.IsNotType<string[]>(eventTypes);
        IList<string> list = Assert.IsAssignableFrom<IList<string>>(eventTypes);
        Assert.Throws<NotSupportedException>(() => { list[0] = eventTypes[0]; });
        Assert.Equal(
            [
                AuditEventTypes.FindingReviewApproved,
                AuditEventTypes.FindingReviewRejected,
                AuditEventTypes.FindingReviewOverridden,
            ],
            eventTypes);
    }
}
