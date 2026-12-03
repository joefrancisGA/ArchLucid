using System.Text.Json.Serialization;

namespace ArchLucid.Core.Manifest.Sections;

public class ManifestMetadata
{
    public string Name
    {
        get;
        set;
    } = "ArchLucid Manifest";

    public string Version
    {
        get;
        set;
    } = "1.0.0";

    public string Status
    {
        get;
        set;
    } = "Draft";

    /// <summary>Replays the Unicode-safe decision-label projection only for manifests created with that projection.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool UseUnicodeDecisionSynopsis { get; set; }

    public string Summary
    {
        get;
        set;
    } = string.Empty;
}
