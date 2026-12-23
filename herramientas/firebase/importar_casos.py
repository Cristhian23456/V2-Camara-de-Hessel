#!/usr/bin/env python3
"""Sube los diálogos y preguntas de los casos a Firestore (#44 · B21).

Lee los JSON de Assets/StreamingAssets/Respaldo/casoN.json (formato de B03 y B22) y los guarda en:
    casos/casoN                    datos del caso
    casos/casoN/dialogos/{id}      id = Fase-orden, p. ej. Inicial-007
    casos/casoN/preguntas/{id}     id = el preguntaId del JSON

Se puede ejecutar las veces que haga falta: cada diálogo tiene siempre el mismo id, así que se
reemplaza en vez de duplicarse, y lo que ya no está en el JSON se borra de Firestore.

Uso:
    python importar_casos.py --validar                  solo revisa los archivos, sin red
    python importar_casos.py --clave C:\\ruta\\clave.json  sube los casos 1 y 4
    python importar_casos.py --clave … --casos 1        sube solo el caso 1

Para subir hace falta:  pip install firebase-admin
"""
import argparse
import json
import re
import sys
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
RESPALDO = RAIZ / "Assets" / "StreamingAssets" / "Respaldo"
RECURSOS = RAIZ / "Assets" / "Audio"  # enlazados en CatalogoAudios (#70)
FASES = ("Inicial", "Desarrollo", "Final")
# Casos disponibles: los paquetes casoN.json que haya en la carpeta (E2 · #66)
CASOS = tuple(sorted(int(p.stem[4:]) for p in RESPALDO.glob("caso*.json") if p.stem[4:].isdigit())) or (1, 4)

# Posiciones (desde 0) donde DialogosManager dispara un evento: ahí no puede haber una pregunta,
# porque el evento no ocurriría.
EVENTOS = {
    1: {"Inicial": {6: "firma del consentimiento", 16: "punto de atención"},
        "Desarrollo": {1: "el paciente se sienta", 8: "aplicación del test"}},
    4: {"Inicial": {6: "firma del consentimiento", 27: "punto de atención"},
        "Desarrollo": {1: "el paciente se sienta", 8: "aplicación del test"}},
}
MAX_OPERACIONES = 500  # límite de Firestore por lote
NOMBRES_EVENTOS = {"consentimiento": "firma del consentimiento", "atencion": "punto de atención",
                   "pacienteSeSienta": "el paciente se sienta", "aplicarTest": "aplicación del test"}


def eventos_de(caso, datos):
    """Posiciones de los eventos: las del paquete (E2) o, si no las trae, las históricas de los casos 1 y 4."""
    ev = (datos.get("caso") or {}).get("eventos")
    if not isinstance(ev, dict):
        return EVENTOS.get(caso, {})
    return {f: {p: NOMBRES_EVENTOS.get(k, k) for k, p in (ev.get(f) or {}).items()
                if isinstance(p, int) and not isinstance(p, bool) and p >= 0} for f in FASES}


