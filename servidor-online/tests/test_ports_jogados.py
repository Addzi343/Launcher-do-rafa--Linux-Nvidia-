"""Mais jogados por port (relatorios.played): PCs e horas dos últimos dias, só os totais de cada port."""
import os
import sys
import tempfile
import time
import unittest

os.environ["DATA_DIR"] = tempfile.mkdtemp(prefix="jogados-teste-")
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import relatorios  # noqa: E402

A, B, C = "a" * 32, "b" * 32, "c" * 32


def partida(pc, port, minutes, result="ok", dias_atras=0):
    relatorios.add_session({"pc": pc, "port": port, "minutes": minutes, "result": result})
    if dias_atras:
        with relatorios._db_lock:
            c = relatorios.db()
            c.execute("UPDATE sessions SET ts = ? WHERE rowid = (SELECT MAX(rowid) FROM sessions)", (time.time() - dias_atras * 86400,))
            c.commit()


class PortsJogadosTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        partida(A, "vodka", 120)
        partida(B, "vodka", 60, "caiu")
        partida(A, "larp", 5000)                 # passa de 12 h: conta 12 h
        partida(C, "larp", 30, "nao_abriu")      # não abriu: não conta
        partida(C, "donnie", 600, dias_atras=20)  # só nos 30 dias
        partida(B, "clancy", 1)                  # menos de 3 min: nenhum PC, fica de fora

    def test_sete_dias(self):
        r = relatorios._played(7)
        self.assertEqual(r["vodka"], {"pcs": 2, "horas": 3.0})
        self.assertEqual(r["larp"], {"pcs": 1, "horas": 12.0})
        self.assertNotIn("donnie", r)
        self.assertNotIn("clancy", r)

    def test_trinta_dias(self):
        self.assertEqual(relatorios._played(30)["donnie"], {"pcs": 1, "horas": 10.0})

    def test_nada_de_cada_pc(self):
        out = relatorios.played(7)
        self.assertEqual(out["dias"], 7)
        self.assertNotIn(A, str(out))
        self.assertEqual(relatorios.played(99)["dias"], 7)


if __name__ == "__main__":
    unittest.main()
