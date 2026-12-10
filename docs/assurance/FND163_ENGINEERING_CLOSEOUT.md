# FND-163 engineering closeout — test integrity and regression preservation procedure

**Status:** Engineering **closed** for the bounded TG-AUD-01 procedural slice (2026-12-10). Procedure shipped in [#8328](https://github.com/joefrancisGA/ArchLucid/pull/8328) (2026-12-03 narrative in [active backlog](../ACTIVE_TECHNICAL_BACKLOG.md)).

## Shipped

| Area | Evidence |
| --- | --- |
| Canonical cross-agent procedure | [AI_ASSISTED_DEVELOPMENT_GOVERNANCE.md](../engineering/AI_ASSISTED_DEVELOPMENT_GOVERNANCE.md#23-mandatory-test-integrity-and-regression-preservation) §2.3 — material-change identification, four mismatch paths, evidence/review, ten review exercises |
| Cursor enforcement (discovery) | [.cursor/rules/Test-Integrity-Regression-Preservation.mdc](../../.cursor/rules/Test-Integrity-Regression-Preservation.mdc) — `alwaysApply: true`, single link to §2.3 |
| Review disposition examples | **TI-01** through **TI-10** in §2.3 table (accept/ref/reject/diagnose outcomes; not executable PR policy) |
| FND-166 linkage | Procedure cites [automatic regression policy](../assurance/AUTOMATIC_REGRESSION_POLICY.md#critical-defect-intake-and-ci) for confirmed defects in scope |
| Contract verification | `scripts/ci/tests/test_test_integrity_governance.py` — policy/rule anchors, workflow discovery, material terms, mismatch paths, disposition table, negative controls (weakened example, disabled rule), explicit non-claim of merge-blocking guard |

## What this slice is

- A **review standard** for ChatGPT, Codex, Cursor, and delegated agents before materially changing what a test proves or whether it runs.
- **Governance contract tests** pin the procedure text, Cursor rule wiring, and acceptance dispositions; they are **verification**, not automated PR enforcement or branch protection.

## Verification

```bash
python3 -m unittest discover -s scripts/ci/tests -p test_test_integrity_governance.py -v
```

Eight tests cover: active Cursor rule → canonical heading anchor; agent instruction discovery; material-change vocabulary; four mismatch classifications; replay/alternative/unverified language; TI-01–TI-10 disposition parity; drift negative controls.

## Adjacent slices (not FND-163)

| ID | Role |
| --- | --- |
| **FND-165** | Advisory diff reporting for reviewers — [engineering closeout](FND165_ENGINEERING_CLOSEOUT.md). Signals are review leads under this procedure; scanner is adjunct, not auto-enforcement. |
| **FND-166** | Registered Critical defect intake and bounded replay — [automatic regression policy](AUTOMATIC_REGRESSION_POLICY.md). |
| **FND-171** | Registered-oracle traceability for manifest scope — [engineering closeout](FND171_ENGINEERING_CLOSEOUT.md). |

## Out of scope (owner / GTM / long-form)

- Executable PR-blocking enforcement or new scanners for test weakening.
- Risk-stratified human labeling and merge-blocking promotion (**G-ASSURANCE-48**).
- **FND-165** advisory diff scanner workflows (separate closeout).
- **FND-166** automatic regression intake/replay beyond policy linkage in §2.3.
- Exhaustive repository-wide recall of every test-weakening pattern.