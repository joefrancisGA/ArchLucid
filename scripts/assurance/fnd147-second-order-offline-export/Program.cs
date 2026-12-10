using System.Text.Json;

using ArchLucid.Application.Assurance.Fnd150;
using ArchLucid.Contracts.Architecture;

const int MaxRequestBytes = 8 * 1024 * 1024;

try
{
    string? releaseSha = Environment.GetCommandLineArgs().Skip(1).FirstOrDefault();

    if (releaseSha is null || releaseSha.Length != 40 || !releaseSha.All(Uri.IsHexDigit))
    {
        throw new InvalidOperationException("Expected a 40-character git release SHA as the sole argument.");
    }

    using Stream standardInput = Console.OpenStandardInput();
    using MemoryStream payload = new();
    byte[] chunk = new byte[16 * 1024];
    int bytesRead;

    while ((bytesRead = standardInput.Read(chunk, 0, chunk.Length)) > 0)
    {
        if (payload.Length + bytesRead > MaxRequestBytes)
        {
            throw new InvalidOperationException("Input exceeds the byte limit.");
        }

        payload.Write(chunk, 0, bytesRead);
    }

    if (payload.Length <= 0)
    {
        throw new InvalidOperationException("Expected a second-order assurance receipt JSON document on stdin.");
    }

    SecondOrderRiskAssuranceReceiptResponse? receipt =
        JsonSerializer.Deserialize<SecondOrderRiskAssuranceReceiptResponse>(payload.ToArray());

    if (receipt is null)
    {
        throw new InvalidOperationException("Receipt JSON could not be deserialized.");
    }

    SecondOrderRiskArchitectureRunReceiptExportDocument export =
        SecondOrderRiskArchitectureRunReceiptExportMapper.Map(receipt, releaseSha);

    byte[] canonical = SecondOrderRiskArchitectureRunReceiptExportMapper.CanonicalExportBytes(export);
    Console.OpenStandardOutput().Write(canonical);
    Environment.Exit(0);
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    Environment.Exit(2);
}