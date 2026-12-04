> **Scope:** Contributor-reference — verified **open** items extracted from the main tech backlog summary table; not a buyer or operator document.

# Tech backlog — verified open items

> **Updated:** 2026-12-04. Regenerated from the `TECH_BACKLOG.md` summary table with the same open-row rule as `scripts/ci/refresh_tech_backlog_category_counts.py`: first `TB-` row wins; strikethrough, **Done**, **Closed**, **Rejected**, **Waived**, and **Deferred** titles are closed; a driver cell that starts with those words is closed. **10** unique rows remain open after **TB-886**, **TB-914**, and **TB-911** (→ **G-OPS-16**). The 2026-11-30 banner (34 open) was stale.

## Ordering convention

In `TECH_BACKLOG.md` summary table: **V1 / V1.1 first** (cluster order); **`### V2 window` last**. Do **not** renumber TB IDs when changing window. `/ship-next-improvement` and `/show-all-improvements` already **skip `**V2**`**.

There is **no ungated V1 or V1.1 engineering row** left in the summary table. The one non-V2 row below is owner-gated. The other nine are **V2**.

## Open items (V1 / V1.1 shippable)

No ungated V1 or V1.1 summary rows are open.

## Hold for reassessment

| ID | Title | Priority driver | Size |
| --- | --- | --- | --- |
| TB-924 | DTF cutover for authority-pipeline orchestration (gated epic) | Architectural integrity P1-when-gated — **V1.1 contingent**; blocked until **TB-921**'s gate fires; not required for V1 GA | L |

## V2 window (not the default ship queue)

| ID | Title | Priority driver | Size |
| --- | --- | --- | --- |
| TB-398 | Full enterprise ITSM connector (OAuth, field mapping, bidirectional status, onboarding wizard) | Interoperability P3 — **V2**; out of V1/V1.1 unless the owner promotes it | L |
| TB-688 | Per-tier model-generation refresh cadence | AI/Agent readiness P2 — **V2**; depends on **TB-683** | S |
| TB-690 | Fine-tuning activation gate | Cutting-edge AI P2 — **V2**; infrastructure **TB-594** shipped; depends on **TB-683** | L |
| TB-873 | Generic OpenAI-compatible endpoint adapter (second BYO path) | Cutting-edge AI P3 — **V2**; ADR 0060 / ADR 0065 gates; depends on **TB-872** | XL |
| TB-910 | Cross-stack FinOps tagging convention | Cost-effectiveness P2 — **V2** | M |
| TB-917 | Cosmos indexing policy + partition-skew monitoring | Performance P3 — **V2**; Cosmos optional/off for pilots | M |
| TB-2108 | First non-Azure ArchLucid-managed engine adapter | Cost-effectiveness P3 — **V2**; gated on **TB-2103**–**TB-2107** and **TB-872** | XL |
| TB-2415 | Pareto alternatives for architecture mutations | Security P2 — **V2**; depends on **TB-2412** | XL |
| TB-2416 | Requirements-constrained architecture synthesis | Security P3 — **V2**; depends on **TB-2415** | XL |
