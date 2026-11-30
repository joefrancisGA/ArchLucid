using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Contracts.Requests;

namespace ArchLucid.Application.Templates;

/// <summary>
///     Loads predefined <see cref="ArchitectureRequest"/> JSON resources under
///     <c>ArchLucid.Application/Templates/*.json</c> and exposes catalog metadata for
///     <c>GET /v1/architecture/templates</c>.
/// </summary>
public sealed class TemplateProvider
{
    private sealed record CatalogEntry(string Id, string Name, string Description, string ResourceName);

    private static readonly Assembly Assembly = typeof(TemplateProvider).Assembly;

    private static readonly JsonSerializerOptions DeserializeOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: true) },
    };

    private static readonly CatalogEntry[] CatalogEntries =
    [
        new(
            Id: "webapp-sql",
            Name: "Web application with SQL",
            Description:
            "A conventional Azure web workload with HTTPS clients, compute tier scaling, and Azure SQL as the transactional store plus managed identity defaults.",
            ResourceName: "ArchLucid.Application.Templates.webapp-sql.json"),
        new(
            Id: "serverless-api",
            Name: "Serverless API with Cosmos DB",
            Description:
            "Azure Functions for HTTP and async triggers with Azure Cosmos DB partitioning guidance and queues for resilient background processing.",
            ResourceName: "ArchLucid.Application.Templates.serverless-api.json"),
        new(
            Id: "microservices-aks",
            Name: "Microservices on AKS with Service Bus",
            Description:
            "Kubernetes microservices on AKS exchanging messages through Azure Service Bus with ingress, observability, and identity integration expectations.",
            ResourceName: "ArchLucid.Application.Templates.microservices-aks.json"),
        new(
            Id: "hipaa-compliant-api",
            Name: "HIPAA-minded API (APIM, App Service, Azure SQL TDE)",
            Description:
            "API Management + VNet-integrated App Service + TDE-protected Azure SQL—pattern teams use to document PHI boundaries, encryption, and audit-friendly routing for HIPAA assessments.",
            ResourceName: "ArchLucid.Application.Templates.hipaa-compliant-api.json"),
        new(
            Id: "pci-dss-payment-gateway",
            Name: "PCI DSS–oriented payment gateway (Front Door WAF, Container Apps, Key Vault)",
            Description:
            "Front Door with WAF, Container Apps compute, and Key Vault for secrets—architecture framing for CDE scoping, edge protection, and key management under PCI DSS review.",
            ResourceName: "ArchLucid.Application.Templates.pci-dss-payment-gateway.json"),
        new(
            Id: "serverless-api-aws",
            Name: "Serverless API with DynamoDB (AWS)",
            Description:
            "AWS Lambda for HTTP and async triggers with DynamoDB partitioning guidance, SQS dead-letter paths, and IAM least-privilege defaults.",
            ResourceName: "ArchLucid.Application.Templates.serverless-api-aws.json"),
        new(
            Id: "microservices-gke",
            Name: "Microservices on GKE with Pub/Sub",
            Description:
            "GKE microservices exchanging messages through Cloud Pub/Sub with ingress, Workload Identity, and observability integration expectations.",
            ResourceName: "ArchLucid.Application.Templates.microservices-gke.json"),
    ];

    private readonly IReadOnlyList<ArchitectureRequestTemplateSummary> _summaries;

    private readonly Dictionary<string, byte[]> _requestJsonById;

    public TemplateProvider()
    {
        ArchitectureRequestTemplateSummary[] summaries = new ArchitectureRequestTemplateSummary[CatalogEntries.Length];

        Dictionary<string, byte[]> byId = new(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < CatalogEntries.Length; i++)
        {
            CatalogEntry catalogEntry = CatalogEntries[i];

            summaries[i] = new ArchitectureRequestTemplateSummary(
                catalogEntry.Id,
                catalogEntry.Name,
                catalogEntry.Description);

            using Stream stream = OpenTemplateStream(catalogEntry.ResourceName);
            using MemoryStream buffer = new();
            stream.CopyTo(buffer);
            byte[] json = buffer.ToArray();
            ArchitectureRequest parsed = DeserializeRequest(json, catalogEntry.Id);

            if (string.IsNullOrWhiteSpace(parsed.RequestId))
                throw new InvalidOperationException($"Template '{catalogEntry.Id}' produced an empty RequestId.");

            byId[catalogEntry.Id] = json;
        }

        _summaries = Array.AsReadOnly(summaries);

        _requestJsonById = byId;
    }

    public IReadOnlyList<ArchitectureRequestTemplateSummary> GetSummaries() => _summaries;

    /// <summary>Returns an independent request populated from the embedded template for <paramref name="templateId"/>.</summary>
    public bool TryGetArchitectureRequest(string templateId,
        [NotNullWhen(true)] out ArchitectureRequest? request)
    {
        string? id = templateId?.Trim();

        if (!string.IsNullOrEmpty(id)
            && _requestJsonById.TryGetValue(id, out byte[]? json))
        {
            request = DeserializeRequest(json, id);
            return true;
        }

        request = null;
        return false;
    }

    private static ArchitectureRequest DeserializeRequest(byte[] json, string templateId)
    {
        using MemoryStream stream = new(json, writable: false);

        return JsonSerializer.Deserialize<ArchitectureRequest>(stream, DeserializeOptions)
            ?? throw new InvalidOperationException($"Failed to deserialize embedded template '{templateId}'.");
    }

    private static Stream OpenTemplateStream(string resourceName)
    {
        Stream? stream = Assembly.GetManifestResourceStream(resourceName);

        return stream ?? throw new InvalidOperationException($"Missing embedded template resource '{resourceName}'.");
    }
}