def convertir(caso, datos):
    """Devuelve (dialogos, preguntas, errores, avisos); los dos primeros son {id: documento}."""
    dialogos, preguntas, errores, avisos = {}, {}, [], []
    eventos = eventos_de(caso, datos)

    for fase in FASES:
        items = datos.get(fase)
        if not isinstance(items, list) or not items:
            errores.append(f"falta la fase '{fase}' o está vacía")
            continue

        ordenes = [d.get("orden") for d in items]
        if any(not isinstance(o, int) or isinstance(o, bool) for o in ordenes):
            errores.append(f"{fase}: hay diálogos sin 'orden' numérico")
            continue
        repetidos = sorted({o for o in ordenes if ordenes.count(o) > 1})
        if repetidos:
            errores.append(f"{fase}: 'orden' repetido: {repetidos}")
            continue
        items = sorted(items, key=lambda d: d["orden"])
        if [d["orden"] for d in items] != list(range(items[0]["orden"], items[0]["orden"] + len(items))):
            avisos.append(f"{fase}: hay saltos en 'orden'; puede faltar un diálogo")

        for pos, d in enumerate(items):
            lugar = f"{fase} orden {d['orden']}"
            personaje = (d.get("personaje") or "").strip()
            contenido = d.get("contenido") or ""
            tiene = bool(d.get("tienePregunta"))
            pid = (d.get("preguntaId") or "").strip() if tiene else ""

            if not personaje:
                errores.append(f"{lugar}: falta 'personaje'")
            if not contenido.strip() and not tiene:
                errores.append(f"{lugar}: falta 'contenido'")

            evento = eventos.get(fase, {}).get(pos)
            if evento and tiene:
                errores.append(f"{lugar}: es una pregunta, pero en esa posición el juego lanza '{evento}'")

            if tiene:
                if not pid or "/" in pid or pid in (".", ".."):
                    errores.append(f"{lugar}: 'preguntaId' vacío o no válido: '{pid}'")
                else:
                    doc = convertir_pregunta(d.get("pregunta"), f"{lugar} (pregunta {pid})", errores, avisos)
                    if doc is not None:
                        if pid in preguntas and preguntas[pid] != doc:
                            errores.append(f"{lugar}: la pregunta '{pid}' aparece dos veces con contenido distinto")
                        preguntas[pid] = doc

            dialogos[f"{fase}-{d['orden']:03d}"] = {
                "fase": fase,
                "orden": d["orden"],
                "personaje": personaje,
                "contenido": contenido,
                "tienePregunta": tiene,
                "preguntaId": pid,
                "esImportante": bool(d.get("esImportante")),
            }

        for pos, evento in eventos.get(fase, {}).items():
            if pos >= len(items):
                errores.append(f"{fase}: solo hay {len(items)} diálogos y no se llega a '{evento}' (posición {pos + 1})")

    return dialogos, preguntas, errores, avisos


def convertir_pregunta(p, lugar, errores, avisos):
    if not isinstance(p, dict) or not (p.get("pregunta") or "").strip():
        errores.append(f"{lugar}: falta el objeto 'pregunta' o su texto")
        return None
    respuestas = p.get("respuestas") or []
    if len(respuestas) < 2:
        errores.append(f"{lugar}: necesita al menos 2 respuestas")
    if not any(r.get("esCorrecta") for r in respuestas):
        errores.append(f"{lugar}: ninguna respuesta está marcada como correcta")
    if not isinstance(p.get("calificacion"), int) or p["calificacion"] <= 0:
        errores.append(f"{lugar}: 'calificacion' debe ser un entero mayor que 0")

    revisar_audio(p.get("srcAudio"), lugar, avisos)
    salida = []
    for r in respuestas:
        if not (r.get("respuesta") or "").strip():
            errores.append(f"{lugar}: hay una respuesta sin texto")
        revisar_audio(r.get("srcAudio"), lugar, avisos)
        salida.append({
            # Sin recortar espacios: DialogosManager compara algunas respuestas con su texto exacto.
            "respuesta": r.get("respuesta") or "",
            "esCorrecta": bool(r.get("esCorrecta")),
            "retroalimentacion": r.get("retroalimentacion") or "",
            "srcAudio": r.get("srcAudio") or "",
        })
    return {
        "pregunta": p["pregunta"],
        "calificacion": p.get("calificacion") or 0,
        "personajePregunta": p.get("personajePregunta") or "",
        "tieneDialogo": bool(p.get("tieneDialogo")),
        "srcAudio": p.get("srcAudio") or "",
        "respuestas": salida,
    }


def revisar_audio(src, lugar, avisos):
    """El juego busca el audio por su srcAudio en CatalogoAudios: el archivo tiene que estar en Assets/Audio."""
    if not src:
        return
    base = re.sub(r"\.(mp3|wav)", "", src)
    if not any((RECURSOS / f"{base}{ext}").is_file() for ext in (".mp3", ".wav", ".ogg")):
        avisos.append(f"{lugar}: no existe el audio '{src}' en Assets/Audio")


