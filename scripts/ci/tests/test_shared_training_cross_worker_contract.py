"""FND-181 acceptance reference. SQLite and fake receipts are test fixtures, not product persistence."""
import concurrent.futures
import sqlite3
import tempfile
import threading
import unittest
from contextlib import closing, contextmanager
from pathlib import Path


class SharedTrainingCrossWorkerContractTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.db = Path(temp.name) / "fixtures.db"
        with self.session() as db:
            db.executescript("""
                CREATE TABLE consent (tenant TEXT PRIMARY KEY, epoch INT NOT NULL, opted_in INT NOT NULL);
                CREATE TABLE staged (tenant TEXT, epoch INT, example TEXT, PRIMARY KEY (tenant, epoch));
                CREATE TABLE erasure (
                    tenant TEXT, epoch INT, provider_unresolved INT NOT NULL,
                    local_done INT NOT NULL DEFAULT 0, provider_done INT NOT NULL DEFAULT 0,
                    PRIMARY KEY (tenant, epoch));
                INSERT INTO consent VALUES ('withdrawn', 7, 1), ('eligible', 4, 1);
                INSERT INTO staged VALUES ('withdrawn', 7, 'fixture-a'), ('eligible', 4, 'fixture-b');
            """)

    @contextmanager
    def session(self):
        db = sqlite3.connect(self.db, timeout=4)
        try:
            with db:
                yield db
        finally:
            db.close()

    def current_batch(self):
        with self.session() as db:
            return db.execute("""
                SELECT s.tenant, s.epoch, s.example FROM staged s
                JOIN consent c ON c.tenant=s.tenant AND c.epoch=s.epoch AND c.opted_in=1
                ORDER BY s.tenant
            """).fetchall()

    def withdraw(self, unresolved=False):
        with self.session() as db:
            db.execute("BEGIN IMMEDIATE")
            self.assertEqual(1, db.execute("""
                UPDATE consent SET epoch=epoch+1, opted_in=0
                WHERE tenant='withdrawn' AND epoch=7 AND opted_in=1
            """).rowcount)
            db.execute("INSERT INTO erasure (tenant,epoch,provider_unresolved) VALUES ('withdrawn',7,?)", (unresolved,))

    def accepts_staged_key(self, tenant, epoch):
        with self.session() as db:
            return db.execute("""
                SELECT 1 FROM consent WHERE tenant=? AND epoch=? AND opted_in=1
            """, (tenant, epoch)).fetchone() is not None

    def erasure_complete(self):
        with self.session() as db:
            return db.execute("""
                SELECT local_done AND (NOT provider_unresolved OR provider_done)
                FROM erasure WHERE tenant='withdrawn' AND epoch=7
            """).fetchone()[0] == 1

    def test_committed_withdrawal_fences_cached_selection_in_another_worker_and_a_new_batch(self):
        staged = threading.Event()
        resume = threading.Event()

        def worker():
            before = self.current_batch()
            staged.set()
            if not resume.wait(5):
                raise TimeoutError("test did not release worker")
            return before, [row for row in before if self.accepts_staged_key(*row[:2])]

        with concurrent.futures.ThreadPoolExecutor(max_workers=1) as workers:
            pending = workers.submit(worker)
            try:
                self.assertTrue(staged.wait(5))
                self.withdraw()
            finally:
                resume.set()
            cached, released = pending.result(timeout=5)

        self.assertEqual([("eligible", 4, "fixture-b"), ("withdrawn", 7, "fixture-a")], cached)
        self.assertEqual([("eligible", 4, "fixture-b")], released)
        self.assertEqual(released, self.current_batch())
        self.assertFalse(self.erasure_complete())
        with self.session() as db:
            db.execute("UPDATE consent SET epoch=9, opted_in=1 WHERE tenant='withdrawn'")
        self.assertFalse(self.accepts_staged_key("withdrawn", 7))
        self.assertEqual(released, self.current_batch())

    def test_pre_withdrawal_backup_cannot_restore_consent_or_reintroduce_retired_rows(self):
        backup = self.db.with_name("restored-before-withdrawal.db")
        with self.session() as db:
            with closing(sqlite3.connect(backup)) as copy:
                db.backup(copy)

        self.withdraw()
        with self.session() as db:
            db.execute("DELETE FROM staged WHERE tenant='withdrawn' AND epoch=7")
            db.execute("ATTACH DATABASE ? AS restored", (str(backup),))
            self.assertEqual(
                (7, 1),
                db.execute("SELECT epoch, opted_in FROM restored.consent WHERE tenant='withdrawn'").fetchone(),
            )
            admitted = db.execute("""
                SELECT s.tenant, s.epoch, s.example FROM restored.staged s
                JOIN main.consent c ON c.tenant=s.tenant AND c.epoch=s.epoch AND c.opted_in=1
                WHERE NOT EXISTS (
                    SELECT 1 FROM main.erasure e WHERE e.tenant=s.tenant AND e.epoch=s.epoch
                )
                ORDER BY s.tenant
            """).fetchall()
            self.assertEqual([("eligible", 4, "fixture-b")], admitted)
            self.assertIsNotNone(db.execute(
                "SELECT 1 FROM restored.staged WHERE tenant='withdrawn' AND epoch=7"
            ).fetchone())

        self.assertFalse(self.accepts_staged_key("withdrawn", 7))
        self.assertFalse(self.erasure_complete(), "the isolated backup still contains a retrievable copy")

    def test_local_deletion_and_matching_provider_disposition_are_separate_from_batch_exclusion(self):
        self.withdraw(unresolved=True)
        self.assertEqual([("eligible", 4, "fixture-b")], self.current_batch())
        with self.session() as db:
            db.execute("DELETE FROM staged WHERE tenant='withdrawn' AND epoch=7")
            db.execute("UPDATE erasure SET local_done=1 WHERE tenant='withdrawn' AND epoch=7")
            self.assertEqual(0, db.execute("""
                UPDATE erasure SET provider_done=1 WHERE tenant='withdrawn' AND epoch=8
            """).rowcount)
        self.assertFalse(self.erasure_complete())
        with self.session() as db:
            self.assertEqual(1, db.execute("""
                UPDATE erasure SET provider_done=1 WHERE tenant='withdrawn' AND epoch=7
                  AND provider_unresolved=1
            """).rowcount)
        self.assertTrue(self.erasure_complete())
        self.assertEqual([("eligible", 4, "fixture-b")], self.current_batch())


if __name__ == "__main__":
    unittest.main()
