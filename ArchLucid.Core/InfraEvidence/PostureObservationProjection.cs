using System.Security.Cryptography;
using System.Text.Json;

namespace ArchLucid.Core.InfraEvidence;

public static class PostureObservationProjection
{
    public static string Digest(PostureProjectionComponents comparison, PostureCaptureBinding binding, int format)
    {
        ArgumentNullException.ThrowIfNull(comparison);
        ArgumentNullException.ThrowIfNull(binding);
        comparison.DemandValid();
        binding.DemandValid();

        if (format != PostureLedger.FormatCurrent)
            throw new ArgumentOutOfRangeException(nameof(format), "Only the current posture ledger format is supported.");

        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(new
        {
            Format = format,
            Comparison = comparison,
            Binding = binding,
        });
        return Convert.ToHexString(SHA256.HashData(payload));
    }
}