using System.Security.Cryptography;
using System.Text;

namespace ArchLucid.AgentRuntime.Tests.PromptAb;

internal static class PromptAbHashes
{
    internal static string Bytes(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    internal static string Text(string text) => Bytes(Encoding.UTF8.GetBytes(text));

    internal static string StableRunId(string caseId) =>
        new Guid(SHA256.HashData(Encoding.UTF8.GetBytes("TB-687:" + caseId)).AsSpan(0, 16)).ToString("N");
}
