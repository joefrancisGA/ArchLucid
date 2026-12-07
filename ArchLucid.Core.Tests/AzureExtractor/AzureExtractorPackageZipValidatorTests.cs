using System.IO.Compression;

using ArchLucid.Core.AzureExtractor;

using FluentAssertions;

namespace ArchLucid.Core.Tests.AzureExtractor;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureExtractorPackageZipValidatorTests
{
    [Fact]
    public void Validate_throws_when_stream_is_null()
    {
        Action act = () => AzureExtractorPackageZipValidator.Validate(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ValidateFile_throws_when_path_is_null_or_whitespace()
    {
        Action actNull = () => AzureExtractorPackageZipValidator.ValidateFile(null!);
        Action actWhitespace = () => AzureExtractorPackageZipValidator.ValidateFile("   ");

        actNull.Should().Throw<ArgumentException>();
        actWhitespace.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void CountFileEntries_throws_when_stream_is_null()
    {
        Action act = () => AzureExtractorPackageZipValidator.CountFileEntries(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Validate_valid_package_succeeds()
    {
        byte[] zipBytes = BuildZip(includeManifest: true, schemaVersion: 1, includeResources: true);

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeTrue();
        result.FileEntryCount.Should().Be(2);
    }

    [Fact]
    public void Validate_valid_schema_v2_package_succeeds()
    {
        byte[] zipBytes = BuildZip(includeManifest: true, schemaVersion: 2, includeResources: true);

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeTrue();
        result.IsSchemaRejection.Should().BeFalse();
        result.IsInvalidArchive.Should().BeFalse();
        result.FileEntryCount.Should().Be(2);
    }

    [Fact]
    public void Validate_rejects_malformed_optional_companion_json()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 2,
            includeResources: true,
            optionalEntryName: AzureExtractorPackageZipEntryNames.RoleAssignments,
            optionalEntryJson: "{ not-valid-json");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain("role-assignments.json is not valid JSON");
    }

    [Fact]
    public void Validate_missing_manifest_is_schema_rejection()
    {
        byte[] zipBytes = BuildZip(includeManifest: false, schemaVersion: 1, includeResources: true);

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain("manifest.json");
    }

    [Fact]
    public void Validate_missing_manifest_reports_file_entry_count()
    {
        byte[] zipBytes = BuildZip(includeManifest: false, schemaVersion: 1, includeResources: true);

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.FileEntryCount.Should().Be(1);
    }

    [Fact]
    public void Validate_rejects_manifest_missing_schemaVersion()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 1,
            includeResources: true,
            manifestJson: """{"subscriptionId":"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"}""");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain("schemaVersion");
    }

    [Fact]
    public void Validate_rejects_negative_schemaVersion()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 1,
            includeResources: true,
            rawSchemaVersion: "-1");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain("below the required V1 GA minimum");
    }

    [Fact]
    public void Validate_schema_rejection_reports_file_entry_count()
    {
        byte[] zipBytes = BuildZip(includeManifest: true, schemaVersion: 99, includeResources: true);

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.FileEntryCount.Should().Be(2);
    }

    [Fact]
    public void Validate_rejects_manifest_with_non_object_root()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 1,
            includeResources: true,
            manifestJson: """[]""");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain("schemaVersion");
    }

    [Fact]
    public void Validate_accepts_empty_optional_companion_array()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 2,
            includeResources: true,
            optionalEntryName: AzureExtractorPackageZipEntryNames.RoleAssignments,
            optionalEntryJson: "[]");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeTrue();
        result.IsSchemaRejection.Should().BeFalse();
    }

    [Fact]
    public void Validate_unsupported_schema_is_schema_rejection()
    {
        byte[] zipBytes = BuildZip(includeManifest: true, schemaVersion: 99, includeResources: true);

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain("schemaVersion");
        result.ErrorDetail.Should().Contain("Supported schema versions: 1–2");
    }

    [Fact]
    public void Validate_unsupported_future_schema_reports_exact_version_in_error_detail()
    {
        byte[] zipBytes = BuildZip(includeManifest: true, schemaVersion: 99, includeResources: true);

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.ErrorDetail.Should().Be(
            "Unsupported manifest schemaVersion: 99. Supported schema versions: 1–2.");
    }

    [Fact]
    public void Validate_legacy_schema_zero_is_schema_rejection()
    {
        byte[] zipBytes = BuildZip(includeManifest: true, schemaVersion: 0, includeResources: true);

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain(
            $"below the required V1 GA minimum ({AzureExtractorZipSchema.MinimumSupportedVersion})");
    }

    [Fact]
    public void Validate_rejects_unsafe_zip_entry_path()
    {
        byte[] zipBytes = BuildZipWithUnsafeEntry();

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsInvalidArchive.Should().BeTrue();
        result.ErrorDetail.Should().Contain("Unsafe ZIP entry path");
    }

    [Fact]
    public void Validate_corrupted_bytes_is_invalid_archive()
    {
        using MemoryStream stream = new([0x01, 0x02, 0x03, 0x04]);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsInvalidArchive.Should().BeTrue();
    }

    [Fact]
    public void Validate_corrupted_bytes_reports_zero_file_entry_count()
    {
        using MemoryStream stream = new([0x01, 0x02, 0x03, 0x04]);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.FileEntryCount.Should().Be(0);
    }

    [Fact]
    public void Validate_string_schemaVersion_succeeds()
    {
        byte[] zipBytes = BuildZip(includeManifest: true, schemaVersion: 1, includeResources: true, stringSchemaVersion: true);

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_pascal_case_schemaVersion_succeeds()
    {
        byte[] zipBytes = BuildZip(includeManifest: true, schemaVersion: 1, includeResources: true, pascalCaseSchemaVersion: true);

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_whole_number_double_schemaVersion_succeeds()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 1,
            includeResources: true,
            rawSchemaVersion: "1.0");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_string_whole_number_schemaVersion_succeeds()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 1,
            includeResources: true,
            rawSchemaVersion: "\"1.0\"");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_boolean_schemaVersion_fails()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 1,
            includeResources: true,
            rawSchemaVersion: "true");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain(
            $"Supported schema versions: {AzureExtractorZipSchema.MinimumSupportedVersion}–{AzureExtractorZipSchema.CurrentVersion}.");
    }

    [Fact]
    public void Validate_string_boolean_schemaVersion_fails()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 1,
            includeResources: true,
            rawSchemaVersion: "\"true\"");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain("schemaVersion");
    }

    [Fact]
    public void Validate_on_synonym_schemaVersion_fails()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 1,
            includeResources: true,
            rawSchemaVersion: "\"on\"");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain("schemaVersion");
    }

    [Fact]
    public void Validate_malformed_manifest_json_is_schema_rejection()
    {
        byte[] zipBytes = BuildZip(includeManifest: true, schemaVersion: 1, includeResources: true, malformedManifest: true);

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain("valid JSON");
    }

    [Fact]
    public void Validate_rejects_non_array_resources_json()
    {
        byte[] zipBytes = BuildZip(includeManifest: true, schemaVersion: 2, includeResources: true, resourcesJson: "{}");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain("resources.json root must be a JSON array");
    }

    [Fact]
    public void Validate_rejects_non_array_role_assignments_json()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 2,
            includeResources: true,
            optionalEntryName: AzureExtractorPackageZipEntryNames.RoleAssignments,
            optionalEntryJson: "1");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain("role-assignments.json root must be a JSON array");
    }

    [Fact]
    public void Validate_rejects_non_array_diagnostic_settings_json()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 2,
            includeResources: true,
            optionalEntryName: AzureExtractorPackageZipEntryNames.DiagnosticSettings,
            optionalEntryJson: "1");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain("diagnostic-settings.json root must be a JSON array");
    }

    [Fact]
    public void Validate_accepts_single_object_diagnostic_settings_json()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 2,
            includeResources: true,
            optionalEntryName: AzureExtractorPackageZipEntryNames.DiagnosticSettings,
            optionalEntryJson: """{"name":"diag1","workspaceId":"/subscriptions/sub/resourceGroups/rg/providers/Microsoft.OperationalInsights/workspaces/ws1"}""");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeTrue();
        result.IsSchemaRejection.Should().BeFalse();
    }

    [Fact]
    public void Validate_rejects_non_array_network_associations_json()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 2,
            includeResources: true,
            optionalEntryName: AzureExtractorPackageZipEntryNames.NetworkAssociations,
            optionalEntryJson: "1");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain("network-associations.json root must be a JSON array");
    }

    [Fact]
    public void Validate_rejects_non_array_policy_assignments_json()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 2,
            includeResources: true,
            optionalEntryName: AzureExtractorPackageZipEntryNames.PolicyAssignments,
            optionalEntryJson: "1");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain("policy-assignments.json root must be a JSON array");
    }

    [Fact]
    public void Validate_rejects_zip_missing_resources_json()
    {
        byte[] zipBytes = BuildZip(includeManifest: true, schemaVersion: 2, includeResources: false);

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeFalse();
        result.ErrorDetail.Should().Contain("resources.json");
    }

    [Fact]
    public void Validate_missing_resources_reports_file_entry_count()
    {
        byte[] zipBytes = BuildZip(includeManifest: true, schemaVersion: 2, includeResources: false);

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.FileEntryCount.Should().Be(1);
    }

    [Fact]
    public void Validate_resolves_optional_companion_entry_case_insensitively()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 2,
            includeResources: true,
            optionalEntryName: "ROLE-ASSIGNMENTS.JSON",
            optionalEntryJson: """[{"principalId":"11111111-1111-1111-1111-111111111111"}]""");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeTrue();
        result.FileEntryCount.Should().Be(3);
    }

    [Fact]
    public void ValidateFile_returns_error_when_zip_path_does_not_exist()
    {
        AzureExtractorZipValidationResult result =
            AzureExtractorPackageZipValidator.ValidateFile("/tmp/archlucid-missing-extractor-package.zip");

        result.IsValid.Should().BeFalse();
        result.IsInvalidArchive.Should().BeFalse();
        result.ErrorDetail.Should().Contain("ZIP file not found");
    }

    [Fact]
    public void CountFileEntries_ignores_directory_entries()
    {
        byte[] zipBytes = BuildZip(includeManifest: true, schemaVersion: 2, includeResources: true);

        using MemoryStream stream = new(zipBytes);

        AzureExtractorPackageZipValidator.CountFileEntries(stream).Should().Be(2);
    }

    [Fact]
    public void Validate_rejects_malformed_resources_json()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 2,
            includeResources: true,
            resourcesJson: "{ not-valid-json");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain("resources.json is not valid JSON");
    }

    [Fact]
    public void Validate_resolves_resources_entry_case_insensitively()
    {
        byte[] zipBytes = BuildZipWithEntryNames(
            manifestEntryName: "manifest.json",
            resourcesEntryName: "RESOURCES.JSON",
            schemaVersion: 2);

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_accepts_schema_v2_with_all_valid_optional_companions()
    {
        byte[] zipBytes = BuildZipWithAllOptionalCompanions();

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeTrue();
        int expectedFileEntryCount = 2 + AzureExtractorPackageZipEntryNames.OptionalInventoryEntryNames.Count;
        result.FileEntryCount.Should().Be(expectedFileEntryCount);
    }

    [Fact]
    public void Validate_accepts_valid_optional_companion_arrays()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 2,
            includeResources: true,
            optionalEntryName: AzureExtractorPackageZipEntryNames.RoleAssignments,
            optionalEntryJson: """[{"principalId":"11111111-1111-1111-1111-111111111111"}]""");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeTrue();
        result.FileEntryCount.Should().Be(3);
    }

    [Fact]
    public void Validate_resolves_manifest_entry_case_insensitively()
    {
        byte[] zipBytes = BuildZipWithEntryName(
            "MANIFEST.JSON",
            includeResources: true,
            schemaVersion: 2);

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void ValidateFile_validates_existing_zip_on_disk()
    {
        string zipPath = Path.Combine(Path.GetTempPath(), $"archlucid-extractor-{Guid.NewGuid():N}.zip");
        byte[] zipBytes = BuildZip(includeManifest: true, schemaVersion: 2, includeResources: true);

        File.WriteAllBytes(zipPath, zipBytes);

        try
        {
            AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.ValidateFile(zipPath);

            result.IsValid.Should().BeTrue();
            result.FileEntryCount.Should().Be(2);
        }
        finally
        {
            if (File.Exists(zipPath))
                File.Delete(zipPath);
        }
    }

    [Fact]
    public void Validate_rejects_non_array_defender_summary_json()
    {
        byte[] zipBytes = BuildZip(
            includeManifest: true,
            schemaVersion: 2,
            includeResources: true,
            optionalEntryName: AzureExtractorPackageZipEntryNames.DefenderSummary,
            optionalEntryJson: "1");

        using MemoryStream stream = new(zipBytes);

        AzureExtractorZipValidationResult result = AzureExtractorPackageZipValidator.Validate(stream);

        result.IsValid.Should().BeFalse();
        result.IsSchemaRejection.Should().BeTrue();
        result.ErrorDetail.Should().Contain("defender-summary.json root must be a JSON array");
    }

    private static byte[] BuildZip(
        bool includeManifest,
        int schemaVersion,
        bool includeResources,
        bool malformedManifest = false,
        bool pascalCaseSchemaVersion = false,
        bool stringSchemaVersion = false,
        string? rawSchemaVersion = null,
        string? manifestJson = null,
        string resourcesJson = "[]",
        string? optionalEntryName = null,
        string? optionalEntryJson = null)
    {
        using MemoryStream ms = new();

        using (ZipArchive zip = new(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            if (includeManifest)
            {
                ZipArchiveEntry manifest = zip.CreateEntry("manifest.json");

                using StreamWriter writer = new(manifest.Open());

                if (malformedManifest)
                {
                    writer.Write("{ not-valid-json");
                }
                else if (manifestJson is not null)
                {
                    writer.Write(manifestJson);
                }
                else
                {
                    string schemaProperty = pascalCaseSchemaVersion ? "SchemaVersion" : "schemaVersion";
                    string schemaValue = rawSchemaVersion
                        ?? (stringSchemaVersion ? "\"1\"" : schemaVersion.ToString());
                    writer.Write(
                        $$"""{"{{schemaProperty}}":{{schemaValue}},"subscriptionId":"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"}""");
                }
            }

            if (includeResources)
            {
                ZipArchiveEntry resources = zip.CreateEntry("resources.json");

                using StreamWriter writer = new(resources.Open());

                writer.Write(resourcesJson);
            }

            if (optionalEntryName is not null && optionalEntryJson is not null)
            {
                ZipArchiveEntry optional = zip.CreateEntry(optionalEntryName);

                using StreamWriter writer = new(optional.Open());

                writer.Write(optionalEntryJson);
            }
        }

        return ms.ToArray();
    }

    private static byte[] BuildZipWithAllOptionalCompanions()
    {
        using MemoryStream ms = new();

        using (ZipArchive zip = new(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            ZipArchiveEntry manifest = zip.CreateEntry("manifest.json");

            using (StreamWriter writer = new(manifest.Open()))
            {
                writer.Write(
                    """{"schemaVersion":2,"subscriptionId":"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"}""");
            }

            ZipArchiveEntry resources = zip.CreateEntry("resources.json");

            using (StreamWriter writer = new(resources.Open()))
            {
                writer.Write("[]");
            }

            foreach (string entryName in AzureExtractorPackageZipEntryNames.OptionalInventoryEntryNames)
            {
                ZipArchiveEntry optional = zip.CreateEntry(entryName);

                using StreamWriter optionalWriter = new(optional.Open());

                optionalWriter.Write("""[{"name":"row1"}]""");
            }
        }

        return ms.ToArray();
    }

    private static byte[] BuildZipWithUnsafeEntry()
    {
        using MemoryStream ms = new();

        using (ZipArchive zip = new(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            ZipArchiveEntry manifest = zip.CreateEntry("manifest.json");

            using (StreamWriter writer = new(manifest.Open()))
            {
                writer.Write(
                    """{"schemaVersion":2,"subscriptionId":"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"}""");
            }

            ZipArchiveEntry resources = zip.CreateEntry("resources.json");

            using (StreamWriter writer = new(resources.Open()))
            {
                writer.Write("[]");
            }

            zip.CreateEntry("../evil.txt");
        }

        return ms.ToArray();
    }

    private static byte[] BuildZipWithEntryName(
        string manifestEntryName,
        bool includeResources,
        int schemaVersion,
        string resourcesJson = "[]") =>
        BuildZipWithEntryNames(manifestEntryName, "resources.json", schemaVersion, resourcesJson);

    private static byte[] BuildZipWithEntryNames(
        string manifestEntryName,
        string resourcesEntryName,
        int schemaVersion,
        string resourcesJson = "[]")
    {
        using MemoryStream ms = new();

        using (ZipArchive zip = new(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            ZipArchiveEntry manifest = zip.CreateEntry(manifestEntryName);

            using (StreamWriter writer = new(manifest.Open()))
            {
                writer.Write(
                    $$"""{"schemaVersion":{{schemaVersion}},"subscriptionId":"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"}""");
            }

            ZipArchiveEntry resources = zip.CreateEntry(resourcesEntryName);

            using StreamWriter resourcesWriter = new(resources.Open());

            resourcesWriter.Write(resourcesJson);
        }

        return ms.ToArray();
    }
}
