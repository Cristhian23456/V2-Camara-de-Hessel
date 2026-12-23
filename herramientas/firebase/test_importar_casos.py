"""Pruebas del importador, sin red:  python -m unittest test_importar_casos"""
import copy
import json
import unittest

import importar_casos as imp


class Ref:
    def __init__(self, db, ruta):
        self.db, self.ruta = db, ruta
        self.id = ruta.rsplit("/", 1)[-1]
        self.reference = self

    def collection(self, nombre):
        return Coleccion(self.db, f"{self.ruta}/{nombre}")


class Coleccion:
    def __init__(self, db, ruta):
        self.db, self.ruta = db, ruta

    def document(self, doc_id):
        return Ref(self.db, f"{self.ruta}/{doc_id}")

    def stream(self):
        largo = self.ruta.count("/") + 1
        return [Ref(self.db, r) for r in self.db.docs if r.startswith(self.ruta + "/") and r.count("/") == largo]


class Lote:
    def __init__(self, db):
        self.db, self.ops = db, []

    def set(self, ref, doc):
        self.ops.append((ref.ruta, doc))

    def delete(self, ref):
        self.ops.append((ref.ruta, None))

    def commit(self):
        for ruta, doc in self.ops:
            if doc is None:
                del self.db.docs[ruta]
            else:
                self.db.docs[ruta] = doc


class BaseFalsa:
    def __init__(self):
        self.docs = {}

    def collection(self, nombre):
        return Coleccion(self, nombre)

    def batch(self):
        return Lote(self)


def leer(caso):
    return json.loads((imp.RESPALDO / f"caso{caso}.json").read_text(encoding="utf-8"))


class Importador(unittest.TestCase):
    def test_los_casos_del_repositorio_son_validos(self):
        for caso in imp.CASOS:
            _, _, errores, _ = imp.convertir(caso, leer(caso))
            self.assertEqual(errores, [], f"caso {caso}")

    def test_subir_dos_veces_no_duplica(self):
        db = BaseFalsa()
        dialogos, preguntas, _, _ = imp.convertir(1, leer(1))
        imp.subir(db, 1, dialogos, preguntas)
        primera = copy.deepcopy(db.docs)
        self.assertEqual(imp.subir(db, 1, dialogos, preguntas), 0)
        self.assertEqual(db.docs, primera)
        self.assertEqual(len(primera), 1 + len(dialogos) + len(preguntas))

    def test_borra_lo_que_ya_no_esta_sin_tocar_el_otro_caso(self):
        db = BaseFalsa()
        for caso in imp.CASOS:
            d, p, _, _ = imp.convertir(caso, leer(caso))
            imp.subir(db, caso, d, p)
        caso4 = {r for r in db.docs if r.startswith("casos/caso4")}
        datos = leer(1)
        quitado = datos["Final"].pop()
        d, p, _, _ = imp.convertir(1, datos)
        self.assertEqual(imp.subir(db, 1, d, p), 1)
        self.assertNotIn(f"casos/caso1/dialogos/Final-{quitado['orden']:03d}", db.docs)
        self.assertEqual({r for r in db.docs if r.startswith("casos/caso4")}, caso4)

    def test_detecta_errores(self):
        def con(cambio):
            datos = leer(1)
            cambio(datos)
            return " | ".join(imp.convertir(1, datos)[2])

        def pregunta(datos):
            return next(d for d in datos["Inicial"] if d["tienePregunta"])

        self.assertIn("repetido", con(lambda d: d["Final"][1].update(orden=d["Final"][0]["orden"])))
        self.assertIn("falta la fase", con(lambda d: d.pop("Desarrollo")))
        self.assertIn("ninguna respuesta", con(lambda d: [r.update(esCorrecta=False) for r in pregunta(d)["pregunta"]["respuestas"]]))
        self.assertIn("preguntaId", con(lambda d: pregunta(d).update(preguntaId="a/b")))
        self.assertIn("firma del consentimiento", con(lambda d: d["Inicial"][6].update(
            tienePregunta=True, preguntaId="x", pregunta=pregunta(d)["pregunta"])))
        self.assertIn("no se llega", con(lambda d: d.update(Inicial=d["Inicial"][:10])))

    def test_sube_el_bloque_caso_como_texto(self):
        db = BaseFalsa()
        datos = leer(4)
        d, p, _, _ = imp.convertir(4, datos)
        imp.subir(db, 4, d, p, datos["caso"])
        self.assertEqual(json.loads(db.docs["casos/caso4"]["paqueteJson"]), datos["caso"])

    def test_conserva_los_espacios_de_las_respuestas(self):
        _, preguntas, _, _ = imp.convertir(4, leer(4))
        textos = [r["respuesta"] for p in preguntas.values() for r in p["respuestas"]]
        self.assertIn("Dar contención emocional a la paciente ", textos)


if __name__ == "__main__":
    unittest.main()
