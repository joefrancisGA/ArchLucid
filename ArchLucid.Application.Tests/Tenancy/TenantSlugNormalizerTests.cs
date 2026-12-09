using ArchLucid.Application.Tenancy;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Tenancy;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TenantSlugNormalizerTests
{
    [Theory]
    [InlineData("Acme Corp", "acme-corp")]
    [InlineData("  SaaS-1  ", "saas-1")]
    [InlineData("a.b_c d", "a-b-c-d")]
    public void FromName_produces_expected_slug(string name, string expected)
    {
        string slug = TenantSlugNormalizer.FromName(name);

        slug.Should().Be(expected);
    }

    [SkippableFact]
    public void FromName_throws_when_no_alphanumeric()
    {
        Action act = () => TenantSlugNormalizer.FromName("---");

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void FromName_throws_when_name_is_whitespace_only()
    {
        Action act = () => TenantSlugNormalizer.FromName("   ");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void FromName_throws_when_name_is_empty()
    {
        Action act = () => TenantSlugNormalizer.FromName("");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void FromName_truncates_slug_longer_than_one_hundred_characters()
    {
        string longName = new('a', 120);

        string slug = TenantSlugNormalizer.FromName(longName);

        slug.Length.Should().BeLessThanOrEqualTo(100);
        slug.Should().Be(new string('a', 100));
    }
}
