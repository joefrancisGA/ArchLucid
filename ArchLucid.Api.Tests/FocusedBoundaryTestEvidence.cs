using System.Net;

using Xunit.Abstractions;

namespace ArchLucid.Api.Tests;

/// <summary>Typed test evidence only. The SQL runner filters to exact cases and known stages.</summary>
internal static class FocusedBoundaryTestEvidence
{
    internal static void Stage(ITestOutputHelper output, string stage) =>
        output.WriteLine($"ARCHLUCID_SQL_BOUNDARY {stage}");

    internal static void ExpectStatus(ITestOutputHelper output, string stage, HttpStatusCode expected, HttpResponseMessage response)
    {
        output.WriteLine($"ARCHLUCID_SQL_BOUNDARY {stage} {(int)response.StatusCode}");
        Assert.Equal(expected, response.StatusCode);
    }
}
