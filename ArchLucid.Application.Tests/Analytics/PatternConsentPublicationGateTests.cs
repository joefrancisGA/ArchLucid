using ArchLucid.Application.Analytics;

using Xunit;

namespace ArchLucid.Application.Tests.Analytics;

public sealed class PatternConsentPublicationGateTests
{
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
