using ArchLucid.Application.Runs;

using FluentAssertions;

namespace ArchLucid.Api.Tests.Contracts;

/// <summary>
///     Keeps Application-layer buyer JSON guard aligned with OpenAPI proof-surface drift registry.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class BuyerProofSurfaceForbiddenPropertyAlignmentTests
{
    [Fact]
    public void Buyer_json_guard_covers_proof_surface_registry_forbidden_names()
    {
        ProofSurfaceContractRegistry.Surface buyerSurface = ProofSurfaceContractRegistry.Surfaces
            .Single(surface => surface.OpenApiSchemaName == "BuyerRunDetailSummaryDto");

        HashSet<string> guardNames = new(BuyerProofSurfaceJsonPropertyGuard.ForbiddenWirePropertyNames, StringComparer.Ordinal);

        foreach (string forbidden in buyerSurface.ForbiddenJsonProperties)
        {
            guardNames.Contains(forbidden).Should().BeTrue(
                $"BuyerProofSurfaceJsonPropertyGuard must include '{forbidden}' from ProofSurfaceContractRegistry.");
        }
    }
}