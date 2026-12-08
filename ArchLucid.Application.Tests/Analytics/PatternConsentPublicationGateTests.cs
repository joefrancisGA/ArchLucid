using ArchLucid.Application.Analytics;

using Xunit;

namespace ArchLucid.Application.Tests.Analytics;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class PatternConsentPublicationGateTests
{
    [Fact]
    public void OverlappingCohortsAreRecheckedAgainstCurrentConsentWithoutGrantingOldContributions()
    {
        var prior = Enumerable.Range(0, 6)
            .Select(_ => new PatternTenantConsent(Guid.NewGuid(), Guid.NewGuid(), true)).ToArray();
        var old = prior.Select(row => new ApprovedPatternContribution(row.TenantId, row.Version)).ToArray();
        var first = old.Take(5).ToArray();
        var second = old.Skip(1).ToArray();
        var current = prior.ToArray();
        current[2] = current[2] with { Version = Guid.NewGuid(), Permitted = false };

        foreach (var cohort in new[] { first, second })
        {
            Assert.Equal(5, PatternConsentPublicationGate.Evaluate(cohort, prior));
            Assert.Null(PatternConsentPublicationGate.Evaluate(cohort, current));
            Assert.Null(PatternConsentPublicationGate.Evaluate(cohort, current.Append(prior[2])));
            var renewed = current.Select(row => row.TenantId == current[2].TenantId
                ? row with { Permitted = true } : row).ToArray();
            Assert.Null(PatternConsentPublicationGate.Evaluate(cohort, renewed));
            Assert.Equal(5, PatternConsentPublicationGate.Evaluate(
                cohort.Append(new(current[2].TenantId, current[2].Version)), renewed));
        }
    }

    [Fact]
    public void WithdrawalWithholdsPatternWhenOnlyFourDistinctConsentingTenantsRemain()
    {
        var rows = Enumerable.Range(0, 5).Select(_ => new PatternTenantConsent(Guid.NewGuid(), Guid.NewGuid(), true)).ToArray();
        var staged = rows.Select(row => new ApprovedPatternContribution(row.TenantId, row.Version)).ToArray();
        Assert.Equal(5, PatternConsentPublicationGate.Evaluate(staged, rows));

        var withdrawn = rows[0] with { Permitted = false, Version = Guid.NewGuid() };
        Assert.Null(PatternConsentPublicationGate.Evaluate(staged.Append(staged[1]), rows.Skip(1).Append(withdrawn)));
        Assert.Null(PatternConsentPublicationGate.Evaluate(staged, rows.Skip(1).Append(withdrawn with { Permitted = true })));
        Assert.Equal(5, PatternConsentPublicationGate.Evaluate(
            staged.Append(new(withdrawn.TenantId, withdrawn.Version)),
            rows.Skip(1).Append(withdrawn with { Permitted = true })));
    }

    [Fact]
    public void MissingAndAmbiguousConsentCannotRefillTheCohort()
    {
        var rows = Enumerable.Range(0, 5).Select(_ => new PatternTenantConsent(Guid.NewGuid(), Guid.NewGuid(), true)).ToArray();
        var staged = rows.Select(row => new ApprovedPatternContribution(row.TenantId, row.Version)).ToArray();
        Assert.Null(PatternConsentPublicationGate.Evaluate(staged, rows.Skip(1)));
        Assert.Null(PatternConsentPublicationGate.Evaluate(staged, rows.Append(rows[0] with { Permitted = false })));
    }
}