def subir(db, caso, dialogos, preguntas, paquete=None):
    """Escribe el caso y borra lo que sobra. En un solo lote: o se aplica todo o nada.

    paquete: bloque "caso" del paquete (E1). Se guarda como texto JSON en casos/casoN.paqueteJson
    y el juego lo lee tal cual (E2), sin convertir cada campo al formato de Firestore."""
    ref = db.collection("casos").document(f"caso{caso}")
    nuevos = {"dialogos": dialogos, "preguntas": preguntas}
    sobran = [doc.reference
              for nombre, docs in nuevos.items()
              for doc in ref.collection(nombre).stream()
              if doc.id not in docs]

    total = 1 + len(dialogos) + len(preguntas) + len(sobran)
    if total > MAX_OPERACIONES:
        raise SystemExit(f"El caso {caso} necesita {total} operaciones y el límite por lote es {MAX_OPERACIONES}.")

    lote = db.batch()
    datos_caso = {"numero": caso, "dialogos": len(dialogos), "preguntas": len(preguntas)}
    if paquete:
        datos_caso["paqueteJson"] = json.dumps(paquete, ensure_ascii=False)
    lote.set(ref, datos_caso)
    for nombre, docs in nuevos.items():
        for doc_id, doc in docs.items():
            lote.set(ref.collection(nombre).document(doc_id), doc)
    for r in sobran:
        lote.delete(r)
    lote.commit()
    return len(sobran)


def conectar(clave):
    try:
        import firebase_admin
        from firebase_admin import credentials, firestore
    except ImportError:
        raise SystemExit("Falta la librería: pip install firebase-admin")
    ruta = Path(clave).resolve()
    if not ruta.is_file():
        raise SystemExit(f"No existe la clave de servicio: {ruta}")
    if RAIZ in ruta.parents:
        raise SystemExit("La clave de servicio está dentro del repositorio. Muévela a otra carpeta para no subirla por error.")
    firebase_admin.initialize_app(credentials.Certificate(str(ruta)))
    return firestore.client()


def main(argv=None):
    ap = argparse.ArgumentParser(description="Sube los casos del simulador a Firestore.")
    ap.add_argument("--clave", help="JSON de la clave de servicio (guárdala fuera del repositorio)")
    ap.add_argument("--casos", type=int, nargs="+", default=list(CASOS), choices=CASOS)
    ap.add_argument("--carpeta", type=Path, default=RESPALDO, help="carpeta con los casoN.json")
    ap.add_argument("--validar", action="store_true", help="solo revisar los archivos")
    ap.add_argument("--permitir-prueba", action="store_true", help="subir aunque sean los datos de prueba")
    args = ap.parse_args(argv)
    if not args.validar and not args.clave:
        ap.error("indica --clave para subir o --validar para solo revisar")

    listos, hay_errores = [], False
    for caso in args.casos:
        ruta = args.carpeta / f"caso{caso}.json"
        try:
            datos = json.loads(ruta.read_text(encoding="utf-8-sig"))
        except (OSError, json.JSONDecodeError) as e:
            print(f"caso {caso}: no se pudo leer {ruta}: {e}")
            hay_errores = True
            continue

        dialogos, preguntas, errores, avisos = convertir(caso, datos)
        de_prueba = "DATOS DE PRUEBA" in str(datos.get("_nota", ""))
        if de_prueba:
            avisos.append("son los datos de prueba de B03, no el guion real")
            if not args.validar and not args.permitir_prueba:
                errores.append("no se suben datos de prueba sin --permitir-prueba")

        print(f"caso {caso}: {len(dialogos)} diálogos, {len(preguntas)} preguntas")
        for a in avisos:
            print(f"  aviso: {a}")
        for e in errores:
            print(f"  ERROR: {e}")
        hay_errores |= bool(errores)
        listos.append((caso, dialogos, preguntas, datos.get("caso")))

    if hay_errores:
        print("No se subió nada: corrige los errores y vuelve a ejecutar.")
        return 1
    if args.validar:
        print("Archivos correctos.")
        return 0

    db = conectar(args.clave)
    for caso, dialogos, preguntas, paquete in listos:
        borrados = subir(db, caso, dialogos, preguntas, paquete)
        print(f"caso {caso}: subido ({borrados} documentos viejos borrados)")
    return 0


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
