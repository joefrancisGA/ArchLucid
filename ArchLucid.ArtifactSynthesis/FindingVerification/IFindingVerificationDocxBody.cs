using ArchLucid.ArtifactSynthesis.Docx;

namespace ArchLucid.ArtifactSynthesis.FindingVerification;

internal interface IFindingVerificationDocxBody
{
    void AddHeading(string text, string styleId = DocxStyleIds.Heading1);

    void AddBodyText(string text);

    void AddSpacer();

    void AddBulletList(IEnumerable<string> items);

    void AddSimpleTable(IEnumerable<(string, string)> rows);

    void AddFiveColumnTable(
        (string, string, string, string, string) header,
        IReadOnlyList<(string, string, string, string, string)> rows);
}
