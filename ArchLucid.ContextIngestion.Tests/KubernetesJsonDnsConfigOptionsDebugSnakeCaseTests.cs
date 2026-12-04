using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;

using FluentAssertions;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
public sealed class KubernetesJsonDnsConfigOptionsDebugSnakeCaseTests
{
    private readonly KubernetesJsonInfrastructureDeclarationParser _sut = new(
        Microsoft.Extensions.Logging.Abstractions.NullLogger<KubernetesJsonInfrastructureDeclarationParser>.Instance);

    [Fact]
    public async Task ParseAsync_snake_case_dns_config_options_debug_projects_dns_option_debug_exposure()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "dns-options-debug.json",
            Format = "kubernetes-json",
            Content = """
                      {
                        "apiVersion": "apps/v1",
                        "kind": "Deployment",
                        "metadata": { "name": "worker", "namespace": "prod" },
                        "spec": {
                          "template": {
                            "spec": {
                              "dns_config": {
                                "options": [ { "name": "debug", "value": "true" } ]
                              },
                              "containers": [ { "name": "app", "image": "nginx" } ]
                            }
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> result = await _sut.ParseAsync(declaration, CancellationToken.None);

        CanonicalObject deployment = result.Should().ContainSingle().Subject;
        deployment.Properties["k8s.dnsoptiondebug"].Should().Be("true");
    }

    [Fact]
    public async Task ParseAsync_keeps_debug_value_separate_from_preceding_dns_timeout_option()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "dns-options-debug-and-timeout.json",
            Format = "kubernetes-json",
            Content = """
                      {
                        "apiVersion": "apps/v1",
                        "kind": "Deployment",
                        "metadata": { "name": "worker", "namespace": "prod" },
                        "spec": {
                          "template": {
                            "spec": {
                              "dns_config": {
                                "options": [
                                  { "name": "timeout", "value": "3" },
                                  { "name": "debug", "value": "true" }
                                ]
                              },
                              "containers": [ { "name": "app", "image": "nginx" } ]
                            }
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> result = await _sut.ParseAsync(declaration, CancellationToken.None);

        CanonicalObject deployment = result.Should().ContainSingle().Subject;
        deployment.Properties.Should().Contain("k8s.dnsoptiontimeout", "3");
        deployment.Properties.Should().Contain("k8s.dnsoptiondebug", "true");
    }
}
