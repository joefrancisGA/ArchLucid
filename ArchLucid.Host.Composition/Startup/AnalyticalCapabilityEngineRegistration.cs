using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.EvidenceReconciliation;
using ArchLucid.Application.InfraEvidence.EvidenceContradictions;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

namespace ArchLucid.Host.Composition.Startup;

/// <summary>Capture analytical metadata at the engine's existing registration boundary without activating it.</summary>
internal static class AnalyticalCapabilityEngineRegistration
{
    internal static void AddAnalyticalCapabilityEngine<TService, TEngine>(this IServiceCollection services, bool collection = false)
        where TService : class
        where TEngine : class, TService, AnalyticalCapability.IEngine
    {
        var descriptor = ServiceDescriptor.Scoped<TService, TEngine>();
        services.Add(descriptor);
        services.AddSingleton(new Binding(descriptor, collection, new(
            new(TEngine.CapabilityRelease, typeof(TEngine).Module.ModuleVersionId), TEngine.DescribeAnalyticalCapability())));
    }

    internal static void CompleteAnalyticalCapabilityRegistry(this IServiceCollection services)
    {
        var bindings = services.Where(d => d.ServiceType == typeof(Binding) && !d.IsKeyedService)
            .Select(d => (Binding)d.ImplementationInstance!).ToArray();
        var direct = services.Where(d => !d.IsKeyedService).ToArray();
        var tracked = bindings.Select(b => b.Descriptor).ToHashSet();

        foreach (var descriptor in direct)
        {
            if (descriptor.ImplementationType is { } implementation
                && typeof(AnalyticalCapability.IEngine).IsAssignableFrom(implementation)
                && !tracked.Contains(descriptor))
                throw new InvalidOperationException($"Analytical engine {implementation.Name} is missing capability registration.");
        }

        foreach (var binding in bindings)
        {
            var descriptor = binding.Descriptor;
            var candidates = direct.Where(d => d.ServiceType == descriptor.ServiceType).ToArray();

            if (!candidates.Contains(descriptor) || descriptor.Lifetime != ServiceLifetime.Scoped
                || (!binding.Collection && candidates.Length != 1)
                || candidates.Count(d => d.ImplementationType == descriptor.ImplementationType) != 1)
                throw new InvalidOperationException($"Analytical engine registration drift for {descriptor.ServiceType.Name}.");
        }

        if (direct.Any(d => d.ServiceType == typeof(AnalyticalCapabilityRegistry)
            || d.ServiceType == typeof(EvidenceAuthorityRegistry)))
            throw new InvalidOperationException("The analytical capability registry must be built once from the host engine registrations.");

        var registry = new AnalyticalCapabilityRegistry(bindings.Select(row => row.Metadata));
        services.AddSingleton(registry);
        services.AddSingleton(AzureEvidenceAuthorityPolicy.Create(registry));
        services.AddScoped<ScopedEvidenceReconciler>();
        services.AddScoped<EvidenceContradictionReporter>();
        services.AddScoped<EvidenceContradictionArtifact>();
        services.AddScoped<EvidenceContradictionWorkflow>();
        services.AddScoped<IEvidenceContradictionEngineeringCaseLinkQuery, EvidenceContradictionEngineeringCaseLinkQuery>();
        services.AddScoped<IEvidenceContradictionFindingsRetentionApplier, EvidenceContradictionFindingsRetentionApplier>();
        services.AddScoped<IEvidenceContradictionRetentionWorkPlanner, EvidenceContradictionRetentionWorkPlanner>();
    }

    private sealed record Binding(ServiceDescriptor Descriptor, bool Collection, AnalyticalCapability.Registration Metadata);
}
