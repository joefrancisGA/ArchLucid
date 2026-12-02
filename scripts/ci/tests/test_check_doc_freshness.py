import contextlib
import io
import tempfile
import unittest
from datetime import date, timedelta
from pathlib import Path
from unittest.mock import patch

import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import check_doc_freshness as sut


class CheckDocFreshnessTests(unittest.TestCase):
    def test_future_review_date_is_reported(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            runbooks = root / "docs" / "runbooks"
            runbooks.mkdir(parents=True)
            (runbooks / "future.md").write_text("**Last reviewed:** 2099-01-01\n", encoding="utf-8")
            output = io.StringIO()
            with patch.object(sut, "repo_root", return_value=root), contextlib.redirect_stdout(output):
                result = sut.main()
            self.assertEqual(result, 0)
            self.assertIn("future.md", output.getvalue())
            self.assertIn("future", output.getvalue().lower())

    def test_invalid_calendar_date_warns_instead_of_crashing(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            runbooks = root / "docs" / "runbooks"
            runbooks.mkdir(parents=True)
            (runbooks / "bad.md").write_text("**Last reviewed:** 2026-02-30\n", encoding="utf-8")
            output = io.StringIO()
            with patch.object(sut, "repo_root", return_value=root), contextlib.redirect_stdout(output):
                result = sut.main()
            self.assertEqual(result, 0)
            self.assertIn("bad.md", output.getvalue())


    def test_stale_warning_starts_after_the_documented_day_limit(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            runbooks = root / "docs" / "runbooks"
            runbooks.mkdir(parents=True)
            today = date(2026, 12, 2)
            for filename, age in (("exact-limit.md", sut.STALE_DAYS), ("over-limit.md", sut.STALE_DAYS + 1)):
                reviewed = today - timedelta(days=age)
                (runbooks / filename).write_text(f"**Last reviewed:** {reviewed:%Y-%m-%d}\n", encoding="utf-8")
            output = io.StringIO()
            with (
                patch.object(sut, "repo_root", return_value=root),
                patch.object(sut, "date") as date_mock,
                contextlib.redirect_stdout(output),
            ):
                date_mock.today.return_value = today
                self.assertEqual(sut.main(), 0)
            self.assertIn("over-limit.md", output.getvalue())
            self.assertNotIn("exact-limit.md", output.getvalue())


if __name__ == "__main__":
    unittest.main()
