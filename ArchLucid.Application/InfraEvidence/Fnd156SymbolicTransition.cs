namespace ArchLucid.Application.InfraEvidence;

internal sealed class Fnd156SymbolicTransition
{
    public string Id
    {
        get;
        init;
    } = string.Empty;

    public string From
    {
        get;
        init;
    } = string.Empty;

    public string To
    {
        get;
        init;
    } = string.Empty;

    public string Principal
    {
        get;
        init;
    } = string.Empty;

    public string NextPrincipal
    {
        get;
        init;
    } = string.Empty;

    public string Scope
    {
        get;
        init;
    } = string.Empty;

    public string Evidence
    {
        get;
        init;
    } = string.Empty;

    public string Condition
    {
        get;
        init;
    } = string.Empty;

    public int Begin
    {
        get;
        init;
    }

    public int End
    {
        get;
        init;
    }

    public bool NeedsPermit
    {
        get;
        init;
    }

    public int GrantUntil
    {
        get;
        init;
    }

    public string IndividualConfidence
    {
        get;
        init;
    } = string.Empty;
}