# Cognitive walkthrough program

**Scope:** Internal product-quality and usability work for SecureNow in ArchLucid. This is a standing workstream for reducing manual QA and first-use friction, not a new release gate.

An end-to-end test follows an intended route. A cognitive walkthrough asks whether a person who does not know that route could discover it, understand what will happen, recover when something goes wrong, and recognize a useful result. Use the same run to answer both questions, but keep the conclusions separate.

| Source of record | Owns |
| --- | --- |
| [E2E testing](E2E_INTEGRATION.md) | Functional journey assertions and reproducible evidence from the running UI. |
| [Cognitive walkthrough backlog](BACKLOG.md) | Evidence-backed friction, decisions about simplification, consistency and help, and follow-up verification. |
| [GTM backlog](../go-to-market/GTM_BACKLOG.md) | Human observation, external validation, buyer-facing readiness and any publication or launch decision. |
| [First-session observation protocol](../go-to-market/FIRST_SESSION_COGNITIVE_LOAD_OBSERVATION.md) | How to observe an uncoached human and record what actually happened. AI can help prepare this session, not stand in for a participant. |

## What we want to learn

- Can a first-time user tell where they are, what to do next, and why it is worth doing?
- Is a step, choice, or prerequisite unnecessary? Is a sensible default possible without hiding meaningful control?
- Can a user predict what an action will do before taking it and tell afterward whether it worked?
- Can a user distinguish empty, incomplete, denied, and failed outcomes and recover without guessing?
- Do the same terms, actions, and status patterns mean the same things across pages? Compare against the [UI design system](../library/UI_DESIGN_SYSTEM.md) and preserve differences required by role, product, or capability.
- Does help answer the immediate question in place? Does it tell users what to try next without requiring them to read a tour?
- Does the result explain what it proves and what it does not? For example, recorded configuration is not observed reachability.

## How to start

1. Pilot one existing SecureNow journey with a first-time evaluator and synthetic data, from a known entry point to a useful result. See [CW-001 and CW-002](BACKLOG.md#active-items).
2. Capture a baseline, review it with the [review playbook](REVIEW_PLAYBOOK.md), and ask the owner only for the decisions that warrant their time.
3. After a decision, verify the change in the same journey and encode the stable part of the decision as a deterministic check where practical.
4. Expand to a route inventory ([CW-003 matrix](inventories/CW-003-securenow-route-matrix-2026-12-11.md)), then prioritize additional journeys by buyer impact, user uncertainty, and how much recurring manual QA can be retired. Owner walk sheets: [M-311 teach-back](facilitator/M-311-uncoached-teach-back.md), [G-QA-08](facilitator/G-QA-08-securenow-free-preview.md), [M-315](facilitator/M-315-stuck-state-owner-check.md).

Judge the pilot by owner minutes spent reviewing, accepted findings versus dismissed or duplicate ones, and decisions that can be verified on a repeat run. Do not use screenshot count or a model-generated usability score as evidence of improved usability.

Method reference: [Nielsen Norman Group cognitive walkthrough workshop](https://www.nngroup.com/articles/cognitive-walkthrough-workshop/). The scripted evidence, blind AI pass, and backlog routing are this project's adaptation.
