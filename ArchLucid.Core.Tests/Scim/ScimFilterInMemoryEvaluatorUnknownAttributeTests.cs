using ArchLucid.Core.Scim.Filtering;
using ArchLucid.Core.Scim.Models;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Scim;

[Trait("Category", "Unit")]
public sealed class ScimFilterInMemoryEvaluatorUnknownAttributeTests
{
    [Fact]
    public void Unknown_attribute_ne_throws_instead_of_matching_every_user()
    {
        ScimUserRecord user = new()
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            UserName = "alice@example.com",
            DisplayName = "Alice",
            Active = true,
        };

        ScimComparisonNode filter = new("unknownAttr", "ne", "x");

        Action act = () => ScimFilterInMemoryEvaluator.Matches(user, filter);

        act.Should().Throw<ScimFilterSqlException>()
            .WithMessage("*Unknown attribute*unknownAttr*");
    }

    [Fact]
    public void Unknown_attribute_eq_throws()
    {
        ScimUserRecord user = new()
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            UserName = "bob@example.com",
            Active = false,
        };

        Action act = () => ScimFilterInMemoryEvaluator.Matches(
            user,
            new ScimComparisonNode("notARealField", "eq", "value"));

        act.Should().Throw<ScimFilterSqlException>();
    }
}