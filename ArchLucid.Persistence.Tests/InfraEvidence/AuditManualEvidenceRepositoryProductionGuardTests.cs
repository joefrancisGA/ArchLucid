using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.InfraEvidence;

/// <summary>
///     GitHub #5386: product deployments must not ship a tenant-only scoped fallback
///     for <see cref="IAuditManualEvidenceRepository" />.
/// </summary>
[Trait("Suite", "Persistence")]
[Trait("Category", "Architecture")]
public sealed class AuditManualEvidenceRepositoryProductionGuardTests
{
    private static readonly string[] ScopedMethodNames =
    [
        nameof(IAuditManualEvidenceRepository.InsertSubmissionInScopeAsync),
        nameof(IAuditManualEvidenceRepository.ListByAssessmentInScopeAsync),
        nameof(IAuditManualEvidenceRepository.ListByControlInScopeAsync),
        nameof(IAuditManualEvidenceRepository.TryGetByIdInScopeAsync),
        nameof(IAuditManualEvidenceRepository.InsertArchitectureLinkInScopeAsync),
        nameof(IAuditManualEvidenceRepository.ListArchitectureLinksByAssessmentInScopeAsync),
        nameof(IAuditManualEvidenceRepository.ListArchitectureLinksByAssessmentIdsInScopeAsync),
        nameof(IAuditManualEvidenceRepository.ListArchitectureLinksByControlInScopeAsync),
    ];

    [Fact]
    public void Persistence_assembly_exposes_only_sql_and_noop_adapters()
    {
        Type[] implementations = typeof(SqlAuditManualEvidenceRepository).Assembly
            .GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .Where(type => typeof(IAuditManualEvidenceRepository).IsAssignableFrom(type))
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .ToArray();

        implementations.Should().Equal(
            typeof(NoOpAuditManualEvidenceRepository),
            typeof(SqlAuditManualEvidenceRepository));
    }

    [Theory]
    [InlineData(typeof(SqlAuditManualEvidenceRepository))]
    [InlineData(typeof(NoOpAuditManualEvidenceRepository))]
    public void Production_adapter_overrides_every_project_scoped_method(Type implementationType)
    {
        foreach (string methodName in ScopedMethodNames)
        {
            System.Reflection.MethodInfo interfaceMethod = typeof(IAuditManualEvidenceRepository)
                .GetMethods()
                .Single(method => method.Name == methodName);

            System.Reflection.InterfaceMapping map = implementationType.GetInterfaceMap(typeof(IAuditManualEvidenceRepository));
            int index = Array.IndexOf(map.InterfaceMethods, interfaceMethod);

            index.Should().BeGreaterThanOrEqualTo(0, $"{implementationType.Name} should implement {methodName}");
            map.TargetMethods[index].DeclaringType.Should().Be(
                implementationType,
                because: $"{implementationType.Name}.{methodName} must not inherit the fail-open interface default");
        }
    }
}
