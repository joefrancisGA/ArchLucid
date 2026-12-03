using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.ApprovedArchitectureRegistry;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class ApprovedArchitectureRegistryEntryFindingResolverTests
{
    [Fact]
    public void Resolve_returns_matching_entry_when_property_present()
    {
        Guid entryId = Guid.NewGuid();
        Finding finding = new()
        {
            Properties =
            {
                [FindingPropertyKeys.ApprovedArchitectureRegistryEntryId] = entryId.ToString("D"),
            },
        };

        ApprovedArchitectureRegistryEntry expected = new() { EntryId = entryId, DisplayName = "Golden" };
        IReadOnlyList<ApprovedArchitectureRegistryEntry> entries = [expected];

        ApprovedArchitectureRegistryEntry? resolved =
            ApprovedArchitectureRegistryEntryFindingResolver.Resolve(finding, entries);

        resolved.Should().NotBeNull();
        resolved!.EntryId.Should().Be(entryId);
    }

    [Fact]
    public void Resolve_returns_null_for_unknown_entry_id()
    {
        Finding finding = new()
        {
            Properties =
            {
                [FindingPropertyKeys.ApprovedArchitectureRegistryEntryId] = Guid.NewGuid().ToString("D"),
            },
        };

        IReadOnlyList<ApprovedArchitectureRegistryEntry> entries =
            [new ApprovedArchitectureRegistryEntry { EntryId = Guid.NewGuid() }];

        ApprovedArchitectureRegistryEntry? resolved =
            ApprovedArchitectureRegistryEntryFindingResolver.Resolve(finding, entries);

        resolved.Should().BeNull();
    }

    [Fact]
    public void Resolve_returns_null_when_property_missing_or_invalid()
    {
        Finding missing = new();
        IReadOnlyList<ApprovedArchitectureRegistryEntry> entries = [];

        ApprovedArchitectureRegistryEntry? resolvedMissing =
            ApprovedArchitectureRegistryEntryFindingResolver.Resolve(missing, entries);

        resolvedMissing.Should().BeNull();

        Finding invalid = new()
        {
            Properties = { [FindingPropertyKeys.ApprovedArchitectureRegistryEntryId] = "not-a-guid" },
        };

        ApprovedArchitectureRegistryEntry? resolvedInvalid =
            ApprovedArchitectureRegistryEntryFindingResolver.Resolve(invalid, entries);

        resolvedInvalid.Should().BeNull();
    }
}
