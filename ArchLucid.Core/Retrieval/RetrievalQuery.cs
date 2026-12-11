namespace ArchLucid.Core.Retrieval;

/// <summary>
///     Scoped semantic search request: embedding is computed from <see cref="QueryText" /> by
///     <c>ArchLucid.Retrieval.Queries.RetrievalQueryService</c>.
/// </summary>
public class RetrievalQuery
{
    /// <summary>Tenant filter (required).</summary>
    public Guid TenantId
    {
        get;
        set;
    }

    /// <summary>Workspace filter (required).</summary>
    public Guid WorkspaceId
    {
        get;
        set;
    }

    /// <summary>Project filter (required).</summary>
    public Guid ProjectId
    {
        get;
        set;
    }

    /// <summary>
    ///     Optional run facet; behavior depends on the configured vector index implementation.
    /// </summary>
    public Guid? RunId
    {
        get;
        set;
    }

    /// <summary>
    /// Server-authorized tenant evidence run IDs. Null preserves internal retrieval behavior;
    /// empty denies all tenant evidence. When set, only single-run evidence corpora are eligible.
    /// Never bind this set from an untrusted client.
    /// </summary>
    public IReadOnlySet<Guid>? AuthorizedEvidenceRunIds { get; set; }

    /// <summary>Optional exact corpus constraint, applied before ranking on both tenant and platform branches.</summary>
    public CorpusKind? CorpusKindFilter { get; set; }

    /// <summary>Optional manifest facet.</summary>
    public Guid? ManifestId
    {
        get;
        set;
    }

    /// <summary>Natural-language query to embed.</summary>
    public string QueryText
    {
        get;
        set;
    } = null!;

    /// <summary>Maximum hits callers may request (HTTP search and MCP tools clamp to this ceiling).</summary>
    public const int MaxTopK = 50;

    /// <summary>Maximum hits to return (callers may clamp, e.g. HTTP search caps at <see cref="MaxTopK" />).</summary>
    public int TopK
    {
        get;
        set;
    } = 8;

    /// <summary>When true, includes platform-scoped corpus chunks (policy packs, platform docs).</summary>
    public bool IncludePlatformCorpora
    {
        get;
        set;
    }

    /// <summary>
    ///     When <see cref="IncludePlatformCorpora" /> is true, limits <see cref="CorpusKind.PolicyPack" /> hits to these
    ///     rule-pack ids (from tenant assignments). Null = resolver did not run (tests); empty = no assigned packs.
    /// </summary>
    public HashSet<string>? AllowedPolicyPackRulePackIds
    {
        get;
        set;
    }

    /// <summary>
    ///     When true, skip post-vector reranking for this query (Ask Staging cost gate).
    /// </summary>
    public bool SkipReranking
    {
        get;
        set;
    }

    /// <summary>
    ///     When true, skip agentic query rewrite / HyDE and embed the raw query text.
    /// </summary>
    public bool SkipQueryExpansion
    {
        get;
        set;
    }

    /// <summary>
    ///     FND-211: skip advanced retrieval hit classes the TB-595 harness shows are harmful on positive readiness.
    ///     Implies <see cref="SkipQueryExpansion" /> and disables Graph-RAG neighbor expansion for this query.
    /// </summary>
    public bool UseFaithfulnessCitedSubstrate
    {
        get;
        set;
    }
}
