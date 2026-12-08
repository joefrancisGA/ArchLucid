using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;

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
        BulkUploadReceiptDto receipt = await response.ReadJsonForTestAsync<BulkUploadReceiptDto>(JsonOptions);
        Assert.Equal(new[] { 0, 1 }, receipt.FileOutcomes.Select(row => row.FileIndex));
        Assert.All(receipt.FileOutcomes, row => Assert.Equal("uploaded", row.Status));
        Assert.Equal(2, receipt.FileOutcomes[0].EvidenceItems.Count);
        Assert.Equal("after.txt", receipt.FileOutcomes[1].EvidenceItems[0].FileName);
        Assert.Equal(
            receipt.EvidenceItemIds,
            receipt.FileOutcomes.SelectMany(row => row.EvidenceItems).Select(item => item.EvidenceItemId));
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

    private sealed class BulkUploadReceiptDto
    {
        public IReadOnlyList<string> EvidenceItemIds { get; set; } = [];
        public IReadOnlyList<BulkFileOutcomeDto> FileOutcomes { get; set; } = [];
    }

    private sealed class BulkFileOutcomeDto
    {
        public int FileIndex { get; set; }
        public string Status { get; set; } = "";
        public IReadOnlyList<BulkEvidenceItemDto> EvidenceItems { get; set; } = [];
    }

    private sealed class BulkEvidenceItemDto
    {
        public string? FileName { get; set; }
        public string? EvidenceItemId { get; set; }
    }
}
