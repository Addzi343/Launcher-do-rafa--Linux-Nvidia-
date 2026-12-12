"""A chave que agrupa os erros iguais (_error_key) e o driver da placa (_driver_of):  python -m unittest discover -s tests"""

import os
import sys
import tempfile
import unittest

os.environ.setdefault("DATA_DIR", tempfile.mkdtemp(prefix="chave-teste-"))
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import relatorios  # noqa: E402


class ChaveDoErro(unittest.TestCase):
    def test_pasta_do_not_beside(self):
        a = relatorios._error_key(r"Error: 12 of the game's archives are not beside E:\Games\GTA VI\Launcher do Rafa\sixmoon: anim.rpf; appdata0.rpf")
        b = relatorios._error_key(r"Error: 12 of the game's archives are not beside D:\Jogos\GTA 6: anim.rpf; appdata0.rpf")
        self.assertEqual(a, b)
        self.assertIn("not beside <pasta>: anim.rpf", a)

    def test_pasta_no_fim_da_linha(self):
        a = relatorios._error_key(r"3 of the game's archives are not beside C:\Users\%USERPROFILE%\Downloads\larp-v1.3.0-windows-FULL")
        b = relatorios._error_key("3 of the game's archives are not beside %USERPROFILE%/Desktop/GTA VI")
        self.assertEqual(a, b)
        self.assertTrue(a.endswith("not beside <pasta>"))

    def test_pasta_do_preparing(self):
        a = relatorios._error_key(r"Error: failed preparing E:\GTA VI\larp-image-b99f876b74d4a77f.dll: Access is denied. (os error 5)")
        b = relatorios._error_key(r'Error: failed preparing "F:\Jogos\Outro Lugar\larp-image-b99f876b74d4a77f.dll": Access is denied. (os error 5)')
        self.assertEqual(a, b)
        self.assertIn("preparing <pasta>: Access is denied", a)

    def test_o_resto_fica(self):
        # sem um caminho depois, nada muda; o ponto do código (+0x...) continua
        self.assertEqual(relatorios._error_key("preparing shaders 40%"), "preparing shaders 40%")
        self.assertIn("+0x1ce6e13", relatorios._error_key("unhandled exception 0x80000003 at larp-image.dll+0x1ce6e13"))
        self.assertNotEqual(relatorios._error_key(r"not beside E:\GTA: anim.rpf"), relatorios._error_key(r"not beside E:\GTA: data.rpf"))


class DriverDaPlaca(unittest.TestCase):
    def test_dedicada_depois_da_integrada(self):
        self.assertEqual(relatorios._driver_of("Intel(R) UHD Graphics 630 31.0.101.2125 | NVIDIA GeForce RTX 3060 Laptop GPU 32.0.15.6094"), "560.94")
        self.assertEqual(relatorios._driver_of("AMD Radeon(TM) Graphics 31.0.12027.9001 | AMD Radeon RX 6600 31.0.24027.1012"), "31.0.24027.1012")

    def test_so_uma_placa(self):
        self.assertEqual(relatorios._driver_of("NVIDIA GeForce RTX 4070 32.0.15.6094"), "560.94")
        self.assertEqual(relatorios._driver_of("Intel(R) HD Graphics 620 26.20.100.7262"), "26.20.100.7262")
        self.assertEqual(relatorios._driver_of("Intel(R) Arc(TM) A770 Graphics 32.0.101.6078 | Intel(R) UHD Graphics 770 31.0.101.4502"), "32.0.101.6078")
        self.assertEqual(relatorios._driver_of(""), "")
        self.assertEqual(relatorios._driver_of("NVIDIA GeForce RTX 4070"), "")


if __name__ == "__main__":
    unittest.main()
