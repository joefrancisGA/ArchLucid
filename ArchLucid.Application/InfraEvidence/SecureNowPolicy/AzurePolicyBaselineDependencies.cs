using System.Text.Json;

using ArchLucid.Core.AzureExtractor;

using static ArchLucid.Application.InfraEvidence.SecureNowPolicy.AzurePolicyBaselineEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowPolicy;

internal static class AzurePolicyBaselineDependencies
{
    internal static ILookup<string, JsonElement> Index(JsonDocument? document, DateTimeOffset capture, DateTimeOffset asOf)
    {
        var rows = document?.RootElement.ValueKind == JsonValueKind.Array
            ? document.RootElement.EnumerateArray().Where(row => IsUsable(row, capture, asOf)) : [];
        return rows.ToLookup(row => Id(row, "targetArmId"), StringComparer.Ordinal);
    }

    private static bool IsUsable(JsonElement row, DateTimeOffset capture, DateTimeOffset asOf) =>
        AzureInventoryDependencyObservationParser.TryParse(row, out var observation, out _)
        && observation is { EventCount: > 0 }
        && string.Equals(observation.CollectionStatus, AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
            StringComparison.OrdinalIgnoreCase)
        && !string.IsNullOrWhiteSpace(observation.TargetArmId)
        && Date(row, "windowStartUtc") is DateTimeOffset start
        && Date(row, "windowEndUtc") is DateTimeOffset end
        && start <= end && IsFresh(capture, asOf) && IsFresh(end, asOf);

    internal static AzurePolicyBaselineDependencyAssessment Assess(
        AzurePolicyBaselineControl control, IEnumerable<JsonElement> rows)
    {
        if (control is not (AzurePolicyBaselineControl.StorageSharedKey
            or AzurePolicyBaselineControl.StorageMinimumTls or AzurePolicyBaselineControl.KeyVaultPublicNetwork))
            return new(AzurePolicyBaselineDependencyStatus.NotAssessedForControl, []);

        var observations = rows.Where(row => RelevantObservation(control, Text(row, "observationKind")))
            .Select(row => Signal(control, row)).Distinct().Order().ToArray();
        if (observations.Any(IsConflict))
            return new(AzurePolicyBaselineDependencyStatus.ObservedConflict, observations);
        if (observations.Contains(AzurePolicyBaselineDependencySignal.SasSigningMethodUnknown))
            return new(AzurePolicyBaselineDependencyStatus.PotentialConflict, observations);
        if (observations.Length == 0 || observations.Contains(AzurePolicyBaselineDependencySignal.Unknown))
            return new(AzurePolicyBaselineDependencyStatus.Unknown, observations);

        return new(AzurePolicyBaselineDependencyStatus.OnlyUnaffectedDependenciesObserved, observations);
    }

    private static bool RelevantObservation(AzurePolicyBaselineControl control, string? kind) =>
        control == AzurePolicyBaselineControl.KeyVaultPublicNetwork
            ? string.Equals(kind, AzureInventoryDependencyObservationKinds.KeyVault, StringComparison.OrdinalIgnoreCase)
            : string.Equals(kind, AzureInventoryDependencyObservationKinds.StorageBlob, StringComparison.OrdinalIgnoreCase)
                || string.Equals(kind, AzureInventoryDependencyObservationKinds.StorageQueue, StringComparison.OrdinalIgnoreCase);

    private static AzurePolicyBaselineDependencySignal Signal(AzurePolicyBaselineControl control, JsonElement row) =>
        control switch
        {
            AzurePolicyBaselineControl.StorageSharedKey => Text(row, "authenticationType")?.ToUpperInvariant() switch
            {
                "ACCOUNTKEY" or "SHAREDKEY" => AzurePolicyBaselineDependencySignal.AccountKey,
                "SERVICESAS" => AzurePolicyBaselineDependencySignal.ServiceSas,
                "ACCOUNTSAS" => AzurePolicyBaselineDependencySignal.AccountSas,
                "USERDELEGATIONSAS" => AzurePolicyBaselineDependencySignal.UserDelegationSas,
                "SAS" => AzurePolicyBaselineDependencySignal.SasSigningMethodUnknown,
                "OAUTH" or "MICROSOFTENTRA" => AzurePolicyBaselineDependencySignal.MicrosoftEntra,
                _ => AzurePolicyBaselineDependencySignal.Unknown,
            },
            AzurePolicyBaselineControl.StorageMinimumTls => AzurePolicyBaselineSettings.ParseTls(Text(row, "tlsVersion") ?? "")
                switch
                {
                    "1.0" or "1.1" => AzurePolicyBaselineDependencySignal.LegacyTls,
                    "1.2" or "1.3" => AzurePolicyBaselineDependencySignal.Tls12OrLater,
                    _ => AzurePolicyBaselineDependencySignal.Unknown,
                },
            AzurePolicyBaselineControl.KeyVaultPublicNetwork => Text(row, "networkPath")?.ToUpperInvariant() switch
            {
                "PUBLICNETWORKREQUIRED" => AzurePolicyBaselineDependencySignal.PublicNetworkRequired,
                "PRIVATEENDPOINT" => AzurePolicyBaselineDependencySignal.PrivateEndpoint,
                _ => AzurePolicyBaselineDependencySignal.Unknown,
            },
            _ => AzurePolicyBaselineDependencySignal.Unknown,
        };

    private static bool IsConflict(AzurePolicyBaselineDependencySignal signal) =>
        signal is AzurePolicyBaselineDependencySignal.AccountKey or AzurePolicyBaselineDependencySignal.ServiceSas
            or AzurePolicyBaselineDependencySignal.AccountSas or AzurePolicyBaselineDependencySignal.LegacyTls
            or AzurePolicyBaselineDependencySignal.PublicNetworkRequired;
}
