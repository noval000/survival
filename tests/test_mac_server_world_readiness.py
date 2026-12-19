import importlib.util
import json
import unittest
from pathlib import Path
from unittest.mock import patch


ROOT = Path(__file__).resolve().parents[1]
MODULE_PATH = ROOT / "tools" / "mac-island39-server" / "wait_for_world.py"
SPEC = importlib.util.spec_from_file_location("island39_wait_for_world", MODULE_PATH)
wait_for_world_module = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(wait_for_world_module)


def complete_bundle():
    return {
        "world_id": "Island 39",
        "snapshots": {
            "buildings": {"revision": 1, "payload": {"version": 2, "pieces": []}},
            "stations": {
                "revision": 1,
                "payload": {
                    "stations": [],
                    **{flag: False for flag in wait_for_world_module.STATION_CAPABILITY_FLAGS},
                },
            },
            "resources": {"revision": 1, "payload": {"scene": "Island 39", "nodes": []}},
            "drops": {"revision": 1, "payload": {"scene": "Island 39", "drops": []}},
        },
    }


class Response:
    status = 200

    def __init__(self, body):
        self.body = body

    def __enter__(self):
        return self

    def __exit__(self, *_args):
        return False

    def read(self, limit):
        return self.body[:limit]


class MacServerWorldReadinessTests(unittest.TestCase):
    def test_bundle_requires_exact_world_four_positive_revision_snapshots(self):
        self.assertTrue(wait_for_world_module.is_complete_bundle(complete_bundle()))

        for mutate in (
            lambda value: value.update(world_id="Other World"),
            lambda value: value["snapshots"].pop("drops"),
            lambda value: value["snapshots"]["stations"].update(revision=0),
            lambda value: value["snapshots"]["resources"].update(payload={}),
            lambda value: value["snapshots"]["buildings"].update(payload={"version": 1, "pieces": []}),
            lambda value: value["snapshots"]["drops"].update(
                payload={"scene": "Other World", "drops": []}),
            lambda value: value["snapshots"]["stations"]["payload"].update(boxPut1=1),
        ):
            candidate = complete_bundle()
            mutate(candidate)
            self.assertFalse(wait_for_world_module.is_complete_bundle(candidate))

    def test_fetch_uses_authenticated_https_bundle_endpoint_and_ca(self):
        response_body = json.dumps(complete_bundle()).encode("utf-8")
        captured = {}

        def opener(request, context, timeout):
            captured["url"] = request.full_url
            captured["key"] = request.get_header("X-game-server-key")
            captured["context"] = context
            captured["timeout"] = timeout
            return Response(response_body)

        context = object()
        with patch.object(wait_for_world_module.ssl, "create_default_context", return_value=context) as make_context:
            self.assertTrue(wait_for_world_module.fetch_world_bundle(
                "https://island39.local:8010/persistence/", "s" * 40, "/public/root-ca.pem", opener))

        make_context.assert_called_once_with(cafile="/public/root-ca.pem")
        self.assertEqual(captured["url"],
                         "https://island39.local:8010/persistence/internal/v2/world/Island%2039")
        self.assertEqual(captured["key"], "s" * 40)
        self.assertIs(captured["context"], context)
        self.assertEqual(captured["timeout"], 5)

    def test_default_fetch_opener_refuses_redirects_for_server_secret_request(self):
        response_body = json.dumps(complete_bundle()).encode("utf-8")
        response = Response(response_body)

        class Opener:
            def open(self, request, timeout):
                self.request = request
                self.timeout = timeout
                return response

        opener = Opener()
        context = object()
        with patch.object(wait_for_world_module.ssl, "create_default_context", return_value=context), \
                patch.object(wait_for_world_module, "build_opener", return_value=opener) as make_opener:
            self.assertTrue(wait_for_world_module.fetch_world_bundle(
                "https://island39.local/persistence", "s" * 40, "/ca.pem"))

        handlers = make_opener.call_args.args
        self.assertIsInstance(handlers[0], wait_for_world_module.RejectRedirects)
        self.assertIsInstance(handlers[1], wait_for_world_module.HTTPSHandler)
        self.assertIs(handlers[1]._context, context)
        self.assertEqual(opener.timeout, 5)
        self.assertEqual(opener.request.get_header("X-game-server-key"), "s" * 40)
        handler = handlers[0]
        self.assertIsNone(handler.redirect_request(
            opener.request, response, 302, "Found", {}, "https://other.example.test/steal"))

    def test_wait_retries_incomplete_world_then_accepts_ready_bundle(self):
        now = [0.0]
        results = iter((False, True))

        def fetch(*_args):
            return next(results)

        def sleep(seconds):
            now[0] += seconds

        self.assertTrue(wait_for_world_module.wait_for_world(
            "https://island39.local/persistence", "s" * 40, "/ca.pem", 10,
            fetch=fetch, monotonic=lambda: now[0], sleep=sleep))
        self.assertEqual(now[0], 5)

    def test_wait_times_out_without_reporting_world_ready(self):
        now = [0.0]

        def sleep(seconds):
            now[0] += seconds

        self.assertFalse(wait_for_world_module.wait_for_world(
            "https://island39.local/persistence", "s" * 40, "/ca.pem", 10,
            fetch=lambda *_args: False, monotonic=lambda: now[0], sleep=sleep))
        self.assertEqual(now[0], 10)

    def test_request_rejects_non_https_or_short_secret(self):
        with self.assertRaises(ValueError):
            wait_for_world_module.build_request("http://island39.local/persistence", "s" * 40)
        with self.assertRaises(ValueError):
            wait_for_world_module.build_request("https://island39.local/persistence", "short")


if __name__ == "__main__":
    unittest.main()
