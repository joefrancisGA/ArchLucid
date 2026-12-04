# FND-136 conditional approval history

This slice implements the persistence foundation identified in [the gap audit](https://github.com/joefrancisGA/ArchLucid/pull/9371). It adds read-only, versioned storage next to the existing exception without altering its state machine, making a legacy waiver conditional, or allowing the application to issue approvals.

- Every stored revision refers to the exact exception, tenant, workspace, project and finding. Revisions form a contiguous chain. The v1 basis retains the owner and independent approver, approval receipt, original severity and exposure, business justification, evidence identity and digest, control/resource, policy revision and limit, criticality, and validity.
- The read projection distinguishes missing/foreign exceptions, legacy exceptions with no recorded basis, unreadable or unsupported data, and a recorded basis. It checks the latest row's storage scope, predecessor, exact UTF-8 stored payload digest and wire shape. It never falls back to an older approval when the newest is unknown.
- No normal application insert, update or delete path is enabled. The migration denies those writes to the existing application role. An explicitly authorized parent exception purge still removes dependent history. The rollback refuses to drop a populated history table.
- A recorded basis is **not** a current coverage decision. The approval publisher, approval authentication, predicate revalidation, explicit supersession, and routing changes are separate. Legacy renewals do not edit any basis. No synthetic result is a cross-product receipt.

The focused workflow runs nine binding cases and two disposable SQL cases covering legacy create/renew/revoke, exact scoping and chain constraints, role denial, prior bytes, unsupported latest versions and authorized parent deletion.
