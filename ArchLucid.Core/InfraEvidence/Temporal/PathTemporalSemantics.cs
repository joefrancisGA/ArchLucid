namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>Whether path assertions must coexist in one effective state or carry ordering semantics.</summary>
public enum PathTemporalSemantics
{
    SimultaneousState = 0,
    SequentialWithPrerequisites = 1,
}