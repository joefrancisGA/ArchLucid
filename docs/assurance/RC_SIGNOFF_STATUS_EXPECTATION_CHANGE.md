# Release signoff execution-state expectation

The signoff bundle now describes whether a check ran separately from the decision derived from its evidence. In the missing-artifact regression, the expected gate still has legacy status `SKIPPED` and its original reason. It now additionally requires `executionState: MISSING`. That is different from an attached artifact explicitly reporting `SKIPPED`.

**Reason.** A release operator must be able to tell whether to retrieve evidence, run a skipped check, or investigate a canceled job. A canceled or timed-out mandatory execution cannot borrow an earlier passing verdict.

**Consumers.** JSON readers of `archlucid.rc-evidence-signoff-bundle.v1` get an additive field. The operator Markdown gets a separate Execution column. The strict RC command and its workflow consumers still hold for missing required evidence, and hold if explicit cancellation or failure conflicts with a passing verdict.

**Verification.** The mixed-state regression separately asserts passed, skipped, canceled and missing rows. A second fixture asserts that a timed-out execution overrides a carried-forward pass. These expectations do not change the gate configuration or launch CI.
