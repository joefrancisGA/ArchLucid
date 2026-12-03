using ArchLucid.Application.Agents.Evidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Agents.Evidence;

[Trait("Category", "Unit")]
public sealed class ProposedEvidencePayloadValidatorTests
{
    [Fact]
    public void TryParseValid_TrimsWhitespaceExposedByRemovingOuterFormatCharacters()
    {
        bool ok = ProposedEvidencePayloadValidator.TryParseValid(
            """{"type":"Policy","title":"\u200b Retain audit records \u200b","description":"\uFEFF Use the retention schedule \uFEFF","rationale":"\u200b Preserve review history \u200b"}""",
            out ProposedEvidencePayload payload);

        ok.Should().BeTrue();
        payload.Title.Should().Be("Retain audit records");
        payload.Description.Should().Be("Use the retention schedule");
        payload.Rationale.Should().Be("Preserve review history");

        bool reparsed = ProposedEvidencePayloadValidator.TryParseValid(
            System.Text.Json.JsonSerializer.Serialize(payload), out ProposedEvidencePayload roundTrip);
        reparsed.Should().BeTrue();
        roundTrip.Should().BeEquivalentTo(payload);
    }

    [Fact]
    public void TryParseValid_WhenTitleHasSurroundingWhitespace_returns_trimmed_payload()
    {
        bool ok = ProposedEvidencePayloadValidator.TryParseValid(
            """{"type":"Policy","title":" Encrypt data at rest ","description":"All storage accounts use CMK.","rationale":"Gap in catalog."}""",
            out ProposedEvidencePayload payload);

        ok.Should().BeTrue();
        payload.Title.Should().Be("Encrypt data at rest");
    }

    [Fact]
    public void TryParseValid_WhenTypeHasSurroundingWhitespace_ReturnsTrue()
    {
        bool ok = ProposedEvidencePayloadValidator.TryParseValid(
            """{"type":" Policy","title":"Encrypt data at rest","description":"All storage accounts use CMK.","rationale":"Gap in catalog."}""",
            out ProposedEvidencePayload payload);

        ok.Should().BeTrue();
        payload.Type.Should().Be("Policy");
    }

    [Fact]
    public void TryParseValid_WhenPolicyShape_ReturnsTrue()
    {
        bool ok = ProposedEvidencePayloadValidator.TryParseValid(
            """{"type":"Policy","title":"Encrypt data at rest","description":"All storage accounts use CMK.","rationale":"Gap in catalog."}""",
            out ProposedEvidencePayload payload);

        ok.Should().BeTrue();
        payload.Type.Should().Be("Policy");
        payload.Title.Should().Be("Encrypt data at rest");
    }

    [Fact]
    public void TryParseValid_WhenDescriptionIsZeroWidthSpaceOnly_ReturnsFalse()
    {
        bool ok = ProposedEvidencePayloadValidator.TryParseValid(
            """{"type":"Policy","title":"Encrypt SQL TDE","description":"\u200b"}""",
            out ProposedEvidencePayload _);

        ok.Should().BeFalse();
    }

    [Fact]
    public void TryParseValid_WhenTitleContainsEmbeddedZeroWidthSpace_returns_trimmed_payload()
    {
        bool ok = ProposedEvidencePayloadValidator.TryParseValid(
            """{"type":"Policy","title":"Encrypt\u200b data at rest","description":"All storage accounts use CMK.","rationale":"Gap in catalog."}""",
            out ProposedEvidencePayload payload);

        ok.Should().BeTrue();
        payload.Title.Should().Be("Encrypt data at rest");
    }

    [Fact]
    public void TryParseValid_WhenTitleIsZeroWidthSpaceOnly_ReturnsFalse()
    {
        bool ok = ProposedEvidencePayloadValidator.TryParseValid(
            """{"type":"Policy","title":"\u200b","description":"Require TDE."}""",
            out ProposedEvidencePayload _);

        ok.Should().BeFalse();
    }

    [Fact]
    public void TryParseValid_WhenRationaleIsZeroWidthSpaceOnly_ReturnsFalse()
    {
        bool ok = ProposedEvidencePayloadValidator.TryParseValid(
            """{"type":"Policy","title":"Encrypt SQL TDE","description":"Require TDE.","rationale":"\u200b"}""",
            out ProposedEvidencePayload _);

        ok.Should().BeFalse();
    }

    [Fact]
    public void TryParseValid_WhenTypeIsNull_ReturnsFalse()
    {
        bool ok = ProposedEvidencePayloadValidator.TryParseValid(
            """{"type":null,"title":"Encrypt SQL TDE","description":"Require TDE."}""",
            out ProposedEvidencePayload _);

        ok.Should().BeFalse();
    }


    [Theory]
    [InlineData("""{"type":"Unknown","title":"x","description":"y"}""")]
    [InlineData("""{"type":"Policy","title":"","description":"y"}""")]
    [InlineData("not-json")]
    public void TryParseValid_WhenInvalid_ReturnsFalse(string json)
    {
        bool ok = ProposedEvidencePayloadValidator.TryParseValid(json, out ProposedEvidencePayload _);

        ok.Should().BeFalse();
    }
}
