import copy
from email.message import Message
from io import StringIO
import json
import subprocess
import unittest
from unittest.mock import Mock, patch

import fnd115_storage_version_preflight as preflight


SUBSCRIPTION = "01234567-89ab-4def-8123-456789abcdef"
ACCOUNT = f"/subscriptions/{SUBSCRIPTION}/resourceGroups/staging-preflight/providers/Microsoft.Storage/storageAccounts/disposablefixture"
TAG = '"V123"'
TOKEN = "fixture-token"


class StorageVersionTests(unittest.TestCase):
    def setUp(self):
        self.arm = {"id": ACCOUNT, "properties": {"allowBlobPublicAccess": False}}
        self.graph = {"count": 1, "totalRecords": 1, "resultTruncated": "false",
                      "data": [{"id": ACCOUNT.lower(), "etag": TAG, "properties": {"allowBlobPublicAccess": False}}]}
        self.before = (self.arm, [TAG])
        self.after = copy.deepcopy(self.before)
        self.token = Mock(return_value=TOKEN)

    def call(self, clock=lambda: 0):
        self.request = Mock(side_effect=[self.before, (self.graph, []), self.after])
        return preflight.probe(ACCOUNT, self.request, self.token, clock)

    def assert_abstains(self, code, source=None):
        with self.assertRaises(preflight.Abstain) as err:
            self.call()
        self.assertEqual((code, source), (err.exception.reason, err.exception.source))

    def test_exact_stable_agreement_is_a_candidate_only(self):
        self.assertEqual(self.call(), {"result": "candidate-match", "allowBlobPublicAccess": False, "receiptEmitted": False})
        self.token.assert_called_once_with(SUBSCRIPTION)
        calls = [call.args for call in self.request.call_args_list]
        self.assertEqual([args[0] for args in calls], ["GET", "POST", "GET"])
        self.assertEqual(calls[0][1], calls[2][1])
        self.assertTrue(calls[0][1].startswith(ACCOUNT + "?api-version="))
        self.assertEqual(calls[1][1], preflight.GRAPH_PATH)
        self.assertEqual(calls[1][3]["subscriptions"], [SUBSCRIPTION])
        self.assertIn(f"where id =~ '{ACCOUNT}'", calls[1][3]["query"])
        self.assertEqual(calls[1][3]["options"]["allowPartialScopes"], False)
        self.assertEqual(calls[1][3]["options"]["$top"], 2)
        self.assertTrue(all(args[2] == TOKEN for args in calls))

    def test_explicit_true_is_read_not_a_mutation(self):
        self.arm["properties"]["allowBlobPublicAccess"] = True
        self.after[0]["properties"]["allowBlobPublicAccess"] = True
        self.graph["data"][0]["properties"]["allowBlobPublicAccess"] = True
        self.assertIs(self.call()["allowBlobPublicAccess"], True)

    def test_document_etag_is_independently_observed_when_no_http_etag(self):
        self.arm["etag"] = TAG
        self.after[0]["etag"] = TAG
        self.before = (self.arm, [])
        self.after = (self.after[0], [])
        self.assertEqual(self.call()["result"], "candidate-match")

    def test_matching_values_with_no_graph_etag_do_not_prove_comparability(self):
        self.graph["data"][0].pop("etag")
        self.assert_abstains("strong-etag-unavailable", "resource-graph")

    def test_missing_arm_etag_is_not_inferred(self):
        self.before = (self.arm, [])
        self.assert_abstains("strong-etag-unavailable", "arm-before")

    def test_weak_malformed_and_unquoted_graph_etags_are_rejected(self):
        for tag in ('W/"V123"', "V123", '""', '"a b"', True):
            with self.subTest(tag=tag):
                self.graph["data"][0]["etag"] = tag
                self.assert_abstains("strong-etag-unavailable", "resource-graph")

    def test_conflicting_arm_body_and_response_tags_are_rejected(self):
        self.arm["etag"] = '"different"'
        self.assert_abstains("ambiguous-arm-etag", "arm-before")

    def test_duplicate_arm_response_headers_are_rejected(self):
        self.before = (self.arm, [TAG, TAG])
        self.assert_abstains("ambiguous-arm-etag", "arm-before")

    def test_current_arm_version_with_stale_graph_is_not_a_comparison(self):
        self.graph["data"][0]["etag"] = '"v123"'
        self.assert_abstains("etag-mismatch")

    def test_concurrent_arm_change_invalidates_comparison(self):
        self.after = (self.after[0], ['"V124"'])
        self.assert_abstains("arm-changed-during-read")

    def test_arm_changed_value_at_same_tag_invalidates_comparison(self):
        self.after[0]["properties"]["allowBlobPublicAccess"] = True
        self.assert_abstains("arm-changed-during-read")

    def test_disagreeing_values_at_same_candidate_tag_emit_no_receipt(self):
        self.graph["data"][0]["properties"]["allowBlobPublicAccess"] = True
        self.assert_abstains("same-etag-value-disagreement")

    def test_missing_and_string_value_never_default_to_false(self):
        self.arm["properties"].pop("allowBlobPublicAccess")
        self.assert_abstains("explicit-property-unavailable", "arm-before")
        self.arm["properties"]["allowBlobPublicAccess"] = False
        self.graph["data"][0]["properties"]["allowBlobPublicAccess"] = "false"
        self.assert_abstains("explicit-property-unavailable", "resource-graph")

    def test_wrong_account_is_rejected_by_both_sources(self):
        self.graph["data"][0]["id"] = ACCOUNT + "b"
        self.assert_abstains("resource-id-mismatch", "resource-graph")
        self.graph["data"][0]["id"] = ACCOUNT
        self.arm["id"] = ACCOUNT + "/blobServices/default"
        self.assert_abstains("resource-id-mismatch", "arm-before")

    def test_graph_missing_duplicate_and_paged_results_are_rejected(self):
        for updates, reason in (
            ({"data": []}, "graph-not-exactly-one-row"),
            ({"data": self.graph["data"] * 2}, "graph-not-exactly-one-row"),
            ({"totalRecords": 2}, "graph-not-exactly-one-row"),
            ({"count": True}, "graph-not-exactly-one-row"),
            ({"resultTruncated": "true"}, "graph-incomplete"),
            ({"resultTruncated": 0}, "graph-incomplete"),
            ({"$skipToken": "next-page"}, "graph-incomplete"),
        ):
            with self.subTest(updates=updates):
                with self.assertRaisesRegex(preflight.Abstain, reason):
                    preflight.read_graph({**self.graph, **updates}, ACCOUNT)

    def test_observations_outside_collection_window_are_rejected(self):
        with self.assertRaisesRegex(preflight.Abstain, "collection-window-exceeded"):
            self.call(clock=iter([0, 1, 31]).__next__)
        self.assertEqual(self.request.call_count, 2)

    def test_invalid_account_never_requests_credentials(self):
        for coordinate in ("https://management.azure.com" + ACCOUNT, ACCOUNT + "/listKeys", ACCOUNT + "'",
                           ACCOUNT + "?api-version=other", ACCOUNT.replace("staging-preflight", "staging%2Fpreflight")):
            with self.subTest(coordinate=coordinate):
                with self.assertRaisesRegex(preflight.Abstain, "invalid-storage-account-id"):
                    preflight.probe(coordinate, token_provider=self.token)
        self.token.assert_not_called()

    def test_permission_error_is_attributed_to_the_source(self):
        request = Mock(side_effect=[self.before, preflight.Abstain("http-403")])
        with self.assertRaises(preflight.Abstain) as err:
            preflight.probe(ACCOUNT, request, self.token)
        self.assertEqual(("http-403", "resource-graph"), (err.exception.reason, err.exception.source))

    @patch("sys.stdout", new_callable=StringIO)
    def test_cli_abstention_output_is_redacted(self, stdout):
        with patch.object(preflight, "probe", side_effect=preflight.Abstain("etag-mismatch", "resource-graph")):
            code = preflight.main(["--disposable-account-id", ACCOUNT])
        self.assertEqual(code, 2)
        self.assertEqual(json.loads(stdout.getvalue()),
                         {"reason": "etag-mismatch", "receiptEmitted": False, "result": "abstain", "source": "resource-graph"})
        for secret in (ACCOUNT, TAG, TOKEN):
            self.assertNotIn(secret, stdout.getvalue())


