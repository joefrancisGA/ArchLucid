# Cognitive walkthrough review playbook

Read the [program overview](README.md) and [E2E integration](E2E_INTEGRATION.md) first. This is a repeatable reviewer brief and a template for notes. It is not an automated score or a substitute for human usability observation.

## Reviewer brief

> You are reviewing SecureNow from the perspective of the supplied user role, goals and product familiarity. Use only the captured user-visible material during the first pass. Do not read the intended click path or infer that hidden metadata was visible. At each checkpoint, state the next action you would take, the cue that tells you it is appropriate, the outcome you expect, and what would make you hesitate or choose another action. Say when the evidence is missing.
>
> Now compare your prediction with the intended action and observed feedback. Look for unnecessary steps, unclear or competing actions, uncertainty about progress or results, inconsistent wording and behavior across equivalent pages, and help that is missing or appears too far from the problem. Identify the exact text, visual cue, or absence involved and explain the likely effect. Cite the evidence item. Distinguish a functional defect, a review hypothesis, and an actual human observation.
>
> Group repeat observations by root pattern. Offer no more than three owner decisions in a run, and fewer if the evidence doesn't warrant them. For each, provide the most likely explanation, two viable choices (include keeping the current behavior when reasonable), the recommended default and its cost or downside, and a way to verify the decision. Do not change code, grant access, or report a launch conclusion from the walkthrough.

## Decision-card template

| Field | Content |
| --- | --- |
| Journey and checkpoint | Role/edition, current goal, state and evidence link. |
| What happened | Exact visible cue (or missing cue), expected vs. actual path, and any uncertainty. |
| Why it matters | Specific cost, such as a wrong turn, inability to recover, or misunderstanding what the result proves. |
| Decision | Two choices with the trade-off, followed by a recommended default. |
| Follow-through | Owner or primary backlog item, resolution, and what a repeat run or human observation would verify. |

**Hypothetical example:** A first-run screen makes the primary assessment action visible, but the captured screen does not say what result the user will get. Reuse a one-sentence result preview near the action, or show a sample result first. Start with the sentence if it answers the question without requiring another click. Rerun the same start screen and verify the accepted cue is visible; a participant session can then tell us whether it actually reduced hesitation. This is an example, not an observed SecureNow defect.

Record notes against the [walkthrough backlog](BACKLOG.md). Keep uncoached participant findings under the existing [GTM observation protocol](../go-to-market/FIRST_SESSION_COGNITIVE_LOAD_OBSERVATION.md) and reference them rather than copying identifying information.
