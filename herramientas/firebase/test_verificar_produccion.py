"""Pruebas sin red de verificar_produccion.py (B23 · #62)."""
import io
import json
import unittest
from contextlib import redirect_stdout

import importar_casos as imp
import verificar_produccion as ver

CONFIG = {"projectId": "demo", "apiKey": "k"}


class Doc:
    def __init__(self, id, datos): self.id, self._d, self.exists = id, datos, datos is not None
    def to_dict(self): return self._d


class Ref:
    def __init__(self, db, ruta): self.db, self.ruta = db, ruta
    def collection(self, n): return Ref(self.db, f"{self.ruta}/{n}")
    def document(self, i): return Ref(self.db, f"{self.ruta}/{i}")
    def get(self): return Doc(self.ruta, self.db.docs.get(self.ruta))
    def stream(self):
        pre = self.ruta + "/"
        return [Doc(k[len(pre):], v) for k, v in self.db.docs.items() if k.startswith(pre) and "/" not in k[len(pre):]]


class BaseFalsa:
    def __init__(self): self.docs = {}
    def collection(self, n): return Ref(self, n)


def subir_caso(db, caso):
    datos = json.loads((imp.RESPALDO / f"caso{caso}.json").read_text(encoding="utf-8-sig"))
    d, p, _, _ = imp.convertir(caso, datos)
    db.docs[f"casos/caso{caso}"] = {"numero": caso}
    if "paquete" in ver.inspect.signature(imp.subir).parameters:
        db.docs[f"casos/caso{caso}"]["paqueteJson"] = json.dumps(datos["caso"], ensure_ascii=False)
    for n, docs in (("dialogos", d), ("preguntas", p)):
        for i, x in docs.items():
            db.docs[f"casos/caso{caso}/{n}/{i}"] = x


def silencio(f, *a):
    with redirect_stdout(io.StringIO()):
        return f(*a)


class Reglas(unittest.TestCase):
    def con_respuestas(self, listar, crear):
        def pedir(url, datos=None, token=None):
            if "signUp" in url: return 200, {"idToken": "t", "localId": "u"}
            if "intentos" in url: return (crear if datos else listar), {}
            return 200, {}
        ver.pedir, original = pedir, ver.pedir
        try: return silencio(ver.revisar_reglas, CONFIG, [4])
        finally: ver.pedir = original

    def test_reglas_correctas(self):
        self.assertEqual(self.con_respuestas(403, 403), [])

    def test_detecta_intentos_abiertos(self):
        self.assertEqual(len(self.con_respuestas(200, 200)), 2)


class Casos(unittest.TestCase):
    def test_caso_igual(self):
        db = BaseFalsa(); subir_caso(db, 4)
        self.assertEqual(silencio(ver.revisar_casos, db, [4]), [])

    def test_caso_sin_subir(self):
        self.assertIn("no está subido", silencio(ver.revisar_casos, BaseFalsa(), [4])[0])

    def test_caso_con_diferencias(self):
        db = BaseFalsa(); subir_caso(db, 4)
        db.docs["casos/caso4/dialogos/Inicial-001"]["contenido"] = "otro"
        self.assertIn("difiere", silencio(ver.revisar_casos, db, [4])[0])


if __name__ == "__main__":
    unittest.main()
