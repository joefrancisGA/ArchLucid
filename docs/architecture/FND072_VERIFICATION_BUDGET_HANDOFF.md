# FND-072 verification budget handoff

A deferred verification is not a verified finding. In ArchLucid, the closed-loop
review and specialist substantiation paths keep deferred findings out of the
downstream adversarial model request. A second model challenge must not bypass a
known verification deferral. High and Critical findings instead emit an advisory
question linked to the exact finding ID and ask the operator to compare the
claim against the cited scoped evidence. Routine deferred claims retain the
existing deterministic challenge behavior. Neither lane grants finding authority.

In SecureNow, a scoped stored crown-jewel assertion qualifies the path for the
existing material budget. When verification defers, the persisted explanation
retains the stored-path fallback and adds a human-review instruction next to
the explicit unverified outcome. The path and cited evidence are kept. This
does not change the path verdict or manufacture an inventory observation.

The focused regression replay exercises three decisions in each product using
the actual budget with a stubbed completion provider and fake clock. An ordinary
call uses its share, a second ordinary call cannot consume the material reserve,
and a material call is admitted. Timeout then leaves the claim unverified and
surfaces a review handoff even when a supportive provider reply arrives late.
The ArchLucid case checks that the finding cannot enter the cache, publish, or
reach a second model challenge.

A handoff is an operator-visible review request, not automated reviewer
assignment or an adjudication. FND-080's reviewed synthetic workflow is not a
customer case queue. These regressions do not measure live provider latency,
billed cost, tenant-wide starvation, or production deferral rates. Those are
separate operational follow-up.

## Verified engineering closeout

The scoped budget implementation shipped in [#8053](https://github.com/joefrancisGA/ArchLucid/pull/8053) and
[#8061](https://github.com/joefrancisGA/ArchLucid/pull/8061). The material handoff and deferred-review behavior shipped in
[#8828](https://github.com/joefrancisGA/ArchLucid/pull/8828). [#8913](https://github.com/joefrancisGA/ArchLucid/pull/8913)
aligned an older timeout assertion with the shipped contract by requiring zero follow-on reviewer calls.

[Hosted run 46919822709](https://github.com/joefrancisGA/ArchLucid/actions/runs/46919822709) tested checkout
`a16c9f5bbfe6a809e5853b54cb529b58839305cf`. The
[retained focused TRX](https://github.com/joefrancisGA/ArchLucid/actions/runs/46919822709/artifacts/15634740305) records 262 passes, zero failures, and zero skips.
Both named FND-072 cases executed exactly once and passed:

- ArchLucid: `Admitted_critical_review_times_out_to_a_human_handoff_without_another_model_challenge`.
- SecureNow: `Material_path_uses_reserved_capacity_and_persists_a_review_handoff_on_timeout`.

The changed implementation and test files from #8828 match the tested checkout on the closeout base
`72d35567bacd8ee899d052430d889668569b1547`. The regression uses a stubbed completion provider and controlled time. It attests the
shipped deadline, reserve, and handoff behavior, not actual provider performance or the eligibility
of additional verification producers. There is no new execution or adjudication authority.

## Operational follow-up

[G-OPS-14](../go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution) owns measurement on a representative
authorized deployment. It covers observed verification latency, actual billed cost, deferral rates,
and whether routine work is starved under sustained material demand. Those results remain unmeasured
by the engineering replay.
