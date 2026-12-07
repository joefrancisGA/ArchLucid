namespace ArchLucid.ArtifactSynthesis.Compilers;

public sealed class DiagramVisiblePathResult
{
    public required IReadOnlyList<string> NodeIds
    {
        get;
        init;
    }

    public required IReadOnlyList<string> EdgeKeys
    {
        get;
        init;
    }
}