using System.Text.Json;

using ArchLucid.Application.Assurance.Fnd140;

namespace ArchLucid.Assurance.Fnd140;

/// <summary>
/// SecureNow FND-140 receipt entry: uses production FND-137–139 evaluators until a dedicated SN pipeline exists.
/// Receipt bytes must match ArchLucid for the same harness request (see test_fnd140_securenow_parity.py).
/// </summary>
internal static class SecureNowFnd140ReceiptBoundary
{
    internal const string BoundaryId = "SecureNow.ConditionalRiskAcceptance.Fnd138Fnd139SharedBoundary.v1";

    internal static JsonElement Evaluate(JsonElement request) =>
        ConditionalRiskAcceptanceProductReceiptEvaluator.EvaluateRequest(request, "SecureNow");
}