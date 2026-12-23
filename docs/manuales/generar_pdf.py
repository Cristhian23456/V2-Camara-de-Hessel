#!/usr/bin/env python3
"""Genera los PDF de los manuales a partir de su HTML (D1 · #71).

Uso (desde la raíz del repositorio o desde esta carpeta):
    python docs/manuales/generar_pdf.py              los dos manuales
    python docs/manuales/generar_pdf.py usuario      solo uno (usuario | programador)
    python docs/manuales/generar_pdf.py --png        además, una imagen por página para revisar

Imprime con Microsoft Edge (o Chrome) sin ventana. Se imprime dos veces: la primera para saber
en qué página quedó cada capítulo y la segunda con esos números ya escritos en el índice.
Para los números de página hace falta: pip install pymupdf
"""
import argparse
import os
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

AQUI = Path(__file__).resolve().parent
MANUALES = {
    "usuario": ("manual-usuario.html", "Manual_de_Usuario.pdf"),
    "programador": ("manual-programador.html", "Manual_del_Programador.pdf"),
}
NAVEGADORES = [
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files\Google\Chrome\Application\chrome.exe",
    "msedge", "google-chrome", "chromium", "chrome",
]


def navegador():
    for n in NAVEGADORES:
        if os.path.isfile(n) or shutil.which(n):
            return n
    raise SystemExit("No se encontró Microsoft Edge ni Chrome.")


def imprimir(html: Path, pdf: Path):
    with tempfile.TemporaryDirectory() as perfil:
        subprocess.run([navegador(), "--headless=new", "--disable-gpu", "--no-pdf-header-footer",
                        "--no-first-run", f"--user-data-dir={perfil}", f"--print-to-pdf={pdf}",
                        html.as_uri()], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=180)
    if not pdf.exists():
        raise SystemExit(f"El navegador no generó {pdf.name}")


def paginas_del_indice(pdf: Path):
    """{id del capítulo: número de página}, leído de los enlaces del índice."""
    import pymupdf as fitz
    doc = fitz.open(pdf)
    destinos = {}
    for pagina in doc:
        for enlace in pagina.get_links():
            if enlace.get("kind") in (fitz.LINK_GOTO, fitz.LINK_NAMED) and enlace.get("page", -1) >= 0:
                texto = pagina.get_textbox(enlace["from"]).strip()
                destinos.setdefault(texto, enlace["page"] + 1)
    doc.close()
    return destinos


def generar(nombre, png):
    fuente, salida = MANUALES[nombre]
    html = AQUI / fuente
    pdf = AQUI / salida
    if not html.exists():
        print(f"{fuente}: no existe, se omite")
        return
    original = html.read_text(encoding="utf-8")
    temporal = AQUI / ("_" + fuente)
    try:
        temporal.write_text(original, encoding="utf-8")
        imprimir(temporal, pdf)
        try:
            destinos = paginas_del_indice(pdf)
        except ImportError:
            destinos = {}
            print("  aviso: sin pymupdf el índice queda sin números de página")
        if destinos:
            def poner(m):
                titulo = re.sub(r"<[^>]+>", "", m.group(2)).strip()
                n = destinos.get(titulo)
                return m.group(0) if n is None else f'{m.group(1)}{m.group(2)}</a><span class="pag">{n}</span>'
            con_numeros = re.sub(r'(<a href="#[^"]+">)(.*?)</a><span class="pag"></span>', poner, original)
            temporal.write_text(con_numeros, encoding="utf-8")
            imprimir(temporal, pdf)
    finally:
        temporal.unlink(missing_ok=True)

    import pymupdf as fitz
    doc = fitz.open(pdf)
    print(f"{salida}: {doc.page_count} páginas")
    if png:
        carpeta = AQUI / "_paginas" / nombre
        carpeta.mkdir(parents=True, exist_ok=True)
        for viejo in carpeta.glob("*.png"):
            viejo.unlink()
        for i, p in enumerate(doc):
            p.get_pixmap(dpi=70).save(carpeta / f"{i + 1:02d}.png")
        print(f"  imágenes en {carpeta}")
    doc.close()


def main():
    ap = argparse.ArgumentParser(description="Genera los PDF de los manuales.")
    ap.add_argument("manual", nargs="?", choices=list(MANUALES), help="solo este manual")
    ap.add_argument("--png", action="store_true", help="guardar una imagen por página en _paginas/")
    args = ap.parse_args()
    for nombre in ([args.manual] if args.manual else MANUALES):
        generar(nombre, args.png)


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    main()
