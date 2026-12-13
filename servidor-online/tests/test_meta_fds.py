"""A meta curta da caixinha (doacao.sprint): só as doações dentro do período contam."""
import os
import sys
import tempfile
import unittest
from unittest.mock import patch

os.environ["DATA_DIR"] = tempfile.mkdtemp(prefix="meta-teste-")
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import doacao  # noqa: E402
import relatorios  # noqa: E402


class MetaFdsTests(unittest.TestCase):
    def test_periodo(self):
        env = {"SPRINT_META": "100", "SPRINT_DESDE": "2026-12-12T00:00:00-03:00", "SPRINT_ATE": "2026-12-14T23:59:59-03:00"}
        desde, ate = doacao._when(env["SPRINT_DESDE"]), doacao._when(env["SPRINT_ATE"])
        with relatorios._db_lock:
            c = doacao._donations_db()
            for pid, valor, ts in (("a", 50, desde - 60), ("b", 30, desde + 60), ("c", 80, ate - 60), ("d", 99, ate + 60)):
                c.execute("INSERT INTO doacoes (pid, valor, ts) VALUES (?,?,?)", (pid, valor, ts))
            c.commit()
        with patch.dict(os.environ, env):
            s = doacao.sprint(now=desde + 3600)
            self.assertEqual((s["arrecadado"], s["doacoes"], s["batida"], s["encerrada"]), (110, 2, True, False))
            self.assertTrue(doacao.sprint(now=ate + 1)["encerrada"])
        with patch.dict(os.environ, {"SPRINT_META": "0"}):
            self.assertIsNone(doacao.sprint())
        # sem as variáveis: o total da caixinha (desde o começo) até segunda 23:59, o mesmo número do launcher
        limpo = {k: v for k, v in os.environ.items() if not k.startswith("SPRINT_")}
        with patch.dict(os.environ, limpo, clear=True):
            s = doacao.sprint(now=desde + 3600)
            self.assertEqual((s["meta"], s["arrecadado"], s["doacoes"]), (1500, 160, 3))  # o "d" é depois do fim
            self.assertLess(s["desde"], desde)


if __name__ == "__main__":
    unittest.main()
