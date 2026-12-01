using ArchLucid.Contracts.User;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests;

[Trait("Category", "Unit")]
public sealed class IanaTimeZonePreferenceValuesTests
{
    [Fact]
    public void NormalizeOrDefault_ReturnsEasternForBlank()
    {
        IanaTimeZonePreferenceValues.NormalizeOrDefault(null).Should().Be("America/New_York");
        IanaTimeZonePreferenceValues.NormalizeOrDefault("   ").Should().Be("America/New_York");
    }

    [Fact]
    public void NormalizeOrNull_MapsUtcAliases()
    {
        IanaTimeZonePreferenceValues.NormalizeOrNull("Etc/UTC").Should().Be("UTC");
        IanaTimeZonePreferenceValues.NormalizeOrNull("Africa/Abidjan").Should().Be("UTC");
    }

    [Fact]
    public void NormalizeOrNull_AcceptsKnownZone()
    {
        IanaTimeZonePreferenceValues.NormalizeOrNull("America/New_York").Should().Be("America/New_York");
    }

    [Fact]
    public void NormalizeOrNull_MapsLegacyWindowsIdToIana()
    {
        IanaTimeZonePreferenceValues.NormalizeOrNull(" Pacific Standard Time ").Should().Be("America/Los_Angeles");
    }

    [Fact]
    public void NormalizeOrNull_RejectsUnknownZone()
    {
        IanaTimeZonePreferenceValues.NormalizeOrNull("Not/AZone").Should().BeNull();
    }
}
