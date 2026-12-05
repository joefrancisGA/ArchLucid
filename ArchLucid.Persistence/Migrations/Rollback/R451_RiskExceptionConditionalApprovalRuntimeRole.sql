/*
    451 is a forward-only permission repair. A migrated catalog cannot reliably
    distinguish role creation and newly granted access from pre-existing role
    ownership, membership, and permissions. Do not drop the shared runtime role,
    revoke its read access indiscriminately, or remove the write denials.

    For application rollback, retain the database permissions and deploy a compatible
    application build. If a catalog restore is unavoidable, quiesce writers and
    restore an approved pre-451 recovery point to a separate catalog. Before switching
    traffic, verify the runtime identity still cannot write the approval history and
    reconcile post-recovery-point evidence. Otherwise use a reviewed forward fix.
*/
THROW 51451, 'Migration 451 has no safe in-place rollback. Preserve runtime write denials and follow the documented recovery path.', 1;
GO
