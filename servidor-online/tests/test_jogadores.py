"""Ranking de jogadores (jogadores.py): horas por PC, só aparece quem escolheu, o código do PC nunca sai."""
import json
import os
import sys
import tempfile
import time
import unittest

os.environ["DATA_DIR"] = tempfile.mkdtemp(prefix="jogadores-teste-")
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import relatorios  # noqa: E402
import jogadores  # noqa: E402

A, B, C = "a" * 32, "b" * 32, "c" * 32


def partida(pc, port, minutes, result="ok", dias_atras=0):
    relatorios.add_session({"pc": pc, "port": port, "minutes": minutes, "result": result})
    if dias_atras:
        with relatorios._db_lock:
            c = relatorios.db()
            c.execute("UPDATE sessions SET ts = ? WHERE rowid = (SELECT MAX(rowid) FROM sessions)", (time.time() - dias_atras * 86400,))
            c.commit()


class JogadoresTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        partida(A, "vodka", 120)
        partida(A, "larp", 30, "caiu")
        partida(A, "vodka", 60, "nao_abriu")       # não abriu: não conta
        partida(B, "larp", 5000)                    # passa de 12 h: conta 12 h
        partida(C, "donnie", 600, dias_atras=20)    # fora dos 7 dias

    def test_nome_limpo(self):
        self.assertEqual(jogadores.clean_name("  Rafa  <o~ melhor>  "), "Rafa o melhor")
        self.assertEqual(jogadores.clean_name("entra discord.gg/x"), "")
        self.assertEqual(jogadores.clean_name("a"), "")
        self.assertEqual(len(jogadores.clean_name("x" * 50)), jogadores.MAX_NAME)

    def test_fluxo(self):
        # ninguém escolheu aparecer: o top vem vazio, mas a pessoa vê as horas e a posição dela entre todos
        b = jogadores.board(7, A)
        self.assertEqual(b["top"], [])
        self.assertEqual(b["eu"]["horas"], 2.5)
        self.assertEqual(b["eu"]["posicao_geral"], 2)
        self.assertEqual(b["eu"]["port_nome"], "VODKA")
        self.assertEqual(b["jogadores"], 2)

        self.assertEqual(jogadores.save_name("d" * 32, "Fantasma", True)[0], 404)  # sem partida nenhuma
        self.assertEqual(jogadores.save_name("xyz", "Rafa", True)[0], 400)
        self.assertEqual(jogadores.save_name(A, "a", True)[0], 400)
        self.assertEqual(jogadores.save_name(A, "Rafa", True)[0], 200)
        self.assertEqual(jogadores.save_name(B, "Maratonista", True)[0], 200)

        b = jogadores.board(7, A)
        self.assertEqual([(t["apelido"], t["horas"], t["eu"]) for t in b["top"]], [("Maratonista", 12.0, False), ("Rafa", 2.5, True)])
        self.assertEqual(b["eu"]["posicao"], 2)
        self.assertNotIn(A, json.dumps(b))
        self.assertNotIn(relatorios.pc_hash(A), json.dumps(b))

        # 30 dias: o C entra na conta (sem nome), na frente do Rafa
        self.assertEqual(jogadores.board(30, A)["eu"]["posicao_geral"], 3)

        # esconder guarda o apelido; a moderação tira do ranking
        jogadores.save_name(A, "", False)
        b = jogadores.board(7, A)
        self.assertEqual([t["apelido"] for t in b["top"]], ["Maratonista"])
        self.assertEqual((b["eu"]["apelido"], b["eu"]["mostrar"]), ("Rafa", False))
        # o painel: horas e posição de cada apelido, do que mais jogou, sem o código do PC
        adm = jogadores.admin_list(7)
        self.assertEqual([(r["apelido"], r["horas"], r["posicao_geral"], r["posicao"]) for r in adm["jogadores"]],
                         [("Maratonista", 12.0, 1, 1), ("Rafa", 2.5, 2, None)])
        self.assertEqual((adm["com_partidas"], adm["com_apelido"], adm["aparecendo"]), (2, 2, 1))
        self.assertEqual(adm["jogadores"][0]["port_nome"], "larp")
        self.assertNotIn(relatorios.pc_hash(A), json.dumps(adm))
        self.assertEqual(jogadores.admin_list(99)["dias"], 30)
        mid = adm["jogadores"][0]["id"]
        self.assertEqual(jogadores.admin_hide(mid, True)[0], 200)
        self.assertEqual(jogadores.board(7)["top"], [])
        self.assertEqual(jogadores.admin_list(7)["aparecendo"], 0)


if __name__ == "__main__":
    unittest.main()
