namespace ArchLucid.Application.Analysis;

/// <summary>Shared validation and mapping for assurance annex files on run export ZIPs (sync download + blob push).</summary>
public static class RunExportAssuranceAnnexSupport
{
    public const string Fnd147AnnexDisabledError =
        "FND-147 second-order offline export annex is disabled. Set ArchLucid:Assurance:RunExport:AllowFnd147SecondOrderOfflineExport to enable.";

    public const string Fnd149AnnexDisabledError =
        "FND-149 portfolio compare offline export annex is disabled. Set ArchLucid:Assurance:RunExport:AllowFnd149PortfolioCompareOfflineExport to enable.";

    public const string ReleaseShaRequiredError =
        "releaseSha must be a 40-character git revision when an assurance export annex is requested.";

    public static bool IsValidReleaseSha(string? releaseSha) =>
        !string.IsNullOrWhiteSpace(releaseSha)
        && releaseSha.Length == 40
        && releaseSha.All(Uri.IsHexDigit);

    public static string? TryGetRequestValidationError(
        bool includeFnd147SecondOrderOfflineExport,
        bool includeFnd149PortfolioCompareOfflineExport,
        string? releaseSha,
        bool allowFnd147SecondOrderOfflineExport,
        bool allowFnd149PortfolioCompareOfflineExport)
    {
        if (!includeFnd147SecondOrderOfflineExport && !includeFnd149PortfolioCompareOfflineExport)
        {
            return null;
        }

        if (includeFnd147SecondOrderOfflineExport && !allowFnd147SecondOrderOfflineExport)
        {
            return Fnd147AnnexDisabledError;
        }

        if (includeFnd149PortfolioCompareOfflineExport && !allowFnd149PortfolioCompareOfflineExport)
        {
            return Fnd149AnnexDisabledError;
        }

        if (!IsValidReleaseSha(releaseSha))
        {
            return ReleaseShaRequiredError;
        }

        return null;
    }

    public static RunExportPackageBuildOptions? TryBuildPackageOptions(
        bool includeFnd147SecondOrderOfflineExport,
        bool includeFnd149PortfolioCompareOfflineExport,
        string? releaseSha,
        string? product)
    {
        if ((!includeFnd147SecondOrderOfflineExport && !includeFnd149PortfolioCompareOfflineExport)
            || !IsValidReleaseSha(releaseSha))
        {
            return null;
        }

        string productName = string.IsNullOrWhiteSpace(product) ? "ArchLucid" : product.Trim();

        return new RunExportPackageBuildOptions
        {
            IncludeFnd147SecondOrderOfflineExport = includeFnd147SecondOrderOfflineExport,
            IncludeFnd149PortfolioCompareOfflineExport = includeFnd149PortfolioCompareOfflineExport,
            ReleaseSha = releaseSha!.Trim(),
            Product = productName,
        };
    }

    public static RunExportPackageBuildOptions? TryBuildWorkerPackageOptions(
        bool includeFnd147SecondOrderOfflineExport,
        bool includeFnd149PortfolioCompareOfflineExport,
        string? releaseSha,
        string? product,
        bool allowFnd147SecondOrderOfflineExport,
        bool allowFnd149PortfolioCompareOfflineExport,
        out string? deadLetterReason)
    {
        deadLetterReason = null;

        if (!includeFnd147SecondOrderOfflineExport && !includeFnd149PortfolioCompareOfflineExport)
        {
            return null;
        }

        if (includeFnd147SecondOrderOfflineExport && !allowFnd147SecondOrderOfflineExport)
        {
            deadLetterReason = Fnd147AnnexDisabledError;

            return null;
        }

        if (includeFnd149PortfolioCompareOfflineExport && !allowFnd149PortfolioCompareOfflineExport)
        {
            deadLetterReason = Fnd149AnnexDisabledError;

            return null;
        }

        if (!IsValidReleaseSha(releaseSha))
        {
            deadLetterReason = ReleaseShaRequiredError;

            return null;
        }

        return TryBuildPackageOptions(
            includeFnd147SecondOrderOfflineExport,
            includeFnd149PortfolioCompareOfflineExport,
            releaseSha,
            product);
    }
}