using ArchLucid.ArtifactSynthesis.FindingVerification.Models;

namespace ArchLucid.ArtifactSynthesis.FindingVerification;

/// <summary>Renders the prepared verification report without requiring a document SDK at the caller.</summary>
public interface IFindingVerificationReportDocxRenderer
{
    byte[] Render(FindingVerificationReportDocumentModel model);
}
