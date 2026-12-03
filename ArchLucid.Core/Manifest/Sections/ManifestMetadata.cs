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

    /// <summary>
    /// Enables Unicode-safe, boundary-preserving truncation when formatting sealed decision synopses.
    /// When <c>false</c> (legacy/default behavior), the property is omitted from JSON.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool UseUnicodeDecisionSynopsis { get; set; }

    public string Summary
    {
        get;
        set;
    } = string.Empty;
}
