using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Common;

/// <summary>
///     Deserializes <see cref="RuntimePlatform" /> from enum names, integers, and common Azure aliases from live LLM output.
/// </summary>
public sealed class RuntimePlatformJsonConverter : JsonConverter<RuntimePlatform>
{
    public override RuntimePlatform Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
            return DefinedEnumStringReader.ReadNumberTokenAsDefinedOrdinal<RuntimePlatform>(
                ref reader,
                ordinal => new JsonException($"Unknown runtime platform value '{ordinal}'."),
                () => new JsonException("Invalid runtime platform number."));

        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("Expected string or number for runtime platform.");

        string? raw = reader.GetString();

        if (string.IsNullOrWhiteSpace(raw))
            return RuntimePlatform.Unknown;

        DefinedEnumStringReader.ThrowIfUndefinedNumericString<RuntimePlatform>(
            raw,
            $"Unknown runtime platform value '{raw}'.");

        if (DefinedEnumStringReader.TryParse(raw, out RuntimePlatform parsed))
            return parsed;

        string normalized = raw.Trim().ToLowerInvariant().Replace(" ", string.Empty).Replace("-", string.Empty);

        return normalized switch
        {
            "appservice" or "azureappservice" or "webapp" => RuntimePlatform.AppService,
            "function" or "functions" or "azurefunctions" => RuntimePlatform.Functions,
            "aks" or "kubernetes" or "azurekubernetes" => RuntimePlatform.Aks,
            "vm" or "virtualmachine" or "azurevm" => RuntimePlatform.Vm,
            "containerapps" or "azurecontainerapps" or "aca" => RuntimePlatform.ContainerApps,
            "sql" or "sqlserver" or "azuresql" or "azuresqldatabase" or "sqldatabase" => RuntimePlatform.SqlServer,
            "azureaisearch" or "cognitivesearch" or "search" => RuntimePlatform.AzureAiSearch,
            "azureopenai" or "openai" or "aoai" => RuntimePlatform.AzureOpenAi,
            "redis" or "azureredis" or "cacheforredis" or "azurecacheforredis" => RuntimePlatform.Redis,
            "blob" or "blobstorage" or "azureblob" or "storage" => RuntimePlatform.BlobStorage,
            "keyvault" or "azurekeyvault" => RuntimePlatform.KeyVault,
            "ec2" or "awsinstance" => RuntimePlatform.Ec2,
            "lambda" or "awslambda" => RuntimePlatform.Lambda,
            "eks" or "awseks" => RuntimePlatform.Eks,
            "rds" or "awsrds" => RuntimePlatform.Rds,
            "s3" or "awss3" => RuntimePlatform.S3,
            "elasticache" or "awselasticache" => RuntimePlatform.ElastiCache,
            "computeengine" or "gce" or "gcpcompute" => RuntimePlatform.ComputeEngine,
            "gke" or "gcpgke" or "googlekubernetesengine" => RuntimePlatform.Gke,
            "cloudsql" or "gcpcloudsql" => RuntimePlatform.CloudSql,
            "gcs" or "googlecloudstorage" or "gcpstorage" => RuntimePlatform.Gcs,
            _ => RuntimePlatform.Unknown,
        };
    }

    public override void Write(Utf8JsonWriter writer, RuntimePlatform value, JsonSerializerOptions options) =>
        writer.WriteStringValue(ContractCollectionDefaults.RequireDefinedEnum(value).ToString());
}
