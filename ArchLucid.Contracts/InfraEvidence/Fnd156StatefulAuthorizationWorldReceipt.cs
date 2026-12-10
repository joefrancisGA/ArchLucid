namespace ArchLucid.Contracts.InfraEvidence;

public sealed class Fnd156StatefulAuthorizationWorldReceipt
{
    public string WorldId
    {
        get;
        set;
    } = string.Empty;

    private List<Fnd156StatefulAuthorizationFrameReceipt> frames = [];

    public List<Fnd156StatefulAuthorizationFrameReceipt> Frames
    {
        get => frames;
        set => frames = value ?? [];
    }
}