using System.Net;
using System.Security.Cryptography;
using System.Text;

using ArchLucid.Application.Identity;
using ArchLucid.Core.Configuration;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Tests.Identity;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class PwnedPasswordPaddedRangeTests
{
    [Theory]
    [InlineData("0", false)]
    [InlineData("12", true)]
    [InlineData("not-a-count", false)]
    public async Task Padded_ranges_cache_only_positive_occurrence_rows(string count, bool expectedMatch)
    {
        const string password = "fake-password-for-padding-test";
        string hash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(password)));
        RangeHandler handler = new($"{hash[5..]}:{count}\r\n");
        using HttpClient http = new(handler);
        using MemoryCache cache = new(Options.Create(new MemoryCacheOptions()));
        PwnedPasswordRangeClient sut = new(http, cache, Options.Create(new TrialAuthOptions
        {
            LocalIdentity = new TrialLocalIdentityOptions { PwnedPasswordRangeCheckEnabled = true },
        }));

        Assert.Equal(expectedMatch, await sut.IsPasswordPwnedAsync(password, CancellationToken.None));
        Assert.Equal(expectedMatch, await sut.IsPasswordPwnedAsync(password, CancellationToken.None));
        Assert.Equal(1, handler.CallCount);
        Assert.Equal($"/range/{hash[..5]}", handler.RequestPath);
        Assert.True(handler.PaddingRequested);
    }

    private sealed class RangeHandler(string content) : HttpMessageHandler
    {
        public int CallCount { get; private set; }
        public string? RequestPath { get; private set; }
        public bool PaddingRequested { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            RequestPath = request.RequestUri?.AbsolutePath;
            PaddingRequested = request.Headers.TryGetValues("Add-Padding", out IEnumerable<string>? values)
                && values.Contains("true", StringComparer.Ordinal);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(content) });
        }
    }
}
