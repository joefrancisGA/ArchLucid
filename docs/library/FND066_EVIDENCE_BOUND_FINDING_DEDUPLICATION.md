> **Scope:** Contributor and operator reference for evidence-bound finding deduplication posture (FND-066).

# FND-066 evidence-bound finding deduplication

The first slice is a read-only pair classifier. FND-062's canonical scope-bound correlation key determines candidate identity, and ADR 0063's existing ordered payload comparer checks exact equivalence. Existing live V1 correlation and merge paths are unchanged. The caller must supply findings, immutable snapshot IDs, canonical asset keys and resolved evidence from already-authorized project reads. The classifier accepts an optional untrusted model proposal; it does not invoke a model or enable a runtime route.

| Input | Result |
| --- | --- |
| Same project and verified asset, same canonical identity, equal payload and resolved evidence | Exact duplicate indication only |
| Same identity, conflicting recommendations, severity, provenance, or another non-equivalent payload | Requires human review |
| Lexically different pair, exact snapshot/finding IDs, and nonempty audited source citations from both sides | Requires human review |
| Asset, tenant, workspace, or project mismatch, or unverifiable source provenance | Not comparable |
| Unsupported or misbound proposal | No match |

No result can delete, combine, edit, promote, transfer review disposition, or make either source authoritative. Both originals stay intact. Deferred rollout work is to bind a caller to the authorized evidence reader and evaluate proposal quality before enabling any live model or operator routing.
