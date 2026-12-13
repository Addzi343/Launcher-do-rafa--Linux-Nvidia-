"""Quantos do launcher estão em cada servidor do sixm: o "server" do /ping vira só a conta, por certificado."""
import os
import sys
import tempfile
import unittest

os.environ.setdefault("DATA_DIR", tempfile.mkdtemp(prefix="servidores-teste-"))
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import online  # noqa: E402

FP1, FP2 = "a" * 64, "b" * 64


class ServidoresLauncherTests(unittest.TestCase):
    def setUp(self):
        with online.lock:
            online.seen.clear()

    def ping(self, uid, data):
        with online.lock:
            return online.Handler.ping(None, uid, data, "127.0.0.1")

    def test_conta_por_servidor(self):
        self.ping("1" * 32, {"port": "donniealpha", "playing": True, "server": FP1})
        self.ping("2" * 32, {"port": "larp", "playing": True, "server": FP1})
        self.ping("3" * 32, {"port": "larp", "playing": True, "server": FP2})
        self.ping("4" * 32, {"port": "larp", "playing": False, "server": FP2})    # jogo fechado: não conta
        self.ping("5" * 32, {"port": "larp", "playing": True, "server": "nao-hex"})  # inválido: ignorado
        self.ping("6" * 32, {"port": "larp", "playing": True})                      # launcher antigo
        with online.lock:
            c = online.counts()
        self.assertEqual(c["servers"], {FP1: 2, FP2: 1})
        self.assertEqual(c["playing"], 5)

    def test_trocar_de_servidor_manda_a_conta_nova(self):
        self.ping("1" * 32, {"port": "larp", "playing": True, "server": FP1})
        before = online.version[0]
        self.ping("1" * 32, {"port": "larp", "playing": True, "server": FP2})
        self.assertGreater(online.version[0], before)
        with online.lock:
            self.assertEqual(online.counts()["servers"], {FP2: 1})

    def test_tupla_antiga_nao_quebra(self):
        with online.lock:
            online.seen["7" * 32] = (0, "nvidia", True, "127.0.0.1")
            self.assertEqual(online.counts()["servers"], {})


if __name__ == "__main__":
    unittest.main()
