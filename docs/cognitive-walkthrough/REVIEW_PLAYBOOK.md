# Cognitive walkthrough review playbook

Read the [program overview](README.md) and [E2E integration](E2E_INTEGRATION.md) first. This is a repeatable reviewer brief and a template for notes. It is not an automated score or a substitute for human usability observation.

## Reviewer brief

> You are reviewing SecureNow from the perspective of the supplied user role, goals and product familiarity. Use only the captured user-visible material during the first pass. Do not read the intended click path or infer that hidden metadata was visible. At each checkpoint, state the next action you would take, the cue that tells you it is appropriate, the outcome you expect, and what would make you hesitate or choose another action. Say when the evidence is missing.
>
> Now compare your prediction with the intended action and observed feedback. Look for unnecessary steps, unclear or competing actions, uncertainty about progress or results, inconsistent wording and behavior across equivalent pages, and help that is missing or appears too far from the problem. Identify the exact text, visual cue, or absence involved and explain the likely effect. Cite the evidence item. Distinguish a functional defect, a review hypothesis, and an actual human observation.
>
> Group repeat observations by root pattern. Offer no more than three owner decisions in a run, and fewer if the evidence doesn't warrant them. For each, provide the most likely explanation, two viable choices (include keeping the current behavior when reasonable), the recommended default and its cost or downside, and a way to verify the decision. Do not change code, grant access, or report a launch conclusion from the walkthrough.

## Screenshot-first owner walkthrough

Use this facilitation sequence for owner-facing walkthroughs. It supplements the reviewer brief above and works in chat or asynchronously. Show one screenshot and ask one question at a time.

1. **Show the screen without coaching.** Give only the user role, task and any context that would actually be known at that point. Keep the intended path, next screenshot, test assertions, AI findings and proposed fixes out of view.
2. **Ask for an explanation in the reviewer's own words.** Start with “Looking at this screen, what do you think is happening?” Wait for the response before giving your interpretation or advancing. Record the first interpretation and any hesitation before follow-up. “I can't tell” is useful evidence. For routine screens, follow up on what the reviewer would do next and what they expect to happen. For consequential actions, probe what will change, when it takes effect and whether they can still back out. For an access grant, also ask what permissions or resources the action gives the product.
3. **Debrief together.** After the initial response and any neutral follow-up, reveal the actual behavior. Compare it with the reviewer's explanation and identify the exact wording, placement, or missing cue that led to any gap. Discuss the smallest change that could make the screen clearer. If there is a real design trade-off, show the alternatives and ask for a decision rather than supplying the answer in the first prompt.
4. **Record and verify separately.** Keep the first interpretation, actual behavior, visible cue, and agreed change or open question in the decision card. Check a revised screen against the same task. An owner who has just seen the explanation can compare versions, but a fresh reviewer provides stronger evidence of unaided understanding. Label this as an owner review, not uncoached customer evidence.

**Example — Connect Azure:** Before the grant, ask “What do you expect to happen if you continue?” Only after the answer, probe what access would be granted and whether the reviewer can still exit without granting it. An E2E test can check that the access explanation is visible and, if confirmation is required, that no grant takes effect before confirmation. The walkthrough checks whether the reviewer could explain that distinction. A checked box does not prove understanding, and neither result substitutes for the other.

## Decision-card template

| Field | Content |
| --- | --- |
| Journey and checkpoint | Role/edition, current goal, state and evidence link. |
| What happened | Reviewer's first explanation in their own words (for owner walkthroughs), exact visible cue or missing cue, actual behavior, and any uncertainty. |
| Why it matters | Specific cost, such as a wrong turn, inability to recover, or misunderstanding what the result proves. |
| Decision | Two choices with the trade-off, followed by a recommended default. |
| Follow-through | Owner or primary backlog item, resolution, and what a repeat run or human observation would verify. |

**Hypothetical example:** A first-run screen makes the primary assessment action visible, but the captured screen does not say what result the user will get. Reuse a one-sentence result preview near the action, or show a sample result first. Start with the sentence if it answers the question without requiring another click. Rerun the same start screen and verify the accepted cue is visible; a participant session can then tell us whether it actually reduced hesitation. This is an example, not an observed SecureNow defect.

Record notes against the [walkthrough backlog](BACKLOG.md). Keep uncoached participant findings under the existing [GTM observation protocol](../go-to-market/FIRST_SESSION_COGNITIVE_LOAD_OBSERVATION.md) and reference them rather than copying identifying information.
