#!/usr/bin/env python3
"""Valida los paquetes de caso (E1 · #63).

Un paquete es Assets/StreamingAssets/Respaldo/casoN.json con:
  - "caso": lo que el juego hoy tiene escrito por caso en el código y en la escena
            (paciente, eventos por posición, ficha DSM, Beck, textos, rúbrica…)
  - "Inicial", "Desarrollo", "Final": los diálogos (mismo formato de B03, B21 y B22)

Esquema completo: docs/casos/PAQUETE_CASO.md

Uso:
    python herramientas/casos/validar_paquetes.py            valida los casos 1 y 4
    python herramientas/casos/validar_paquetes.py --casos 4  solo el caso 4

Sale con código 1 si hay errores. No necesita red ni paquetes extra.
"""
import argparse
import json
import re
import sys
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
RESPALDO = RAIZ / "Assets" / "StreamingAssets" / "Respaldo"
FASES = ("Inicial", "Desarrollo", "Final")
CRITERIOS_RUBRICA = {"preguntas_inicial", "preguntas_desarrollo", "preguntas_final",
                     "ficha_dsm", "inventario_beck", "categoria_beck", "otros"}

sys.path.insert(0, str(RAIZ / "herramientas" / "firebase"))
try:
    import importar_casos  # validación de los diálogos (B21)
except Exception:  # noqa: BLE001 - sin el importador se validan solo los datos del caso
    importar_casos = None


