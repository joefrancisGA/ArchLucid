using System.Text.Json;

using ArchLucid.Application.Assurance.Fnd149;
using ArchLucid.Contracts.Architecture;

const int MaxRequestBytes = 8 * 1024 * 1024;

try
{
    string[] commandArgs = Environment.GetCommandLineArgs().Skip(1).ToArray();

    if (commandArgs.Length < 2)
    {
        throw new InvalidOperationException("Usage: ArchLucidPortfolioCompareOfflineExport <runId> <releaseSha> < compare-response.json");
    }

    string runId = commandArgs[0];
    string releaseSha = commandArgs[1];

    if (releaseSha.Length != 40 || !releaseSha.All(Uri.IsHexDigit))
    {
        throw new InvalidOperationException("releaseSha must be a 40-character git revision.");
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
        throw new InvalidOperationException("Expected a portfolio compare response JSON document on stdin.");
    }

    JsonSerializerOptions jsonOptions = new()
    {
        PropertyNameCaseInsensitive = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    SystemicRootCausePortfolioCompareResponse? compare =
        JsonSerializer.Deserialize<SystemicRootCausePortfolioCompareResponse>(payload.ToArray(), jsonOptions);

    if (compare is null)
    {
        throw new InvalidOperationException("Compare response JSON could not be deserialized.");
    }

    SystemicRootCausePortfolioCompareOfflineExportDocument export =
        SystemicRootCausePortfolioCompareExportMapper.Map(runId, releaseSha, compare);

    byte[] canonical = SystemicRootCausePortfolioCompareExportMapper.CanonicalExportBytes(export);
    Console.OpenStandardOutput().Write(canonical);
    Environment.Exit(0);
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    Environment.Exit(2);
}