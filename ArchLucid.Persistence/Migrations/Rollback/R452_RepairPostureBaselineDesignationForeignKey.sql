/*
    452 is a forward-only scope repair. The legacy reference does not bind the
    designation to its canonical tenant, workspace, project and baseline key.
    A fresh 449 may already have applied this repair, so a journal entry cannot
    show which old shape was present. Do not remove the scoped foreign key, drop
    either evidence table, or reconstruct the legacy reference.

    For application rollback, retain the repaired schema and use a compatible build.
    If a catalog restore is unavoidable, quiesce writers and restore an approved
    recovery point to a separate catalog. Validate all binding scopes and reconcile
    retained evidence before directing traffic there. Otherwise use a forward fix.
*/
THROW 51452, 'Migration 452 has no safe in-place rollback. Keep the scoped baseline foreign key and follow the documented recovery path.', 1;
GO
