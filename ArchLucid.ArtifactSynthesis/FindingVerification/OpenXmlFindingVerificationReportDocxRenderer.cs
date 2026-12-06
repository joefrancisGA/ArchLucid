using ArchLucid.ArtifactSynthesis.FindingVerification.Models;

namespace ArchLucid.ArtifactSynthesis.FindingVerification;

public sealed class OpenXmlFindingVerificationReportDocxRenderer : IFindingVerificationReportDocxRenderer
{
    public byte[] Render(FindingVerificationReportDocumentModel model) =>
        FindingVerificationReportDocxRenderer.Render(model);
}
