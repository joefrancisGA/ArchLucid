"""Named Aspects command isolation and mutation evidence, using synthetic Git."""
import hashlib
import json
from math import fsum
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import aspects_commands as commands


class NamedAspectsTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.repo = Path(self.tmp.name)
        self.git('init', '-q')
        self.git('config', 'user.name', 'Fixture')
        self.git('config', 'user.email', 'fixture@example.test')
        for i in range(124):
            self.write(f'Core/P{i:02}.cs', 'one\ntwo\n')
        for i in range(12):
            self.write(f'Core.Tests/P{i:02}Tests.cs', 'assertion\n')
        self.write('Core.Tests/TenantIsolationTests.cs', 'assertion\n')
        self.write('infra/main.tf', 'resource\n')
        self.write('archlucid-ui/src/app/example/page.tsx', 'page\n')
        self.write('archlucid-ui/src/server/adapter.ts', 'adapter\n')
        self.write('archlucid-ui/public/worker.js', 'worker\n')
        self.write('archlucid-ui/src/ui.test.tsx', 'assertion\n')
        self.write('archlucid-ui/e2e/check.spec.ts', 'assertion\n')
        self.write('archlucid-ui/e2e/helpers/mock.ts', 'helper\n')
        self.write('archlucid-ui/scripts/build.mjs', 'script\n')
        self.write('archlucid-ui/next.config.ts', 'config\n')
        self.write('ArchLucid.TestSupport/FakeClock.cs', 'support\n')
        self.write('ArchLucid.ReviewApiHarness/Journey.cs', 'harness\n')
        self.write('scripts/report.py', 'report\n')
        self.target = 'ApplicationGraphMergeProperties'
        self.write(commands.SCOPED_TARGETS[self.target], json.dumps({'stryker-config': {
            'project': 'Core/Core.csproj', 'mutate': ['**/Gate.cs'], 'test-case-filter': 'FullyQualifiedName~GateTests',
            'test-projects': ['Core.Tests/Core.Tests.csproj'], 'reporters': ['json'],
        }}))
        self.git('add', '-A')
        self.git('commit', '-qm', 'fixture')
        self.head = self.git('rev-parse', 'HEAD')

    def git(self, *args):
        return subprocess.run(['git', '-C', str(self.repo), *args],
                              check=True, capture_output=True, text=True).stdout.strip()

    def write(self, path, text):
        target = self.repo / path
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(text, encoding='utf-8')
        return target

    def test_defaults_and_risk_priority(self):
        prod = commands.review_plan(self.repo, 'aspects', self.head)
        test = commands.review_plan(self.repo, 'test-aspects', self.head)
        self.assertEqual(prod['requested_files'], 120)
        self.assertEqual(len(prod['candidates']), 120)
        self.assertEqual(len(test['candidates']), 10)
        self.assertTrue(all(x['lane'] == 'production' for x in prod['candidates']))
        self.assertTrue(all(x['lane'] == 'test' for x in test['candidates']))
        self.assertIn('TenantIsolationTests.cs', test['candidates'][0]['path'])
        self.assertEqual(len(commands.review_plan(self.repo, 'aspects', self.head, 3)['candidates']), 3)
        self.assertFalse(commands.ledger_path(self.repo, 'test-aspects').exists())

    def test_backend_cli_defaults_to_fast_with_40_file_checkpoints(self):
        runner = Path(commands.__file__).resolve()
        args = [sys.executable, str(runner), '--repo', str(self.repo),
                'aspects', 'plan', '--head', self.head]
        plan = json.loads(subprocess.run(args, check=True, capture_output=True, text=True).stdout)
        self.assertEqual(plan['requested_files'], 120)
        self.assertEqual(plan['checkpoint_files'], 40)
        self.assertEqual(plan['mode'], 'fast')
        self.assertEqual(plan['lane'], 'backend-product')
        self.assertEqual(len(plan['candidates']), 120)
        override = json.loads(
            subprocess.run([*args, '--limit', '35'], check=True, capture_output=True, text=True).stdout)
        self.assertEqual(override['requested_files'], 35)
        self.assertEqual(override['candidates'], plan['candidates'][:35])

    def test_scope_is_filtered_before_limit_and_aliases_share_the_backend_queue(self):
        def paths(command, limit=None):
            return [r['path'] for r in commands.review_plan(self.repo, command, self.head, limit)['candidates']]
        backend = paths('aspects')
        self.assertEqual(backend, paths('aspects-fast'))
        self.assertEqual(backend, paths('aspects-backend'))
        self.assertEqual(len(backend), 120)
        frontend = paths('aspects-front-end', 2)
        self.assertEqual(len(frontend), 2)
        self.assertTrue(all(p.startswith(('archlucid-ui/src/', 'archlucid-ui/public/')) for p in frontend))
        self.assertEqual(paths('aspects-front-end'), paths('aspects-frontend'))
        tooling = paths('aspects-tooling')
        self.assertIn('archlucid-ui/e2e/helpers/mock.ts', tooling)
        self.assertIn('ArchLucid.TestSupport/FakeClock.cs', tooling)
        self.assertIn('ArchLucid.ReviewApiHarness/Journey.cs', tooling)
        self.assertIn('infra/main.tf', tooling)
        self.assertIn('scripts/report.py', tooling)
        self.assertIn('archlucid-ui/next.config.ts', tooling)
        self.assertTrue(set(tooling).isdisjoint(frontend + backend + paths('test-aspects')))
        self.assertEqual(len(paths('aspects-tooling', 1)), 1)

    def test_source_aliases_reuse_ledger_and_frontend_progress_does_not_skip_other_scopes(self):
        p = 'archlucid-ui/src/app/example/page.tsx'
        backend_before = commands.review_plan(self.repo, 'aspects', self.head)['candidates']
        tool_before = commands.review_plan(self.repo, 'aspects-tooling', self.head)['candidates']
        self.assertTrue(commands.record_lane_review(
            self.repo, 'aspects-front-end', self.head, p, ['1'], 'ui1', 'defect', 'UI-1'))
        self.assertEqual(commands.ledger_path(self.repo, 'aspects'), commands.ledger_path(self.repo, 'aspects-tooling'))
        self.assertIsNone(commands.review_report(self.repo, 'aspects')['latest'])
        self.assertEqual(commands.review_report(self.repo, 'aspects-front-end')['latest']['defects_per_kloc'], 1000)
        self.assertEqual(commands.review_plan(self.repo, 'aspects', self.head)['candidates'], backend_before)
        self.assertEqual(commands.review_plan(self.repo, 'aspects-tooling', self.head)['candidates'], tool_before)
        self.assertNotIn(p, [r['path'] for r in commands.review_plan(self.repo, 'aspects-front-end', self.head)['candidates']])
        with self.assertRaisesRegex(ValueError, 'only tooling'):
            commands.record_lane_review(self.repo, 'aspects-tooling', self.head, p, ['1'], 'wrong', 'clean')

    def test_ledger_and_density_isolation(self):
        commands.record_lane_review(self.repo, 'aspects', self.head, 'Core/P00.cs',
                                    ['1-2'], 'p1', 'defect', 'P-1')
        args = (self.repo, 'test-aspects', self.head, 'Core.Tests/P00Tests.cs',
                ['1'], 't1', 'defect', 'T-1')
        self.assertTrue(commands.record_lane_review(
            *args, notes='Independent wrong-tenant assertion absent',
            category='authorization-isolation', severity='critical'))
        self.assertFalse(commands.record_lane_review(
            *args, notes='Same evidence', category='authorization-isolation', severity='critical'))
        self.assertEqual(commands.review_report(self.repo, 'aspects')['latest']['cumulative_path_blob_loc'], 2)
        report = commands.review_report(self.repo, 'test-aspects')
        self.assertEqual(report['latest']['cumulative_path_blob_loc'], 1)
        self.assertEqual(report['latest']['cumulative_defects'], 1)
        self.assertEqual(report['defects_by_severity'], {'critical': 1})
        self.assertIsNone(report['latest']['sma25'])
        self.assertNotIn('Core.Tests/P00Tests.cs', [
            row['path'] for row in commands.review_plan(self.repo, 'test-aspects', self.head)['candidates']])

    def test_cross_lane_and_unsupported_claims_rejected(self):
        with self.assertRaisesRegex(ValueError, 'only backend-product'):
            commands.record_lane_review(self.repo, 'aspects', self.head,
                'Core.Tests/P00Tests.cs', ['1'], 'bad', 'clean')
        with self.assertRaisesRegex(ValueError, 'notes'):
            commands.record_lane_review(self.repo, 'test-aspects', self.head,
                'Core.Tests/P00Tests.cs', ['1'], 'bad', 'clean')
        with self.assertRaisesRegex(ValueError, 'category and severity'):
            commands.record_lane_review(self.repo, 'test-aspects', self.head,
                'Core.Tests/P00Tests.cs', ['1'], 'bad', 'defect', 'T-bad', notes='evidence')
        with self.assertRaisesRegex(ValueError, 'positive'):
            commands.review_plan(self.repo, 'test-aspects', self.head, 0)

    def test_moving_windows_and_no_duplicate_loc_or_defect_credit(self):
        rows = []
        for i in range(701):
            rows.append({'verified': True, 'review_track': 'systematic',
                         'review_outcome': 'defect' if i < 2 else 'clean',
                         'defect_id': 'shared' if i < 2 else None,
                         'review_id': str(i), 'path': str(i), 'blob': 'blob',
                         'baseline': self.head, 'spans': [[1, 1]]})
        series = commands.density_series(rows + [rows[-1], rows[0]])
        self.assertEqual(len(series), 701)
        self.assertEqual(series[-1]['cumulative_defects'], 1)
        self.assertEqual(series[-1]['cumulative_path_blob_loc'], 701)
        self.assertIsNone(series[23]['sma25'])
        self.assertIsNone(series[698]['sma700'])
        # This fixture contributes one distinct defect and one new line at each
        # successive cumulative denominator, independent of the reported series.
        for key, width, end, start in [
            ('sma25', 25, 25, 1), ('sma25', 25, 26, 2),
            ('sma700', 700, 700, 1), ('sma700', 700, 701, 2),
        ]:
            with self.subTest(window=width, observation=end):
                expected = fsum(1000 / denominator for denominator in range(start, end + 1)) / width
                self.assertAlmostEqual(series[end - 1][key], expected, places=10)
        self.assertLess(commands.trend_slope(series), 0)

    def test_mutation_plan_reuses_scope_and_is_bounded(self):
        plan = commands.mutation_plan(self.repo, self.head, self.target, 10)
        self.assertEqual(plan['mutate'], ['**/Gate.cs'])
        self.assertEqual(plan['budget_minutes'], 10)
        command = plan['mutation_command']
        self.assertEqual(command[command.index('--config') + 1], commands.SCOPED_TARGETS[self.target])
        self.assertEqual(command[command.index('--budget-seconds') + 1], '600')
        self.assertIn('plan-only', plan['status'])
        with self.assertRaises(ValueError):
            commands.mutation_plan(self.repo, self.head, self.target, 31)
        with self.assertRaises(ValueError):
            commands.mutation_plan(self.repo, self.head, 'Application', 10)

    def mutation_fixture(self, statuses):
        return {'schemaVersion': '2', 'projectRoot': '/fixture/Core', 'files': {'/fixture/Core/Gate.cs': {
            'mutants': [{'id': str(i), 'status': status} for i, status in enumerate(statuses)],
        }}}

    def test_mutation_assertion_kills_are_not_infrastructure_failures(self):
        statuses = ['Killed', 'Survived', 'NoCoverage', 'Timeout', 'RuntimeError', 'CompileError', 'Ignored']
        data = self.mutation_fixture(statuses)
        counts = commands.mutation_counts(data)
        self.assertEqual(counts['assertion_kill_percent'], 50)
        self.assertAlmostEqual(counts['coverage_inclusive_kill_percent'], 100/3)
        self.assertEqual(counts['official_score_percent'], 50)
        self.assertEqual(len(counts['survivor_candidates']), 2)
        path = self.write('report.json', json.dumps(data))
        plan = commands.mutation_plan(self.repo, self.head, self.target, 10)
        receipt = {'schema_version': 1, 'tool_version': '4.16.0', 'head': self.head, 'target': self.target,
                   'config_sha256': plan['config_sha256'], 'project_dir': 'Core', 'base': None,
                   'exit_code': 0, 'mutants_created': len(statuses), 'initial_tests_found': 1,
                   'report_sha256': hashlib.sha256(path.read_bytes()).hexdigest(), 'tool_score_percent': 50}
        receipt_path = self.write('receipt.json', json.dumps(receipt))
        args = (self.repo, self.head, self.target, path, 'fixture artifact', 'fixture green baseline', 10, receipt_path)
        first = commands.record_mutation(*args)
        again = commands.record_mutation(*args)
        self.assertTrue(first['appended'])
        self.assertFalse(again['appended'])
        self.assertFalse(commands.ledger_path(self.repo, 'aspects').exists())
        path.write_text(json.dumps(data) + ' ')
        with self.assertRaisesRegex(ValueError, 'digest'):
            commands.record_mutation(*args)

    def test_pending_and_unknown_are_not_a_completed_score(self):
        for status in ('Pending', 'NewStatus'):
            self.assertIsNone(commands.mutation_counts(self.mutation_fixture(['Killed', status]))['assertion_kill_percent'])
        data = self.mutation_fixture(['Killed', 'Survived'])
        data['files']['/fixture/Core/Gate.cs']['mutants'][1]['id'] = '0'
        with self.assertRaisesRegex(ValueError, 'duplicate mutant'):
            commands.mutation_counts(data)
        with self.assertRaises(ValueError):
            commands.mutation_counts({'mutationScore': 100})


if __name__ == '__main__':
    unittest.main()
