using ArchLucid.Contracts.Common;

namespace ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

/// <summary>Versioned declarations of what a registered analytical engine can evaluate, not what it has evaluated.</summary>
public static class AnalyticalCapability
{
    public const int ContractVersion = 1;

    public enum Product { ArchLucid = 1, SecureNow = 2 }
    public enum Applicability { Unknown, Applicable, Unsupported, NotApplicable }
    public enum EvidenceStatus { NotAssessed, Complete, Missing, Unknown }
    public enum Reason
    {
        InvalidQuery,
        InvalidObservations,
        EngineNotRegistered,
        EngineVersionMismatch,
        EngineBuildMismatch,
        EvidenceSchemaMismatch,
        CapabilityNotDeclared,
        ApplicabilityFactUnknown,
        ApplicabilityConditionNotMet,
        Declared,
    }

    public sealed record EngineKey(Product Product, string Id);
    public sealed record EngineRelease(EngineKey Engine, int Revision);
    public sealed record Deployment(EngineRelease Release, Guid ModuleBuildId);

    /// <summary>Identifies the input projection contract, not the Azure ARM API version.</summary>
    public sealed record EvidenceSchema(string Id, int Revision);

    public sealed record ApplicabilityCondition(string VerifiedFact, bool RequiredValue);
    public sealed record EvidenceGroup(IReadOnlyList<string> AnyOf);

    /// <summary>All conditions must match. Every evidence group must have at least one verified member.</summary>
    public sealed record Rule(CloudProvider Provider, string ResourceType, string SecurityDimension,
        IReadOnlyList<string> RelevantProperties, IReadOnlyList<EvidenceGroup> RequiredEvidence,
        IReadOnlyList<ApplicabilityCondition> Conditions);

    public sealed record Declaration(int SchemaVersion, EngineRelease Release, EvidenceSchema EvidenceSchema,
        IReadOnlyList<Rule> Rules);

    public sealed record Registration(Deployment Deployment, Declaration Declaration);

    public sealed record Query(EngineRelease Release, CloudProvider Provider, string ResourceType, string SecurityDimension,
        EvidenceSchema? ObservedSchema, Guid? ExpectedModuleBuildId = null)
    {
        public static Query ForAzureInventory(EngineRelease release, AzureInventoryResourceRecord resource,
            string securityDimension, EvidenceSchema? observedSchema, Guid? expectedModuleBuildId = null)
        {
            ArgumentNullException.ThrowIfNull(resource);
            return new(release, CloudProvider.Azure, resource.ResourceType, securityDimension, observedSchema, expectedModuleBuildId);
        }
    }

    /// <summary>
    /// Facts and evidence are assessed upstream from already authorized, scoped inputs.
    /// True and false are explicit observations. A missing key means unknown, not false.
    /// </summary>
    public sealed record Observations(IReadOnlyDictionary<string, bool> VerifiedFacts,
        IReadOnlyDictionary<string, bool> VerifiedEvidence);

    public sealed record EvidenceRequirement(EvidenceGroup Group, EvidenceStatus Status);
    public sealed record Assessment(Applicability Applicability, Reason Reason, Deployment? Deployment,
        EvidenceSchema? RequiredSchema, Rule? Declaration, EvidenceStatus Evidence, IReadOnlyList<EvidenceRequirement> EvidenceDetails);

    /// <summary>Opt-in for an existing engine's actual host registration. The declaration must match its current release.</summary>
    public interface IEngine
    {
        static abstract EngineRelease CapabilityRelease { get; }
        static abstract Declaration DescribeAnalyticalCapability();
    }
}