def validar(n):
    errores, avisos = [], []
    ruta = RESPALDO / f"caso{n}.json"
    if not ruta.exists():
        return [f"no existe {ruta.relative_to(RAIZ)}"], avisos
    try:
        datos = json.loads(ruta.read_text(encoding="utf-8"))
    except json.JSONDecodeError as e:
        return [f"JSON mal formado: {e}"], avisos

    c = datos.get("caso")
    if not isinstance(c, dict):
        return ["falta el bloque 'caso' (ver docs/casos/PAQUETE_CASO.md)"], avisos

    def req(ruta_campo, tipo):
        v = c
        for parte in ruta_campo.split("."):
            if not isinstance(v, dict) or parte not in v:
                errores.append(f"caso.{ruta_campo}: falta")
                return None
            v = v[parte]
        if tipo and not isinstance(v, tipo) or isinstance(v, bool) and tipo is int:
            errores.append(f"caso.{ruta_campo}: tipo incorrecto ({type(v).__name__})")
            return None
        return v

    if req("id", int) != n:
        errores.append(f"caso.id debe ser {n}")
    estado = req("estadoGuion", str)
    if estado not in ("real", "prueba"):
        errores.append("caso.estadoGuion debe ser 'real' o 'prueba'")
    elif estado == "prueba":
        avisos.append("el guion es de prueba: falta el guion real (B22)")
    for campo in ("titulo", "paciente.nombre", "paciente.ocupacion", "paciente.motivoConsulta",
                  "escena.terapeuta", "escena.paciente", "textos.introCaso", "textos.bienvenida",
                  "rubrica"):
        v = req(campo, str)
        if v is not None and not v.strip():
            errores.append(f"caso.{campo}: está vacío")
    req("paciente.edad", int)

    # --- Diálogos: se reutiliza la validación del importador de Firebase ---------------
    fases = {f: sorted(datos.get(f) or [], key=lambda d: d.get("orden", 0)) for f in FASES}
    if importar_casos is not None:
        _, _, e2, a2 = importar_casos.convertir(n, datos)
        errores += e2
        avisos += [a for a in a2 if "audio" not in a.lower()]
    textos = [d.get("contenido", "") for f in FASES for d in fases[f]]
    preguntas = {d.get("preguntaId"): d.get("pregunta") for f in FASES for d in fases[f] if d.get("tienePregunta")}

    # --- Eventos por posición -------------------------------------------------------
    ev = req("eventos", dict) or {}
    for fase in FASES:
        for nombre, pos in (ev.get(fase) or {}).items():
            if not isinstance(pos, int) or pos < 0:
                errores.append(f"eventos.{fase}.{nombre}: debe ser un entero ≥ 0")
            elif pos >= len(fases[fase]):
                errores.append(f"eventos.{fase}.{nombre}: posición {pos}, pero la fase tiene {len(fases[fase])} diálogos")
            elif fases[fase][pos].get("tienePregunta"):
                errores.append(f"eventos.{fase}.{nombre}: en la posición {pos} hay una pregunta y el evento no ocurriría")
    if importar_casos is not None:
        esperados = importar_casos.EVENTOS.get(n, {})
        for fase, posiciones in esperados.items():
            propias = set((ev.get(fase) or {}).values())
            if propias != set(posiciones):
                errores.append(f"eventos.{fase}: {sorted(propias)} no coincide con lo que usa el juego {sorted(posiciones)}")

    sent = ev.get("sentarseTrasPregunta")
    if isinstance(sent, dict) and estado == "real":
        p = preguntas.get(sent.get("preguntaId"))
        if p is None:
            errores.append(f"eventos.sentarseTrasPregunta: no hay pregunta '{sent.get('preguntaId')}'")
        elif sent.get("respuesta") not in [r.get("respuesta") for r in p.get("respuestas", [])]:
            errores.append("eventos.sentarseTrasPregunta: la respuesta no existe en la pregunta (ojo con espacios)")
    llanto = ev.get("llanto")
    if isinstance(llanto, dict) and estado == "real":
        if llanto.get("textoQueLoInicia") not in textos:
            errores.append("eventos.llanto.textoQueLoInicia: no aparece exacto en ningún diálogo")
        p = preguntas.get(llanto.get("preguntaId"))
        if p is None:
            errores.append(f"eventos.llanto: no hay pregunta '{llanto.get('preguntaId')}'")
        elif llanto.get("respuestaQueLoDetiene") not in [r.get("respuesta") for r in p.get("respuestas", [])]:
            errores.append("eventos.llanto.respuestaQueLoDetiene: no existe en la pregunta (ojo con el espacio final)")

    # --- Ficha DSM -----------------------------------------------------------------
    resp = req("fichaDSM.respuestas", list)
    retro = req("fichaDSM.retroalimentacion", list)
    total = req("fichaDSM.criteriosCorrectos", int)
    if resp is not None:
        if len(resp) != 9 or not all(isinstance(x, bool) for x in resp):
            errores.append("fichaDSM.respuestas: deben ser 9 valores true/false (criterios A1–A9)")
        elif total is not None and sum(resp) != total:
            avisos.append(f"fichaDSM: criteriosCorrectos = {total}, pero hay {sum(resp)} marcados en 'respuestas' "
                          "(el juego compara el número que escribe el estudiante con criteriosCorrectos)")
    if retro is not None and (len(retro) != 9 or not all(isinstance(x, str) and x.strip() for x in retro)):
        errores.append("fichaDSM.retroalimentacion: deben ser 9 textos")

    # --- Beck ----------------------------------------------------------------------
    puntaje = req("beck.puntajeCorrecto", int)
    cat = req("beck.categoriaCorrecta", int)
    cats = (c.get("comun") or {}).get("categoriasBeck") or []
    if puntaje is not None and not 0 <= puntaje <= 63:
        errores.append("beck.puntajeCorrecto debe estar entre 0 y 63")
    if puntaje is not None and cat is not None and cats:
        if not 0 <= cat < len(cats):
            errores.append("beck.categoriaCorrecta fuera de rango")
        elif not cats[cat]["desde"] <= puntaje <= cats[cat]["hasta"]:
            errores.append(f"beck: {puntaje} puntos no corresponde a la categoría {cats[cat]['categoria']}")

    # --- Rúbrica (B11) -------------------------------------------------------------
    rub = c.get("rubrica")
    if isinstance(rub, str):
        ruta_rub = RAIZ / "Assets" / rub
        if not ruta_rub.exists():
            errores.append(f"rubrica: no existe Assets/{rub}")
        else:
            ids = set(re.findall(r"^\s*- id: (\S+)", ruta_rub.read_text(encoding="utf-8"), re.M))
            if not ids:
                errores.append("rubrica: no tiene criterios")
            for i in ids - CRITERIOS_RUBRICA:
                errores.append(f"rubrica: criterio desconocido '{i}'")

    return errores, avisos


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--casos", type=int, nargs="+",
                    default=list(importar_casos.CASOS) if importar_casos is not None else [1, 4])
    args = ap.parse_args()
    if importar_casos is None:
        print("aviso: no se encontró herramientas/firebase/importar_casos.py; los diálogos no se validan")

    total = 0
    for n in args.casos:
        errores, avisos = validar(n)
        print(f"caso {n}: {'OK' if not errores else f'{len(errores)} error(es)'}")
        for e in errores:
            print(f"  error: {e}")
        for a in avisos:
            print(f"  aviso: {a}")
        total += len(errores)
    print("Paquetes correctos." if total == 0 else f"Hay {total} error(es).")
    sys.exit(1 if total else 0)


if __name__ == "__main__":
    main()