class ReadOnlyTransportTests(unittest.TestCase):
    def test_azure_cli_token_is_captured_and_used_without_printing(self):
        with patch.object(preflight.subprocess, "run", return_value=Mock(stdout=TOKEN + "\n")) as run:
            self.assertEqual(preflight.access_token(SUBSCRIPTION), TOKEN)
        args = run.call_args.args[0]
        self.assertEqual(args[:3], ["az", "account", "get-access-token"])
        self.assertIn(SUBSCRIPTION, args)
        self.assertTrue(run.call_args.kwargs["capture_output"])

    def test_azure_cli_failure_does_not_leak_command_output(self):
        with patch.object(preflight.subprocess, "run", side_effect=subprocess.CalledProcessError(1, ["az"], stderr=TOKEN)):
            with self.assertRaisesRegex(preflight.Abstain, "^azure-reader-session-unavailable$"):
                preflight.access_token(SUBSCRIPTION)

    @patch.object(preflight.http.client, "HTTPSConnection")
    def test_redirect_is_not_followed(self, connect):
        response = connect.return_value.getresponse.return_value.__enter__.return_value
        response.status = 302
        response.headers = Message()
        response.headers["Location"] = "https://example.test"
        with self.assertRaisesRegex(preflight.Abstain, "^http-302$"):
            preflight.request_json("GET", "/test", TOKEN)
        connect.assert_called_once_with(preflight.HOST, timeout=8)
        connect.return_value.request.assert_called_once()
        response.read.assert_not_called()
        connect.return_value.close.assert_called_once()

    @patch.object(preflight.http.client, "HTTPSConnection")
    def test_duplicate_json_keys_and_excess_response_length_are_rejected(self, connect):
        response = connect.return_value.getresponse.return_value.__enter__.return_value
        response.status = 200
        response.headers = Message()
        for raw, reason in ((b'{"etag":1,"etag":2}', "invalid-provider-response"),
                            (b"x" * (preflight.MAX_BYTES + 1), "response-too-large")):
            with self.subTest(reason=reason):
                response.read.return_value = raw
                with self.assertRaisesRegex(preflight.Abstain, reason):
                    preflight.request_json("GET", "/test", TOKEN)
                response.read.assert_called_with(preflight.MAX_BYTES + 1)


if __name__ == "__main__":
    unittest.main()
