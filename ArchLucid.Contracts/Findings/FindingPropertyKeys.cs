namespace ArchLucid.Contracts.Findings;

/// <summary>Well-known keys in <see cref="Finding.Properties" />.</summary>
public static class FindingPropertyKeys
{
    public const string EnforcementTier = "enforcementTier";

    public const string TechnologyLedgerRole = "technologyLedgerRole";

    public const string ProviderFamily = "providerFamily";

    public const string TechnologyLedgerEntryIds = "technologyLedgerEntryIds";

    /// <summary>Wave-15 suggestion 144: typed evidence package anchor when the engine declares one.</summary>
    public const string EvidencePackageId = "evidencePackageId";

    public const string ApprovedArchitectureRegistryEntryId = "approvedArchitectureRegistryEntryId";

    /// <summary>Explicit <see cref="DecisionGradeVerification.FindingVerifierKind"/> override.</summary>
    public const string VerifierKind = "verifierKind";

    /// <summary>Engine id of a critic that is not the producing engine.</summary>
    public const string CriticEngineId = "criticEngineId";

    /// <summary>Catalog alias for the generator at judgment time (TB-2106 / TB-2407).</summary>
    public const string GeneratorEngineCatalogAlias = "generatorEngineCatalogAlias";

    /// <summary>Catalog alias for the critic pass (TB-2407).</summary>
    public const string CriticEngineCatalogAlias = "criticEngineCatalogAlias";

    /// <summary>Catalog alias for an escalation pass (TB-2407).</summary>
    public const string EscalationEngineCatalogAlias = "escalationEngineCatalogAlias";

    /// <summary>Human approval record id when a person accepted the finding.</summary>
    public const string HumanApprovalId = "humanApprovalId";

    public const string EvidenceExamined = "evidenceExamined";

    public const string EvidenceOmitted = "evidenceOmitted";

    public const string EvidenceLimitation = "evidenceLimitation";

    public const string FalsificationDisposition = "falsificationDisposition";

    /// <summary>Stored <c>InventoryFalsificationOutcome</c> name when a deterministic probe already ran.</summary>
    public const string InventoryFalsificationOutcome = "inventoryFalsificationOutcome";

    /// <summary>
    /// FND-180 scoped <see cref="FindingVerificationProvenance"/> JSON for self-check, model, or human producers.
    /// Deterministic inventory receipts stay on their typed verification properties.
    /// </summary>
    public const string VerificationProvenanceV1 = "findingVerification.provenance.v1";
}