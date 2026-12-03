using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.GoldenCorpus;

using FluentAssertions;

namespace ArchLucid.Core.Tests.GoldenCorpus;

[Trait("Category", "Unit")]
[Trait("Suite", "GoldenCohort")]
public sealed class GoldenCohortArchitectureRequestFactoryTests
{
    [Fact]
    public void FromCohortItem_persists_empty_transparency_trail_sections()
    {
        GoldenCohortItem item = new()
        {
            Id = "gc-trail",
            Title = "Empty trail seal",
        };

        ArchitectureRequest request = GoldenCohortArchitectureRequestFactory.FromCohortItem(item);

        request.IntakeTransparencyTrail.Should().NotBeNull();
        request.IntakeTransparencyTrail!.Asserted.Should().BeEmpty();
        request.IntakeTransparencyTrail.Inferred.Should().BeEmpty();
        request.IntakeTransparencyTrail.Skipped.Should().BeEmpty();
    }

    [Fact]
    public void FromCohortItem_uses_the_item_id_not_the_display_title_for_stable_request_identity()
    {
        ArchitectureRequest original = GoldenCohortArchitectureRequestFactory.FromCohortItem(
            new GoldenCohortItem { Id = "GC-Inventory-01", Title = "Inventory review" });
        ArchitectureRequest renamed = GoldenCohortArchitectureRequestFactory.FromCohortItem(
            new GoldenCohortItem { Id = "GC-Inventory-01", Title = "Renamed inventory review" });

        original.RequestId.Should().Be("golden-cohort-gc-inventory-01");
        renamed.RequestId.Should().Be(original.RequestId);
    }

    [Fact]
    public void FromCohortItem_throws_when_item_is_null()
    {
        Action act = () => GoldenCohortArchitectureRequestFactory.FromCohortItem(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("item");
    }
}
