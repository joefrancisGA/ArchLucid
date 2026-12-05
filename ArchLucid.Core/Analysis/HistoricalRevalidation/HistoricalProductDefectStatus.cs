namespace ArchLucid.Core.Analysis.HistoricalRevalidation;

/// <summary>Lifecycle of a global product defect. Confirmed rows are immutable.</summary>
public enum HistoricalProductDefectStatus
{
    Draft,
    Confirmed,
}
