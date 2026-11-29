using ArchLucid.Application.InfraEvidence.SecureNowPolicy;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

using static ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation;

namespace ArchLucid.Application.InfraEvidence.EvidenceReconciliation;

/// <summary>Combines verified configuration controls for the Azure Blob service, never actual connectivity.</summary>
public static class AzureStorageAccessReconciler
{
    public enum Endpoint { Unknown, BlobService, StaticWebsite }
    public enum ControlKind { AccountAnonymousAccess, ContainerAnonymousAccess, InheritedEffectivePolicy, EffectiveNetworkControl }
    public enum ControlState { Unknown, Allows, Restricts, NotApplicable }

    // EvaluationId identifies a verified, coherent effective-state assessment; it is not the account/container ETag.
    public sealed record Subject(ResourceAnalysisCoverage.Binding Binding, string AccountArmId, string ContainerArmId,
        Endpoint Endpoint, string EvaluationId);
    public sealed record Control(Subject Subject, ControlKind Kind, ControlState State, string Version,
        DateTimeOffset ObservedAt, DateTimeOffset AppliesFrom, DateTimeOffset AppliesUntil, string EvidenceReference,
        bool ProvenanceVerified, bool PermissionVerified, bool Complete);
    public sealed record Result(Outcome Outcome, Reason Reason, bool? PermittedByConfiguration,
        IReadOnlyList<Control> Evidence);

    public static Result Evaluate(Subject authorized, DateTimeOffset asOf, IReadOnlyList<Control> controls,
        bool? expectedPermittedByConfiguration = null)
    {
        ArgumentNullException.ThrowIfNull(authorized);
        ArgumentNullException.ThrowIfNull(controls);

        if (authorized.Endpoint != Endpoint.BlobService)
            return new(Outcome.NotTestable, Reason.UnsupportedEndpoint, null, []);

        if (!ValidSubject(authorized) || asOf == default || controls.Count > 32)
            return new(Outcome.NotTestable, Reason.InvalidRequest, null, []);

        var retained = controls.Where(row => row is not null && SubjectMatches(row.Subject, authorized)).ToArray();
        var scoped = Array.AsReadOnly(retained);
        var eligible = retained.Where(row => Qualifies(row, asOf)).GroupBy(row => row.Kind).ToArray();

        if (eligible.Any(group => group.Select(row => (row.State, row.Version)).Distinct().Skip(1).Any()))
            return new(Outcome.Inconclusive, Reason.StorageControlConflict, null, scoped);

        var controlsByKind = eligible.ToDictionary(group => group.Key, group => group.First().State);

        if (!controlsByKind.ContainsKey(ControlKind.AccountAnonymousAccess)
            || !controlsByKind.ContainsKey(ControlKind.ContainerAnonymousAccess))
            return new(Outcome.NotTestable, retained.Any(row => !row.PermissionVerified) ? Reason.PermissionDenied
                : Reason.MissingStorageControls, null, scoped);

        if (controlsByKind.Values.Contains(ControlState.Restricts))
            return Complete(false, Reason.StorageRestriction);

        if (!controlsByKind.ContainsKey(ControlKind.InheritedEffectivePolicy)
            || !controlsByKind.ContainsKey(ControlKind.EffectiveNetworkControl))
            return new(Outcome.NotTestable, retained.Any(row => !row.PermissionVerified) ? Reason.PermissionDenied
                : Reason.MissingStorageControls, null, scoped);

        return Complete(true, Reason.StorageConfigurationAllows);

        Result Complete(bool value, Reason reason) =>
            new(expectedPermittedByConfiguration.HasValue && expectedPermittedByConfiguration.Value != value
                ? Outcome.Refuted : Outcome.Resolved, reason, value, scoped);
    }

    private static bool Qualifies(Control row, DateTimeOffset asOf) =>
        row.ProvenanceVerified && row.PermissionVerified && row.Complete && Token(row.Version) && Token(row.EvidenceReference)
        && row.ObservedAt != default && AzurePolicyBaselineEvidence.IsFresh(row.ObservedAt, asOf)
        && row.AppliesFrom != default && row.AppliesFrom <= asOf && asOf < row.AppliesUntil
        && (row.Kind switch
        {
            ControlKind.AccountAnonymousAccess or ControlKind.ContainerAnonymousAccess =>
                row.State is ControlState.Allows or ControlState.Restricts,
            ControlKind.InheritedEffectivePolicy or ControlKind.EffectiveNetworkControl =>
                row.State is ControlState.Allows or ControlState.Restricts or ControlState.NotApplicable,
            _ => false,
        });

    private static bool ValidSubject(Subject subject)
    {
        if (subject.Binding is not { Scope: not null, EvidenceFingerprint: { Length: 64 } digest }
            || !digest.All(Uri.IsHexDigit) || !Token(subject.EvaluationId)
            || !Token(subject.AccountArmId) || !Token(subject.ContainerArmId))
            return false;

        string account = ArmResourceIdNormalizer.Normalize(subject.AccountArmId);
        string container = ArmResourceIdNormalizer.Normalize(subject.ContainerArmId);
        var parts = account.Split('/');
        string prefix = account + "/blobservices/default/containers/";

        if (parts is not ["", "subscriptions", var subscription, "resourcegroups", var group,
                "providers", "microsoft.storage", "storageaccounts", var name]
            || !Guid.TryParse(subscription, out Guid subscriptionId) || subscriptionId == Guid.Empty
            || !Token(group) || !Token(name) || !container.StartsWith(prefix, StringComparison.Ordinal))
            return false;

        string child = container[prefix.Length..];
        return child.Length is >= 3 and <= 63 && child.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-');
    }

    private static bool SubjectMatches(Subject? row, Subject target) =>
        row is not null && row.Binding == target.Binding && row.Endpoint == target.Endpoint
        && row.EvaluationId == target.EvaluationId && Token(row.AccountArmId) && Token(row.ContainerArmId)
        && ArmResourceIdNormalizer.Normalize(row.AccountArmId) == ArmResourceIdNormalizer.Normalize(target.AccountArmId)
        && ArmResourceIdNormalizer.Normalize(row.ContainerArmId) == ArmResourceIdNormalizer.Normalize(target.ContainerArmId);

    private static bool Token(string? value) =>
        value is { Length: > 0 and <= 512 } && !string.IsNullOrWhiteSpace(value) && !value.Any(char.IsControl);
}
