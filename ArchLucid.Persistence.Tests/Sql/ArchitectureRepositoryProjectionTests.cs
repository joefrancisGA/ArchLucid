using System.Text.RegularExpressions;

namespace ArchLucid.Persistence.Tests.Sql;

[Trait("Category", "Unit")]
public sealed class ArchitectureRepositoryProjectionTests
{
    [Fact]
    public void Architecture_share_list_qualifies_its_joined_projection()
    {
        string projection = ReadProjection("SqlArchitectureShareRepository.cs", @"SELECT\s+(.*?)\s+FROM dbo\.ArchitectureShares s");

        Assert.Equal(
            ["s.ArchitectureId", "s.ActorOid", "s.Role", "s.GrantedBy", "s.GrantedUtc", "s.RowVersion"],
            projection.Split(',', StringSplitOptions.TrimEntries));
    }

    [Fact]
    public void Latest_documentation_decision_projects_its_diagram_fingerprint()
    {
        string projection = ReadProjection(
            "SqlInfrastructureDiagramDocumentationDecisionRepository.cs",
            @"SELECT TOP \(1\)\s+(.*?)\s+FROM dbo\.InfrastructureDiagramDocumentationDecisions");

        Assert.Contains("DiagramFingerprint", projection.Split(',', StringSplitOptions.TrimEntries));
    }

    private static string ReadProjection(string fileName, string pattern)
    {
        string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        string path = Path.Combine(root, "ArchLucid.Persistence", "Architecture", fileName);
        string source = File.ReadAllText(path);
        Match projection = Regex.Match(source, pattern, RegexOptions.Singleline);
        Assert.True(projection.Success, $"Projection not found in {fileName}.");
        return projection.Groups[1].Value;
    }
}
