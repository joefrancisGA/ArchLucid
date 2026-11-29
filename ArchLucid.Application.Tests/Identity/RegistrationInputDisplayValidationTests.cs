using ArchLucid.Application.Identity;

namespace ArchLucid.Application.Tests.Identity;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RegistrationInputDisplayValidationTests
{
    [Fact]
    public void BaselineSource_drops_a_supplementary_character_that_straddles_the_storage_limit()
    {
        string prefix = new('x', 255);

        string? normalized = RegistrationRequestBaselineValidator.NormalizeBaselineReviewCycleSource(
            prefix + "\U0001F680" + " report");

        Assert.Equal(prefix, normalized);
    }

    [Fact]
    public void BaselineSource_keeps_a_supplementary_character_that_fits_the_storage_limit()
    {
        string source = new string('x', 254) + "\U0001F680";

        string? normalized = RegistrationRequestBaselineValidator.NormalizeBaselineReviewCycleSource(source + " report");

        Assert.Equal(source, normalized);
    }

    [Theory]
    [InlineData("Sales\nOperations")]
    [InlineData("Sales\r\nOperations")]
    [InlineData("Sales\tOperations")]
    [InlineData("Sales\u2028Operations")]
    public void WorkspaceName_rejects_internal_non_space_whitespace(string name)
    {
        Assert.False(WorkspaceNameValidator.TryValidate(name, out _, out string message));
        Assert.NotEmpty(message);
    }

    [Fact]
    public void WorkspaceName_keeps_spaces_and_allowed_punctuation()
    {
        Assert.True(WorkspaceNameValidator.TryValidate(" Sales & Ops (East) ", out string normalized, out _));
        Assert.Equal("Sales & Ops (East)", normalized);
    }
}
