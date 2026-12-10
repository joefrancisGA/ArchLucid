> **Scope:** Contributor — engineering closeout for delivered FND-151–156 slices on master; hosted promotion and live-path adapters remain GTM/owner work.

# FND-151–156 foundation engineering closeout — attacker security state

**Status:** Engineering **closed** for delivered slices through FND-156 symbolic compare (merged [#10513](https://github.com/joefrancisGA/ArchLucid/pull/10513), 2026-12-09).

## Shipped

| ID | Delivered |
|----|-----------|
| **FND-151** | Attacker state trace contracts + `GET …/attacker-state-trace` — [closeout](FND151_ENGINEERING_CLOSEOUT.md) |
| **FND-152** | Transition evaluation + `GET …/attacker-state-transition-evaluation` — [closeout](FND152_ENGINEERING_CLOSEOUT.md) |
| **FND-153** | Path feasibility + witness + `GET …/attacker-state-path-feasibility` — [closeout](FND153_ENGINEERING_CLOSEOUT.md) |
| **FND-154** | Bounded reachability + `GET …/attacker-state-bounded-reachability` |
| **FND-155** | Authority gate (slices 1–5): path/rank/finding/prioritization APIs, snapshot search-coverage on authority paths, attack-path JSON export, operator UI — [closeout](FND155_ENGINEERING_CLOSEOUT.md) |
| **FND-156** | Product pipeline receipts; full symbolic suite; Python `compare` in tests |

Slice docs: `docs/assurance/FND151_SLICE1_*` through `FND156_SLICE2_FULL_SUITE_COMPARE.md`.

## Per-FND engineering closeouts

Per-id closeout docs list slice tables and representative verification commands. No `FND154_ENGINEERING_CLOSEOUT.md` or `FND156_ENGINEERING_CLOSEOUT.md` on `origin/master` yet; use slice docs and the shipped table above until those land.

| FND id | Closeout path | Note |
|--------|---------------|------|
| **FND-151** | [`FND151_ENGINEERING_CLOSEOUT.md`](FND151_ENGINEERING_CLOSEOUT.md) | on master |
| **FND-152** | [`FND152_ENGINEERING_CLOSEOUT.md`](FND152_ENGINEERING_CLOSEOUT.md) | on master |
| **FND-153** | [`FND153_ENGINEERING_CLOSEOUT.md`](FND153_ENGINEERING_CLOSEOUT.md) | on master |
| **FND-155** | [`FND155_ENGINEERING_CLOSEOUT.md`](FND155_ENGINEERING_CLOSEOUT.md) | on master |

## Owner / follow-on (not claimed closed here)

Per-FND engineering closeouts supersede this document for verification commands but not for GTM/live-path remainders below.

- FND-152 live Azure RBAC outside snapshot materialization ([slice 2](FND152_SLICE2_INVENTORY_TRANSITION_CONDITION.md) covers inventory hop conditions).
- FND-156 symbolic vs evidence-path stack alignment for all frames ([slice 3](FND156_SLICE3_ATTACKER_STACK_ALIGNMENT.md) covers representative seeds).
- FND-156 hosted promotion pins and release-custody compare receipts.
- Live evidence-path → symbolic graph adapter (fixtures only for FND-156 oracle wiring today).

All attacker-state and receipt surfaces keep `AuthorizesExecution: false` and `PromotionAuthorized: false`.