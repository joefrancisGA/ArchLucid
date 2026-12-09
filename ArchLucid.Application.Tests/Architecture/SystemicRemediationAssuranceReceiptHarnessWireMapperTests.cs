using System.Text.Json.Nodes;

using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class SystemicRemediationAssuranceReceiptHarnessWireMapperTests
{
    [Fact]
    public void ToWireObject_includes_harness_header_and_world_rows()
    {
        SystemicRemediationAssuranceReceiptResponse receipt = new()
        {
            Product = "ArchLucid",
            Worlds =
            [
                new()
                {
                    WorldId = "architecture-run",
                    Attribution = new Dictionary<string, string>(StringComparer.Ordinal) { ["alpha"] = "module.a" },
                    Plan = new SystemicRemediationAssuranceHarnessPlanReceipt
                    {
                        Selected = ["fix-a"],
                        CoveredInstances = ["alpha"],
                        Benefit = 3,
                    },
                    Checkpoints =
                    [
                        new()
                        {
                            At = 0,
                            Instances = new Dictionary<string, SystemicRemediationAssuranceInstanceCheckpointReceipt>(StringComparer.Ordinal)
                            {
                                ["alpha"] = new() { State = "open", Milestones = [] },
                            },
                        },
                    ],
                },
            ],
        };

        string suitePin = new('a', 64);
        string releaseSha = new('b', 40);
        JsonObject wire = SystemicRemediationAssuranceReceiptHarnessWireMapper.ToWireObject(receipt, suitePin, releaseSha);

        wire["schemaVersion"]!.GetValue<int>().Should().Be(1);
        wire["suiteSha256"]!.GetValue<string>().Should().Be(suitePin);
        wire["releaseSha"]!.GetValue<string>().Should().Be(releaseSha);
        wire["worlds"]!.AsArray().Should().HaveCount(1);
        wire["worlds"]![0]!["plan"]!["benefit"]!.ToJsonString().Should().Be("3");
    }
}