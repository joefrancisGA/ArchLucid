namespace ArchLucid.Persistence.Coordination.Backfill;

/// <summary>
///     Readiness assessment for a single relational child-table slice (e.g. "ContextSnapshot.CanonicalObjects").
/// </summary>
public sealed class CutoverSliceReadiness
{
    /// <summary>
    ///     Logical name for cutover reporting (matches historical slice labels, e.g. <c>ContextSnapshot.CanonicalObjects</c>).
    ///     (e.g. "ContextSnapshot.CanonicalObjects").
    /// </summary>
    public required string SliceName
    {
        get;
        init;
    }

    /// <summary>Total header rows in the parent table for this entity type.</summary>
    public int TotalHeaderRows
    {
        get;
        init;
    }

    /// <summary>Headers covered by relational rows or a known-empty slice that needs no child rows.</summary>
    public int HeadersWithRelationalRows
    {
        get;
        init;
    }

    /// <summary>Headers without relational coverage for this slice.</summary>
    public int HeadersMissingRelationalRows => TotalHeaderRows - HeadersWithRelationalRows;

    /// <summary>
    ///     <c>true</c> when every header is covered for this slice without needing JSON fallback.
    /// </summary>
    public bool IsReady => HeadersMissingRelationalRows == 0;
}
