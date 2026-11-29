using System.Collections.Frozen;
using System.Security.Cryptography;
using System.Text;

using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.OperationalDependencies;

internal sealed record OperationalPrivateDnsLinkCapture(OperationalDependencySnapshot Source,
    IReadOnlyList<OperationalPrivateDnsLinkOption> Options, bool OptionsTruncated, OperationalPrivateDnsLinkOption? Selected,
    IReadOnlySet<string> Datastores, IReadOnlySet<string> NetworkClients,
    IReadOnlySet<(string EndpointId, string DatastoreId)> EndpointTargets)
{
    private const int OptionBudget = 200;
    private const string ZoneType = "Microsoft.Network/privateDnsZones";
    private const string NetworkType = "Microsoft.Network/virtualNetworks";

    internal static OperationalPrivateDnsLinkCapture? Read(OperationalDependencySnapshot source,
        AzureInventorySnapshotDetailReadModel snapshot, bool includeCatalog, string? selectedId, CancellationToken ct)
    {
        if (!includeCatalog && selectedId is null)
            return null;
        if (selectedId is not null && (selectedId.Length != 64 || !selectedId.All(char.IsAsciiHexDigit)))
            return null;

        var assets = snapshot.Resources.GroupBy(row => ArmResourceIdNormalizer.Normalize(row.AzureResourceId), StringComparer.Ordinal)
            .Where(group => group.Count() == 1 && !group.Single().IsUnknownType && ValidArm(group.Key))
            .ToDictionary(group => group.Key, group => group.Single().ResourceType, StringComparer.Ordinal);
        var links = new Dictionary<string, OperationalPrivateDnsLinkOption>(StringComparer.Ordinal);
        List<AzureInventoryRelationshipArmTriple> triples = [];
        foreach (var relationship in snapshot.Relationships)
        {
            ct.ThrowIfCancellationRequested();
            if (relationship.DeclaredConnectionId is not null || relationship.ProvenanceKind != ProvenanceKind.ObservedFact)
                continue;

            string from = ArmResourceIdNormalizer.Normalize(relationship.FromAzureResourceId);
            string to = ArmResourceIdNormalizer.Normalize(relationship.ToAzureResourceId);
            if (!assets.ContainsKey(from) || !assets.ContainsKey(to))
                continue;

            bool isLink = TryMatch(relationship, AzureInventoryRelationshipAssociationTypes.PrivateDnsVnetLink, out string? linkSource);
            if (isLink && ExactType(from, assets[from], ZoneType) && ExactType(to, assets[to], NetworkType))
            {
                string pair = from + "|" + to;
                string id = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(pair)));
                if (includeCatalog || id == selectedId)
                {
                    links.TryAdd(id, new OperationalPrivateDnsLinkOption(id, "arm:" + from, "arm:" + to,
                        $"{Leaf(from)} → {Leaf(to)}", new OperationalDependencyCoverageCitation(source.SnapshotId,
                            pair, AzureInventoryRelationshipAssociationTypes.PrivateDnsVnetLink, nameof(ProvenanceKind.ObservedFact), linkSource)));
                }
                if (selectedId is not null)
                    triples.Add(new AzureInventoryRelationshipArmTriple(from, to, linkSource));
                continue;
            }

            if (selectedId is not null && TryCandidateRule(relationship, out string? candidateSource))
                triples.Add(new AzureInventoryRelationshipArmTriple(from, to, candidateSource));
        }

        OperationalPrivateDnsLinkOption[] options = includeCatalog ? links.Values.OrderBy(link => link.Label, StringComparer.Ordinal)
            .ThenBy(link => link.Id, StringComparer.Ordinal).Take(OptionBudget).ToArray() : [];
        OperationalPrivateDnsLinkOption? selected = selectedId is null ? null : links.GetValueOrDefault(selectedId);
        if (selected is null)
            return new OperationalPrivateDnsLinkCapture(source, Array.AsReadOnly(options), includeCatalog && links.Count > OptionBudget,
                null, FrozenSet<string>.Empty, FrozenSet<string>.Empty, FrozenSet<(string, string)>.Empty);

        var join = AzureInventoryPrivateEndpointDnsJoinIndex.Build(triples);
        string zone = selected.ZoneId[4..];
        string vnet = selected.NetworkId[4..];
        HashSet<string> endpoints = triples.Where(row => row.InferenceSource == "inventory-pe-dns-zone-group" && row.ToAzureResourceId == zone)
            .Select(row => row.FromAzureResourceId).ToHashSet(StringComparer.Ordinal);
        var endpointTargets = join.PrivateEndpointToTargetArmIds.Where(pair => endpoints.Contains(pair.Key))
            .SelectMany(pair => pair.Value.Select(target => (EndpointId: "arm:" + pair.Key, DatastoreId: "arm:" + target)))
            .Where(pair => OperationalDatastorePublicAccessCapture.IsSupportedStorageId(pair.DatastoreId)).ToFrozenSet();
        var stores = endpointTargets.Select(pair => pair.DatastoreId).ToFrozenSet(StringComparer.Ordinal);
        var clients = join.ComputeToVnetArmIds.Where(pair => pair.Value.Contains(vnet)).Select(pair => "arm:" + pair.Key)
            .ToFrozenSet(StringComparer.Ordinal);
        return new OperationalPrivateDnsLinkCapture(source, Array.AsReadOnly(options), includeCatalog && links.Count > OptionBudget,
            selected, stores, clients, endpointTargets);
    }

    private static bool TryCandidateRule(AzureInventoryResourceRelationshipReadModel relationship, out string? source) =>
        TryMatch(relationship, AzureInventoryRelationshipAssociationTypes.AppServiceToSubnet, out source)
        || TryMatch(relationship, AzureInventoryRelationshipAssociationTypes.VmToNic, out source)
        || TryMatch(relationship, AzureInventoryRelationshipAssociationTypes.NicToSubnet, out source)
        || TryMatch(relationship, AzureInventoryRelationshipAssociationTypes.PrivateEndpointTarget, out source)
        || TryMatch(relationship, AzureInventoryRelationshipAssociationTypes.PeDnsZoneGroup, out source);

    private static bool TryMatch(AzureInventoryResourceRelationshipReadModel relationship, string association, out string? source)
    {
        source = null;
        if (!AzureInventoryRelationshipAssociationTypes.TryGet(association, out var definition) || definition is null)
            return false;

        bool expectedRule = string.Equals(relationship.InferenceSource, definition.DefaultInferenceSource, StringComparison.OrdinalIgnoreCase);
        if (!(string.Equals(relationship.RelationshipType, association, StringComparison.OrdinalIgnoreCase)
                && (relationship.InferenceSource is null || expectedRule))
            && !(expectedRule && string.Equals(relationship.RelationshipType, definition.DefaultGraphEdgeType, StringComparison.OrdinalIgnoreCase)))
            return false;

        source = definition.DefaultInferenceSource;
        return true;
    }

    private static bool ExactType(string id, string type, string expected)
    {
        string[] parts = id[1..].Split('/');
        return parts.Length == 8 && parts.All(part => part.Length > 0) && parts[2] == "resourcegroups"
            && parts[4] == "providers" && string.Equals(type, expected, StringComparison.OrdinalIgnoreCase)
            && string.Equals(parts[5] + "/" + parts[6], expected, StringComparison.OrdinalIgnoreCase);
    }

    private static bool ValidArm(string id) => id.StartsWith("/subscriptions/", StringComparison.Ordinal)
        && id.Contains("/providers/", StringComparison.Ordinal) && id.Length <= 2040
        && !id.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c is '|' or '?' or '#');

    private static string Leaf(string id) => id[(id.LastIndexOf('/') + 1)..];
}
