# -*- coding: utf-8 -*-
"""Проверка контракта локальной книги и раздачи игры."""

from __future__ import annotations

import json
import os
import sys
import tempfile
import threading
import unittest
import urllib.error
import urllib.request
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))


class ServerTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls._tmp = tempfile.TemporaryDirectory()
        os.environ["SPELLHAND_DATA"] = cls._tmp.name
        import importlib
        import server.serve as serve

        importlib.reload(serve)
        cls.serve = serve
        cls.httpd = serve.make_server("127.0.0.1", 0)
        cls.port = cls.httpd.server_address[1]
        cls.thread = threading.Thread(target=cls.httpd.serve_forever, daemon=True)
        cls.thread.start()

    @classmethod
    def tearDownClass(cls):
        cls.httpd.shutdown()
        cls._tmp.cleanup()

    def url(self, path: str) -> str:
        return f"http://127.0.0.1:{self.port}{path}"

    def test_health_and_index(self):
        with urllib.request.urlopen(self.url("/api/health"), timeout=3) as response:
            payload = json.loads(response.read().decode("utf-8"))
        self.assertTrue(payload["ok"])
        self.assertEqual(payload["stream"], "emg-2ch")
        with urllib.request.urlopen(self.url("/"), timeout=3) as response:
            html = response.read().decode("utf-8")
        self.assertIn("Две Искры", html)
        self.assertIn("Эмулятор протеза", html)

    def test_result_roundtrip_and_name_filter(self):
        body = json.dumps(
            {
                "id": "spark-test-1",
                "name": "<script>Искра</script>",
                "rating": 1100,
                "isolation": 0.91,
                "medianRt": 420,
            }
        ).encode("utf-8")
        request = urllib.request.Request(
            self.url("/api/result"),
            data=body,
            headers={"Content-Type": "application/json"},
        )
        with urllib.request.urlopen(request, timeout=3) as response:
            saved = json.loads(response.read().decode("utf-8"))
        self.assertEqual(saved["player"]["name"], "scriptИскраscript")
        with urllib.request.urlopen(self.url("/api/board"), timeout=3) as response:
            board = json.loads(response.read().decode("utf-8"))
        self.assertEqual(board["players"][0]["id"], "spark-test-1")

    def test_rejects_bad_result(self):
        body = json.dumps({"id": "bad id", "rating": 1, "isolation": 0, "medianRt": 0}).encode("utf-8")
        request = urllib.request.Request(self.url("/api/result"), data=body)
        with self.assertRaises(urllib.error.HTTPError) as caught:
            urllib.request.urlopen(request, timeout=3)
        self.assertEqual(caught.exception.code, 400)

    def test_feedback(self):
        body = json.dumps(
            {"id": "spark-test-1", "items": [{"level": 1, "load": "ok", "passed": True}, {"load": "nope"}]}
        ).encode("utf-8")
        request = urllib.request.Request(
            self.url("/api/feedback"),
            data=body,
            headers={"Content-Type": "application/json"},
        )
        with urllib.request.urlopen(request, timeout=3) as response:
            saved = json.loads(response.read().decode("utf-8"))
        self.assertEqual(saved["stored"], 1)
        with urllib.request.urlopen(self.url("/api/feedback"), timeout=3) as response:
            payload = json.loads(response.read().decode("utf-8"))
        self.assertEqual(payload["items"][0]["load"], "ok")


if __name__ == "__main__":
    unittest.main()
