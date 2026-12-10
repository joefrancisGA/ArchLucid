namespace ArchLucid.Application.InfraEvidence;

internal readonly struct Fnd156SymbolicState(
    string node,
    string principal,
    int tick,
    int permitUntil)
{
    public string Node { get; } = node;

    public string Principal { get; } = principal;

    public int Tick { get; } = tick;

    public int PermitUntil { get; } = permitUntil;
}