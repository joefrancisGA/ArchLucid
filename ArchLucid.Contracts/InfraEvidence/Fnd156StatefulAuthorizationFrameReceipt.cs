using System.Text.Json.Serialization;

namespace ArchLucid.Contracts.InfraEvidence;

public sealed class Fnd156StatefulAuthorizationFrameReceipt
{
    public string Id
    {
        get;
        set;
    } = string.Empty;

    public string Status
    {
        get;
        set;
    } = string.Empty;

    public string Reason
    {
        get;
        set;
    } = string.Empty;

    public string Gate
    {
        get;
        set;
    } = string.Empty;

    private List<Fnd156StatefulAuthorizationWitnessState> witness = [];

    public List<Fnd156StatefulAuthorizationWitnessState> Witness
    {
        get => witness;
        set => witness = value ?? [];
    }

    public int ExpandedStates
    {
        get;
        set;
    }

    public bool Reused
    {
        get;
        set;
    }
}