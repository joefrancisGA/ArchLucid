using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;

using FluentAssertions;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
public sealed class KubernetesJsonPodSecurityContextSupplementalGroupsSnakeCaseTests
{
    private readonly KubernetesJsonInfrastructureDeclarationParser _sut = new(
        Microsoft.Extensions.Logging.Abstractions.NullLogger<KubernetesJsonInfrastructureDeclarationParser>.Instance);

    [Fact]
    public async Task ParseAsync_snake_case_pod_security_context_supplemental_groups_projects_supplemental_groups_exposure()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "pod-security-context-supplemental-groups.json",
            Format = "kubernetes-json",
            Content = """
                      {
                        "apiVersion": "apps/v1",
                        "kind": "Deployment",
                        "metadata": { "name": "worker", "namespace": "prod" },
                        "spec": {
                          "template": {
                            "spec": {
                              "security_context": { "supplemental_groups": [1000, 2000] },
                              "containers": [ { "name": "app", "image": "nginx" } ]
                            }
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> result = await _sut.ParseAsync(declaration, CancellationToken.None);

        CanonicalObject deployment = result.Should().ContainSingle().Subject;
        deployment.Properties["k8s.supplementalgroups"].Should().Be("1000,2000");
    }

    [Fact]
    public async Task ParseAsync_preserves_supplemental_group_ids_above_signed_int32()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "large-supplemental-group-id.json",
            Format = "kubernetes-json",
            Content = """
                      {
                        "apiVersion": "apps/v1",
                        "kind": "Deployment",
                        "metadata": { "name": "worker", "namespace": "example" },
                        "spec": {
                          "template": {
                            "spec": {
                              "security_context": { "supplemental_groups": [1000, 3000000000, 2000] },
                              "containers": [ { "name": "app", "image": "nginx" } ]
                            }
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> result = await _sut.ParseAsync(declaration, CancellationToken.None);

        result.Should().ContainSingle().Which.Properties["k8s.supplementalgroups"]
            .Should().Be("1000,3000000000,2000");
    }
}
