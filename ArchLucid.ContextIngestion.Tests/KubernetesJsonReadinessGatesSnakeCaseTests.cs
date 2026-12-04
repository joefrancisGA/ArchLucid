using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;

using FluentAssertions;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
public sealed class KubernetesJsonReadinessGatesSnakeCaseTests
{
    private readonly KubernetesJsonInfrastructureDeclarationParser _sut = new(
        Microsoft.Extensions.Logging.Abstractions.NullLogger<KubernetesJsonInfrastructureDeclarationParser>.Instance);

    [Fact]
    public async Task ParseAsync_snake_case_readiness_gates_projects_readiness_gate_exposure()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "readiness-gates.json",
            Format = "kubernetes-json",
            Content = """
                      {
                        "apiVersion": "apps/v1",
                        "kind": "Deployment",
                        "metadata": { "name": "worker", "namespace": "prod" },
                        "spec": {
                          "template": {
                            "spec": {
                              "readiness_gates": [
                                { "condition_type": "example.com/feature" }
                              ],
                              "containers": [
                                {
                                  "name": "app",
                                  "image": "nginx"
                                }
                              ]
                            }
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> result = await _sut.ParseAsync(declaration, CancellationToken.None);

        CanonicalObject deployment = result.Should().ContainSingle().Subject;
        deployment.Properties["k8s.readinessgate"].Should().Be("example.com/feature");
    }

    [Fact]
    public async Task ParseAsync_skips_blank_readiness_gate_before_matching_condition()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "readiness-gates-blank-first.json",
            Format = "kubernetes-json",
            Content = """
                      {
                        "apiVersion": "apps/v1",
                        "kind": "Deployment",
                        "metadata": { "name": "worker", "namespace": "example" },
                        "spec": {
                          "template": {
                            "spec": {
                              "readiness_gates": [
                                { "condition_type": "\u2003 " },
                                { "condition_type": "example.com/feature" }
                              ],
                              "containers": [{ "name": "app", "image": "nginx" }]
                            }
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(declaration, CancellationToken.None);

        CanonicalObject deployment = objects.Should().ContainSingle().Subject;
        deployment.Properties.Should().Contain("k8s.readinessgate", "example.com/feature");
    }
}
