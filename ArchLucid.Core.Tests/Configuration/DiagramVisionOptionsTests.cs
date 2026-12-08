using ArchLucid.Core.Configuration;

namespace ArchLucid.Core.Tests.Configuration;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class DiagramVisionOptionsTests
{
    [Fact]
    public void Enabled_DefaultsFalse()
    {
        DiagramVisionOptions options = new();

        Assert.False(options.Enabled);
    }
}
