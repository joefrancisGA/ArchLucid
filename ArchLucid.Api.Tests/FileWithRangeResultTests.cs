using FluentAssertions;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Routing;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class FileWithRangeResultTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task ExecuteResultAsync_escapes_download_filename_for_all_response_forms(
        bool rangeRequested, bool emptyPayload)
    {
        const string filename = "audit\"; inline=true; x=\"part\\one.txt";
        byte[] payload = emptyPayload ? [] : [0x01, 0x02, 0x03];
        DefaultHttpContext http = new() { Response = { Body = new MemoryStream() } };
        if (rangeRequested)
            http.Request.Headers.Range = "bytes=1-2";

        ActionContext action = new(http, new RouteData(), new ActionDescriptor());
        FileWithRangeResult sut = new(http.Request, payload, "application/octet-stream", filename);

        await sut.ExecuteResultAsync(action);

        http.Response.Headers["Content-Disposition"].ToString().Should().Be(
            "attachment; filename=\"audit\\\"; inline=true; x=\\\"part\\\\one.txt\"");
        http.Response.StatusCode.Should().Be(rangeRequested
            ? StatusCodes.Status206PartialContent
            : StatusCodes.Status200OK);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task ExecuteResultAsync_round_trips_unicode_download_filename(
        bool rangeRequested, bool emptyPayload)
    {
        const string filename = "Résumé 設計 🚀.docx";
        byte[] payload = emptyPayload ? [] : [0x01, 0x02, 0x03];
        using MemoryStream body = new();
        DefaultHttpContext http = new() { Response = { Body = body } };
        if (rangeRequested)
            http.Request.Headers.Range = "bytes=1-2";

        ActionContext action = new(http, new RouteData(), new ActionDescriptor());
        FileWithRangeResult sut = new(http.Request, payload, "application/octet-stream", filename);

        await sut.ExecuteResultAsync(action);

        string header = http.Response.Headers["Content-Disposition"].ToString();
        Assert.All(header, character => Assert.InRange(character, ' ', '~'));
        System.Net.Http.Headers.ContentDispositionHeaderValue disposition =
            System.Net.Http.Headers.ContentDispositionHeaderValue.Parse(header);
        Assert.Equal("attachment", disposition.DispositionType);
        Assert.EndsWith(".docx", disposition.FileName?.Trim('"'));
        Assert.Equal(filename, disposition.FileNameStar);
        Assert.Equal(rangeRequested ? StatusCodes.Status206PartialContent : StatusCodes.Status200OK,
            http.Response.StatusCode);
        Assert.Equal(rangeRequested ? "bytes 1-2/3" : string.Empty, http.Response.Headers.ContentRange.ToString());
        Assert.Equal(rangeRequested ? 2L : payload.LongLength, http.Response.ContentLength);
        Assert.Equal(rangeRequested ? payload[1..] : payload, body.ToArray());
    }

    [Fact]
    public async Task ExecuteResultAsync_strips_crlf_from_download_filename()
    {
        DefaultHttpContext http = new() { Response = { Body = new MemoryStream() } };
        ActionContext action = new(http, new RouteData(), new ActionDescriptor());
        FileWithRangeResult sut = new(http.Request, [0x01], "application/octet-stream", "report\r\nInjected: 1.txt");

        await sut.ExecuteResultAsync(action);

        http.Response.Headers["Content-Disposition"].ToString()
            .Should().Be("attachment; filename=\"reportInjected: 1.txt\"");
    }

    [SkippableFact]
    public async Task ExecuteResultAsync_empty_payload_returns_200_with_zero_length()
    {
        DefaultHttpContext http = new() { Response = { Body = new MemoryStream() } };
        ActionContext actionContext = new(http, new RouteData(), new ActionDescriptor());
        FileWithRangeResult sut = new(http.Request, [], "application/octet-stream", "empty.bin");

        await sut.ExecuteResultAsync(actionContext);

        http.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        http.Response.ContentLength.Should().Be(0);
        http.Response.Headers["Accept-Ranges"].ToString().Should().Be("bytes");
    }

    [SkippableFact]
    public async Task ExecuteResultAsync_full_body_when_range_header_absent()
    {
        byte[] payload = [0x01, 0x02, 0x03];
        DefaultHttpContext http = new() { Response = { Body = new MemoryStream() } };
        ActionContext actionContext = new(http, new RouteData(), new ActionDescriptor());
        FileWithRangeResult sut = new(http.Request, payload, "application/octet-stream", "blob.bin");

        await sut.ExecuteResultAsync(actionContext);

        http.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        http.Response.ContentLength.Should().Be(payload.LongLength);
        MemoryStream body = (MemoryStream)http.Response.Body;
        body.ToArray().Should().Equal(payload);
    }

    [Theory]
    [InlineData("bytes=4-")]
    [InlineData("bytes=5-9")]
    [InlineData("bytes=-0")]
    public async Task ExecuteResultAsync_unsatisfiable_range_returns_length_without_downloading_file(string rangeHeader)
    {
        byte[] payload = [0x10, 0x20, 0x30, 0x40];
        using MemoryStream body = new();
        DefaultHttpContext http = new() { Response = { Body = body } };
        http.Request.Headers.Range = rangeHeader;
        ActionContext action = new(http, new RouteData(), new ActionDescriptor());
        FileWithRangeResult sut = new(http.Request, payload, "application/octet-stream", "download.bin");

        await sut.ExecuteResultAsync(action);

        Assert.Equal(StatusCodes.Status416RangeNotSatisfiable, http.Response.StatusCode);
        Assert.Equal("bytes */4", http.Response.Headers.ContentRange.ToString());
        Assert.Equal(0L, http.Response.ContentLength);
        Assert.Equal(0L, body.Length);
    }

    [Theory]
    [InlineData("bytes=5-2")]
    [InlineData("bytes=nonsense")]
    [InlineData("bytes=0-0,4-5")]
    public async Task ExecuteResultAsync_ignores_invalid_or_unsupported_ranges(string rangeHeader)
    {
        byte[] payload = [0x10, 0x20, 0x30, 0x40];
        using MemoryStream body = new();
        DefaultHttpContext http = new() { Response = { Body = body } };
        http.Request.Headers.Range = rangeHeader;
        ActionContext action = new(http, new RouteData(), new ActionDescriptor());
        FileWithRangeResult sut = new(http.Request, payload, "application/octet-stream", "download.bin");

        await sut.ExecuteResultAsync(action);

        Assert.Equal(StatusCodes.Status200OK, http.Response.StatusCode);
        Assert.False(http.Response.Headers.ContainsKey("Content-Range"));
        Assert.Equal(payload, body.ToArray());
    }

    [SkippableFact]
    public async Task ExecuteResultAsync_partial_content_when_range_valid()
    {
        byte[] payload = [0x10, 0x20, 0x30, 0x40];
        DefaultHttpContext http = new();
        http.Request.Headers.Range = "bytes=1-2";
        http.Response.Body = new MemoryStream();
        ActionContext actionContext = new(http, new RouteData(), new ActionDescriptor());
        FileWithRangeResult sut = new(http.Request, payload, "application/octet-stream", "partial.bin");

        await sut.ExecuteResultAsync(actionContext);

        http.Response.StatusCode.Should().Be(StatusCodes.Status206PartialContent);
        http.Response.ContentLength.Should().Be(2);
        http.Response.Headers.ContentRange.ToString().Should().Be("bytes 1-2/4");
        MemoryStream body = (MemoryStream)http.Response.Body;
        body.ToArray().Should().Equal(" 0"u8.ToArray());
    }
}
