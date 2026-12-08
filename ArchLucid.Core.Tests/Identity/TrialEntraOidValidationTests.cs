using ArchLucid.Core.Identity;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Identity;

[Trait("Category", "Unit")]
public sealed class TrialEntraOidValidationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TryValidateLength_allows_missing_oid(string? entraOid)
    {
        bool valid = TrialEntraOidValidation.TryValidateLength(entraOid, out string? errorMessage);

        valid.Should().BeTrue();
        errorMessage.Should().BeNull();
    }

    [Fact]
    public void TryValidateLength_allows_oid_at_column_limit_after_trim()
    {
        string oid = new string('a', TrialIdentityUserFieldLimits.LinkedEntraOidMaxLength);

        bool valid = TrialEntraOidValidation.TryValidateLength($"  {oid}  ", out string? errorMessage);

        valid.Should().BeTrue();
        errorMessage.Should().BeNull();
    }

    [Fact]
    public void TryValidateLength_rejects_oid_longer_than_column_limit()
    {
        string oid = new string('b', TrialIdentityUserFieldLimits.LinkedEntraOidMaxLength + 1);

        bool valid = TrialEntraOidValidation.TryValidateLength(oid, out string? errorMessage);

        valid.Should().BeFalse();
        errorMessage.Should().Contain(TrialIdentityUserFieldLimits.LinkedEntraOidMaxLength.ToString());
    }
}