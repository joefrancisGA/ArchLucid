# TB-873 OpenAI-compatible advisory pilot

This first V1.1 slice adds an internal transport for one operator-provisioned, tenant- and workspace-bound HTTPS completion endpoint. It sends only a synthetic strict-schema capability probe followed by one fixed fictional advisory task. No caller-supplied prompt, tenant evidence, or deployment activation is part of this slice. It does not alter Azure BYO, embeddings, scoring, approvals, or finalization.

## Contract and verification

- The caller must already hold the authorized scope and resolve trusted connection metadata. A tenant or workspace mismatch fails before secret access or network access. Credentials are resolved through the existing secret-provider port, never stored in connection metadata as values.
- The target must use HTTPS on the default port and the fixed `/v1/chat/completions` route. The dedicated HTTP transport uses the shared connect-time address guard. It uses no proxy, redirects, or cookie state.
- The probe requests strict JSON schema output with an unpredictable value supplied only in the schema. Invalid output, refusal, missing token counts, non-200 replies, excess output and timeout fail closed. The probe checks endpoint compatibility for this request, not general model quality. The synthetic result reports usage and `NotEvaluated`.
- There is no managed client in the pilot, so neither probe failure nor advisory failure can invoke a paid fallback.

No API, UI, persisted generic connection, catalog alias, or production router invokes this transport. Before rollout, connect the approved provisioning and authorization path, data-boundary disclosure and acknowledgment, capability ladder, content-safety decoration, and run provenance described in [ADR 0065](adrs/0065-curated-multi-engine-model-catalog.md). A real customer endpoint and live model execution are not covered by synthetic transport tests.
