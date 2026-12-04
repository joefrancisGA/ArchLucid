using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Audit;

using FluentAssertions;

using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Api.Tests;

/// <summary>
///     Integration tests for the EvidenceBulkUploadController.
/// </summary>
[Trait("Category", "Integration")]
public sealed class EvidenceBulkUploadIntegrationTests(ArchLucidApiFactory factory) : IntegrationTestBase(factory)
{
    [SkippableFact]
    public async Task UploadBulkEvidence_WithZipAndPlainFile_ReturnsReceiptPerSubmittedInput()
    {
        CreatedRunForTest createdRun = await CreateRunForTestAsync();
        using MemoryStream zipBytes = new();
        using (ZipArchive archive = new(zipBytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (string name in new[] { "inside-a.txt", "inside-b.txt" })
            {
                using Stream entry = archive.CreateEntry(name).Open();
                entry.WriteByte(1);
            }
        }

        using MultipartFormDataContent content = new();
        ByteArrayContent zipPart = new(zipBytes.ToArray());
        zipPart.Headers.ContentType = MediaTypeHeaderValue.Parse("application/zip");
        content.Add(zipPart, "files", "example.zip");
        content.Add(new ByteArrayContent([1]), "files", "after.txt");

        using HttpResponseMessage response = await createdRun.PostEvidenceBulkHttpAsync(Client, content);
        string body = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.OK, body);

        using JsonDocument receipt = JsonDocument.Parse(body);
        JsonElement[] inputs = receipt.RootElement.GetProperty("fileOutcomes").EnumerateArray().ToArray();
        Assert.Equal(new[] { 0, 1 }, inputs.Select(row => row.GetProperty("fileIndex").GetInt32()));
        Assert.All(inputs, row => Assert.Equal("uploaded", row.GetProperty("status").GetString()));
        Assert.Equal(2, inputs[0].GetProperty("evidenceItems").GetArrayLength());
        Assert.Equal("after.txt", inputs[1].GetProperty("evidenceItems")[0].GetProperty("fileName").GetString());
        Assert.Equal(
            receipt.RootElement.GetProperty("evidenceItemIds").EnumerateArray().Select(item => item.GetString()),
            inputs.SelectMany(row => row.GetProperty("evidenceItems").EnumerateArray())
                .Select(item => item.GetProperty("evidenceItemId").GetString()));
    }

    [SkippableFact]
    public async Task UploadBulkEvidence_With200Files_ReturnsSuccess_AndAudits()
    {
        CreatedRunForTest createdRun = await CreateRunForTestAsync();

        using var content = new MultipartFormDataContent();

        for (int i = 0; i < 200; i++)
        {
            ByteArrayContent fileContent = new([1, 2, 3]);
            fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/octet-stream");
            content.Add(fileContent, "files", $"file{i}.txt");
        }

        HttpResponseMessage response = await createdRun.PostEvidenceBulkHttpAsync(Client, content);

        string failureBody = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.OK, failureBody);

        using IServiceScope scope = Factory.Services.CreateScope();
        IAuditRepository auditRepo = scope.ServiceProvider.GetRequiredService<IAuditRepository>();
        IReadOnlyList<AuditEvent> events = await auditRepo.GetByScopeAsync(
            ScopeIds.DefaultTenant,
            ScopeIds.DefaultWorkspace,
            ScopeIds.DefaultProject,
            100,
            CancellationToken.None);

        List<AuditEvent> bulkEvents = events
            .Where(e => e.RunId == createdRun.RunGuid && e.EventType == AuditEventTypes.EvidenceBulkAttached)
            .ToList();

        bulkEvents.Should().HaveCount(1);
        bulkEvents[0].DataJson.Should().Be("{}");

        AuditEventFilter payloadFilter = new()
        {
            EventType = AuditEventTypes.EvidenceBulkAttached,
            RunId = createdRun.RunGuid,
            Take = 10,
            IncludeDataJson = true,
        };

        IReadOnlyList<AuditEvent> bulkWithPayload = await auditRepo.GetFilteredAsync(
            ScopeIds.DefaultTenant,
            ScopeIds.DefaultWorkspace,
            ScopeIds.DefaultProject,
            payloadFilter,
            CancellationToken.None);

        bulkWithPayload.Should().HaveCount(1);
        bulkWithPayload[0].DataJson.Should().Contain("200");
    }

    [SkippableFact]
    public async Task UploadBulkEvidence_With201Files_ReturnsBadRequest_AndNoAudits()
    {
        CreatedRunForTest createdRun = await CreateRunForTestAsync();

        using var content = new MultipartFormDataContent();

        for (int i = 0; i < 201; i++)
        {
            ByteArrayContent fileContent = new([1, 2, 3]);
            fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/octet-stream");
            content.Add(fileContent, "files", $"file{i}.txt");
        }

        HttpResponseMessage response = await createdRun.PostEvidenceBulkHttpAsync(Client, content);

        System.Text.Json.JsonDocument problemDetails = await response.AssertProblemForTestAsync(
            HttpStatusCode.BadRequest,
            ProblemTypes.EvidenceBulkUploadLimitExceeded);
        problemDetails.RootElement.GetProperty("type").GetString().Should()
            .Be(ProblemTypes.EvidenceBulkUploadLimitExceeded);

        using IServiceScope scope = Factory.Services.CreateScope();
        IAuditRepository auditRepo = scope.ServiceProvider.GetRequiredService<IAuditRepository>();
        IReadOnlyList<AuditEvent> events = await auditRepo.GetByScopeAsync(
            ScopeIds.DefaultTenant,
            ScopeIds.DefaultWorkspace,
            ScopeIds.DefaultProject,
            100,
            CancellationToken.None);

        List<AuditEvent> bulkEvents = events
            .Where(e => e.RunId == createdRun.RunGuid && e.EventType == AuditEventTypes.EvidenceBulkAttached)
            .ToList();
        bulkEvents.Should().BeEmpty();
    }
}
