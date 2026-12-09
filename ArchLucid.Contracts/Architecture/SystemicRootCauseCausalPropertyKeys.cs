namespace ArchLucid.Contracts.Architecture;

public static class SystemicRootCauseCausalPropertyKeys
{
    public const string ModuleAddressUniformity = "deployment.moduleAddressUniformity";

    public const string RuntimeObservationCoverage = "deployment.runtimeObservationCoverage";

    public const string SymptomResourceAlignment = "symptom.resourceAlignment";

    public const string ModuleVersionPresent = "configuration.moduleVersionPresent";

    /// <summary>
    ///     Bounded counterfactual: no competing shared-module candidate explains the same Terraform resources.
    /// </summary>
    public const string BoundedSharedCauseUniqueness = "counterfactual.sharedCauseUniqueness";
}