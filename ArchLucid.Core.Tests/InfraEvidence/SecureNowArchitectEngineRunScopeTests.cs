using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecureNowArchitectEngineRunScopeTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Neighborhood_seeds_are_a_snapshot_of_the_callers_collection(bool useFactory)
    {
        Guid originalSeed = Guid.NewGuid();
        Guid laterSeed = Guid.NewGuid();
        HashSet<Guid> input = [originalSeed];
        SecureNowArchitectEngineRunScope scope = useFactory
            ? SecureNowArchitectEngineRunScope.Neighborhood(input)
            : new SecureNowArchitectEngineRunScope { SeedCloudResourceIds = input };

        input.Remove(originalSeed);
        input.Add(laterSeed);

        Assert.False(scope.IsFullEstate);
        Assert.True(scope.SeedCloudResourceIds.SetEquals([originalSeed]));
    }

    [Fact]
    public void Full_estate_has_no_mutable_seed_collection()
    {
        SecureNowArchitectEngineRunScope scope = SecureNowArchitectEngineRunScope.FullEstate();

        Assert.True(scope.IsFullEstate);
        Assert.Empty(scope.SeedCloudResourceIds);
        Assert.IsNotType<HashSet<Guid>>(scope.SeedCloudResourceIds);
    }
}
