using System.Text.Json.Nodes;

using ArchLucid.Cli.Commands;
using ArchLucid.Cli.Stack;

namespace ArchLucid.Cli.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class StackOptionalSchemaTests
{
    private const string Minimal = """
        {
          "schemaVersion": 1,
          "azure": {
            "subscriptionId": "00000000-0000-0000-0000-000000000001",
            "tenantId": "00000000-0000-0000-0000-000000000002",
            "location": "eastus2",
            "environment": "dev"
          },
          "naming": { "resourcePrefix": "example" },
          "containerRegistry": { "loginServer": "example.azurecr.io", "imageTag": "stable" },
          "publicSite": { "baseUrl": "https://example.test" },
          "keyVault": { "name": "example-dev" },
          "deployment": { "multiRootApplyOptIn": false }
        }
        """;

    [Fact]
    public void Stack_init_and_diff_accept_schema_valid_answers_without_optional_values()
    {
        Assert.True(ArchlucidStackSchemaValidator.ValidateRawJson(Minimal).IsValid);
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            string directory = root.FullName;
            DirectoryInfo marker = root.CreateSubdirectory(Path.Combine("docs", "go-to-market"));
            File.WriteAllText(Path.Combine(marker.FullName, "AZURE_MARKETPLACE_SAAS_OFFER.md"), "fixture marker");
            string answers = Path.Combine(directory, "answers.json");
            string output = Path.Combine(directory, "output");
            File.WriteAllText(answers, Minimal);

            ArchlucidStackInitOrchestrator.Result init = ArchlucidStackInitOrchestrator.Run(new StackInitOptions
            {
                RepositoryRoot = directory,
                AnswersPath = answers,
                OutputDirectory = output,
            });
            Assert.True(init.ExitCode == CliExitCode.Success, string.Join(Environment.NewLine, init.Messages));
            Assert.True(File.Exists(Path.Combine(output, "terraform-pilot.tfvars")));

            ArchlucidStackDiffOrchestrator.Result diff = ArchlucidStackDiffOrchestrator.Run(new StackDiffOptions
            {
                RepositoryRoot = directory,
                AnswersPath = answers,
                OutputDirectory = output,
            });
            Assert.Equal(CliExitCode.Success, diff.ExitCode);
            Assert.Empty(diff.Diffs);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void Actually_missing_required_or_invalid_populated_fields_still_fail_the_schema()
    {
        JsonObject missing = JsonNode.Parse(Minimal)!.AsObject();
        missing["publicSite"] = null;
        string missed = missing.ToJsonString();
        Assert.False(ArchlucidStackSchemaValidator.ValidateRawJson(missed).IsValid);

        ArchlucidStackSchemaValidator.Evaluation missingVerdict =
            ArchlucidStackSchemaValidator.ValidateDocument(ArchlucidStackDocumentParser.ParseJson(missed));
        Assert.False(missingVerdict.IsValid);
        Assert.Contains(missingVerdict.Errors, error => error.Contains("publicSite", StringComparison.Ordinal));

        JsonObject invalid = JsonNode.Parse(Minimal)!.AsObject();
        invalid["deployment"]!["pilotMonthlyBudgetUsd"] = -1;
        string invalidJson = invalid.ToJsonString();
        Assert.False(ArchlucidStackSchemaValidator.ValidateRawJson(invalidJson).IsValid);

        ArchlucidStackSchemaValidator.Evaluation invalidVerdict =
            ArchlucidStackSchemaValidator.ValidateDocument(ArchlucidStackDocumentParser.ParseJson(invalidJson));
        Assert.False(invalidVerdict.IsValid);
        Assert.Contains(invalidVerdict.Errors, error => error.Contains("pilotMonthlyBudgetUsd", StringComparison.Ordinal));
    }
}
