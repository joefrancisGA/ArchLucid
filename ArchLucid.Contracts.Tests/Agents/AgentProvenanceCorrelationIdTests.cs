using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Agents;

[Trait("Category", "Unit")]
public sealed class AgentProvenanceCorrelationIdTests
{
    [Fact]
    public void Format_builds_stable_run_task_agent_key()
    {
        string key = AgentProvenanceCorrelationId.Format(
            "run-a",
            "task-b",
            AgentType.Compliance);

        key.Should().Be("run-a:task-b:Compliance");
    }

    [Fact]
    public void Format_rejects_blank_run_id()
    {
        Action act = () => AgentProvenanceCorrelationId.Format("   ", "task-b", AgentType.Compliance);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Format_rejects_blank_task_id()
    {
        Action act = () => AgentProvenanceCorrelationId.Format("run-a", "", AgentType.Compliance);

        act.Should().Throw<ArgumentException>();
    }
}
