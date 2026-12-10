namespace ArchLucid.Application.Analysis;

/// <summary>Configuration keys for optional assurance annex files on run export ZIPs.</summary>
public static class RunExportAssuranceAnnexKeys
{
    public const string AllowFnd147SecondOrderOfflineExport =
        "ArchLucid:Assurance:RunExport:AllowFnd147SecondOrderOfflineExport";

    public const string AllowFnd149PortfolioCompareOfflineExport =
        "ArchLucid:Assurance:RunExport:AllowFnd149PortfolioCompareOfflineExport";
}