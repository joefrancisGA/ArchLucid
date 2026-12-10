namespace ArchLucid.Application.Analysis;

/// <summary>Shared validation and mapping for FND-147 run export assurance annex (sync download + blob push).</summary>
public static class RunExportAssuranceAnnexSupport
{
    public const string AnnexDisabledError =
        "FND-147 second-order offline export annex is disabled. Set ArchLucid:Assurance:RunExport:AllowFnd147SecondOrderOfflineExport to enable.";

    public const string ReleaseShaRequiredError =
        "releaseSha must be a 40-character git revision when includeFnd147SecondOrderOfflineExport is true.";

    public static bool IsValidReleaseSha(string? releaseSha) =>
        !string.IsNullOrWhiteSpace(releaseSha)
        && releaseSha.Length == 40
        && releaseSha.All(Uri.IsHexDigit);

    public static string? TryGetRequestValidationError(
        bool includeFnd147SecondOrderOfflineExport,
        string? releaseSha,
        bool allowFnd147SecondOrderOfflineExport)
    {
        if (!includeFnd147SecondOrderOfflineExport)
        {
            return null;
        }

        if (!allowFnd147SecondOrderOfflineExport)
        {
            return AnnexDisabledError;
        }

        if (!IsValidReleaseSha(releaseSha))
        {
            return ReleaseShaRequiredError;
        }

        return null;
    }

    public static RunExportPackageBuildOptions? TryBuildPackageOptions(
        bool includeFnd147SecondOrderOfflineExport,
        string? releaseSha,
        string? product)
    {
        if (!includeFnd147SecondOrderOfflineExport || string.IsNullOrWhiteSpace(releaseSha))
        {
            return null;
        }

        string productName = string.IsNullOrWhiteSpace(product) ? "ArchLucid" : product.Trim();

        return new RunExportPackageBuildOptions
        {
            IncludeFnd147SecondOrderOfflineExport = true,
            ReleaseSha = releaseSha.Trim(),
            Product = productName,
        };
    }

    public static RunExportPackageBuildOptions? TryBuildWorkerPackageOptions(
        bool includeFnd147SecondOrderOfflineExport,
        string? releaseSha,
        string? product,
        bool allowFnd147SecondOrderOfflineExport,
        out string? deadLetterReason)
    {
        deadLetterReason = null;

        if (!includeFnd147SecondOrderOfflineExport)
        {
            return null;
        }

        if (!allowFnd147SecondOrderOfflineExport)
        {
            deadLetterReason = AnnexDisabledError;

            return null;
        }

        if (!IsValidReleaseSha(releaseSha))
        {
            deadLetterReason = ReleaseShaRequiredError;

            return null;
        }

        return TryBuildPackageOptions(true, releaseSha, product);
    }
}