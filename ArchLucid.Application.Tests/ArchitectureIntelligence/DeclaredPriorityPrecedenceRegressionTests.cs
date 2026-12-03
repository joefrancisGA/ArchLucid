using ArchLucid.Application.ArchitectureIntelligence;

namespace ArchLucid.Application.Tests.ArchitectureIntelligence;

[Trait("Category", "Unit")]
public sealed class DeclaredPriorityPrecedenceRegressionTests
{
    [Fact]
    public void Normalize_keeps_position_of_last_canonical_occurrence()
    {
        string[] priorities = ["Security over Cost", "Cost over Security", " SECURITY over COST "];

        Assert.Equal(
            ["cost over security", "security over cost"],
            ClosedLoopDeclaredPrioritiesNormalizer.Normalize(priorities));
    }

    [Fact]
    public void NormalizeForDisplay_keeps_the_user_label_that_last_set_the_precedence()
    {
        string[] priorities = ["Security over Cost", "Cost over Security", " SECURITY over COST "];

        Assert.Equal(
            ["Cost over Security", "SECURITY over COST"],
            ClosedLoopDeclaredPrioritiesNormalizer.NormalizeForDisplay(priorities));
    }
}
