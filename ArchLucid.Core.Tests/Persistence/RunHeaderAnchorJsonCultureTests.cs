using System.Globalization;

using ArchLucid.Core.Persistence;
using ArchLucid.Persistence.Models;

namespace ArchLucid.Core.Tests.Persistence;

[Trait("Category", "Unit")]
public sealed class RunHeaderAnchorJsonCultureTests
{
    [Theory]
    [InlineData("en-US")]
    [InlineData("fr-FR")]
    public void Committed_header_treats_an_invariant_decimal_string_as_the_same_json_number(string cultureName)
    {
        CultureInfo priorCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
            Guid runId = Guid.NewGuid();
            Guid manifestId = Guid.NewGuid();
            RunRecord persisted = new()
            {
                RunId = runId,
                GoldenManifestId = manifestId,
                GovernanceScopeJson = """{"budgetFactor":1.25}""",
            };
            RunRecord proposed = new()
            {
                RunId = runId,
                GoldenManifestId = manifestId,
                GovernanceScopeJson = """{"budgetFactor":"1.25"}""",
            };

            CommittedRunHeaderAnchorGuard.EnsureAnchorsUnchangedIfCommitted(persisted, proposed);
        }
        finally
        {
            CultureInfo.CurrentCulture = priorCulture;
        }
    }
}
