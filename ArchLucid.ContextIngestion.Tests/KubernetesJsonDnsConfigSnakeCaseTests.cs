using ArchLucid.ContextIngestion.Infrastructure;
using ArchLucid.ContextIngestion.Models;

using FluentAssertions;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
public sealed class KubernetesJsonDnsConfigSnakeCaseTests
{
    private readonly KubernetesJsonInfrastructureDeclarationParser _sut = new(
        Microsoft.Extensions.Logging.Abstractions.NullLogger<KubernetesJsonInfrastructureDeclarationParser>.Instance);

    [Fact]
    public async Task ParseAsync_snake_case_dns_config_projects_dns_nameserver_exposure()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "dns-config.json",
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
                                "nameservers": [ "10.0.0.10" ]
                              },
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
        deployment.Properties["k8s.dnsnameserver"].Should().Be("10.0.0.10");
    }

    [Fact]
    public async Task ParseAsync_dns_nameserver_uses_first_nonblank_string()
    {
        InfrastructureDeclarationReference declaration = new()
        {
            Name = "dns-config-leading-blanks.json",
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
                                "nameservers": [ " ", null, "192.0.2.53", "192.0.2.54" ]
                              },
                              "containers": [{ "name": "app", "image": "nginx" }]
                            }
                          }
                        }
                      }
                      """
        };

        IReadOnlyList<CanonicalObject> objects = await _sut.ParseAsync(declaration, CancellationToken.None);

        CanonicalObject deployment = objects.Should().ContainSingle().Subject;
        deployment.Properties.Should().ContainKey("k8s.dnsnameserver").WhoseValue.Should().Be("192.0.2.53");
    }
}
