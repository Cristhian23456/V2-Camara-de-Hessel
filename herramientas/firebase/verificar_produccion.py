#!/usr/bin/env python3
"""Comprueba el proyecto de Firebase de producción (B23 · #62).

Revisa, sin cambiar nada:
  1. Reglas: con una sesión anónima (como el juego) se pueden leer los casos, pero no listar los
     intentos ni crear uno inválido.
  2. Casos: lo que hay en Firestore es igual a los paquetes casoN.json del repositorio.
  3. Intentos: muestra los últimos guardados (sin cédula), para la prueba de punta a punta.

Uso:
    python verificar_produccion.py --config Assets/Resources/Config/FirebaseConfig.json
    python verificar_produccion.py --config … --clave C:\\ruta\\clave.json   (añade 2 y 3)

--config es el mismo FirebaseConfig.json del juego (projectId y apiKey). --clave es la clave de
servicio del importador: guárdala fuera del repositorio. Para 2 y 3: pip install firebase-admin
"""
import argparse
import inspect
import json
import sys
import urllib.error
import urllib.request
from pathlib import Path

import importar_casos as imp

SIGNUP = "https://identitytoolkit.googleapis.com/v1/accounts:signUp?key="
FIRESTORE = "https://firestore.googleapis.com/v1/projects/{}/databases/(default)/documents/"


def pedir(url, datos=None, token=None):
    """Devuelve (código HTTP, cuerpo JSON). No lanza excepción por errores HTTP."""
    cuerpo = json.dumps(datos).encode() if datos is not None else None
    req = urllib.request.Request(url, data=cuerpo, method="POST" if datos is not None else "GET")
    req.add_header("Content-Type", "application/json")
    if token:
        req.add_header("Authorization", "Bearer " + token)
    try:
        with urllib.request.urlopen(req, timeout=20) as r:
            return r.status, json.loads(r.read() or b"{}")
    except urllib.error.HTTPError as e:
        try:
            return e.code, json.loads(e.read() or b"{}")
        except ValueError:
            return e.code, {}


def revisar_reglas(config, casos):
    fallos = []
    codigo, r = pedir(SIGNUP + config["apiKey"], {"returnSecureToken": True})
    if codigo != 200:
        return [f"no se pudo abrir una sesión anónima ({codigo}): ¿está activado Authentication → Anónimo?"]
    token, uid = r["idToken"], r["localId"]
    base = FIRESTORE.format(config["projectId"])
    print("  sesión anónima: OK")

    for caso in casos:
        codigo, _ = pedir(base + f"casos/caso{caso}/dialogos?pageSize=1", token=token)
        print(f"  leer casos/caso{caso}/dialogos: {codigo}")
        if codigo != 200:
            fallos.append(f"el juego no puede leer el caso {caso} ({codigo})")

    codigo, _ = pedir(base + "intentos?pageSize=1", token=token)
    print(f"  listar intentos (debe fallar): {codigo}")
    if codigo == 200:
        fallos.append("las reglas dejan listar los intentos: tienen datos de los estudiantes")

    invalido = {"fields": {"uid": {"stringValue": uid}, "usuario": {"stringValue": ""}}}
    codigo, _ = pedir(base + "intentos?documentId=verificacion-b23", invalido, token)
    print(f"  crear un intento inválido (debe fallar): {codigo}")
    if codigo == 200:
        fallos.append("las reglas aceptan un intento inválido: vuelve a publicar firestore.rules")
    return fallos


def revisar_casos(db, casos):
    fallos = []
    for caso in casos:
        datos = json.loads((imp.RESPALDO / f"caso{caso}.json").read_text(encoding="utf-8-sig"))
        dialogos, preguntas, _, _ = imp.convertir(caso, datos)
        ref = db.collection("casos").document(f"caso{caso}")
        remotos = {n: {d.id: d.to_dict() for d in ref.collection(n).stream()} for n in ("dialogos", "preguntas")}
        doc = ref.get()
        distintos = [f"{n}/{i}" for n, locales in (("dialogos", dialogos), ("preguntas", preguntas))
                     for i in set(locales) | set(remotos[n]) if locales.get(i) != remotos[n].get(i)]
        paquete = (doc.to_dict() or {}).get("paqueteJson") if doc.exists else None
        # El paquete (paqueteJson) solo existe desde E2 (#66): se revisa si el importador ya lo sube.
        con_paquete = "paquete" in inspect.signature(imp.subir).parameters
        paquete_igual = not con_paquete or (paquete is not None and json.loads(paquete) == datos.get("caso"))
        estado = "igual" if not distintos and paquete_igual else "DISTINTO"
        print(f"  caso {caso}: {len(remotos['dialogos'])} diálogos, {len(remotos['preguntas'])} preguntas · {estado}")
        if not doc.exists:
            fallos.append(f"el caso {caso} no está subido: ejecuta importar_casos.py")
        elif distintos:
            fallos.append(f"el caso {caso} difiere del repositorio en {len(distintos)} documentos (p. ej. {sorted(distintos)[0]}): vuelve a importarlo")
        elif not paquete_igual:
            fallos.append(f"al caso {caso} le falta el paquete (paqueteJson) o está desactualizado: vuelve a importarlo")
    return fallos


def mostrar_intentos(db, cuantos):
    from firebase_admin import firestore
    docs = list(db.collection("intentos").order_by("fechaFin", direction=firestore.Query.DESCENDING).limit(cuantos).stream())
    print(f"  últimos {len(docs)} intentos:")
    for d in docs:
        x = d.to_dict()
        print(f"    {x['fechaFin']:%Y-%m-%d %H:%M}  caso {x['caso']}  {x['modo']:<12} nota {x['nota']:.2f}  {x['usuario']}")
    return [] if docs else ["no hay intentos guardados todavía: juega un caso con fuente_datos = firebase"]


def main(argv=None):
    ap = argparse.ArgumentParser(description="Comprueba el Firebase de producción (B23).")
    ap.add_argument("--config", type=Path, required=True, help="FirebaseConfig.json del juego (projectId y apiKey)")
    ap.add_argument("--clave", help="clave de servicio, para comparar los casos y ver los intentos")
    ap.add_argument("--casos", type=int, nargs="+", default=list(imp.CASOS))
    ap.add_argument("--intentos", type=int, default=5, help="cuántos intentos recientes mostrar")
    args = ap.parse_args(argv)

    config = json.loads(args.config.read_text(encoding="utf-8-sig"))
    if not config.get("projectId") or not config.get("apiKey"):
        raise SystemExit(f"{args.config} no tiene projectId y apiKey")
    print(f"Proyecto: {config['projectId']}")

    print("1. Reglas")
    fallos = revisar_reglas(config, args.casos)
    if args.clave:
        db = imp.conectar(args.clave)
        print("2. Casos")
        fallos += revisar_casos(db, args.casos)
        print("3. Intentos")
        fallos += mostrar_intentos(db, args.intentos)
    else:
        print("(sin --clave: no se comparan los casos ni se muestran los intentos)")

    print()
    for f in fallos:
        print("FALTA: " + f)
    print("Todo correcto." if not fallos else f"{len(fallos)} punto(s) pendiente(s).")
    return 1 if fallos else 0


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
