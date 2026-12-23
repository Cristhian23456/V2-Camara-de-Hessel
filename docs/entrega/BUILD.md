# Build final y release `v1.0` (D5 · #74)

## Requisitos

- `main` con todos los PR fusionados y sin ramas pendientes.
- `Assets/Resources/Config/FirebaseConfig.json` del proyecto institucional en la PC que genera el build (Git lo ignora; sin él, el build entra en modo sin conexión y avisa en el registro).
- `Assets/StreamingAssets/Config/fuente_datos.json` con `"fuente": "firebase"` y los respaldos activos.
- Versión del juego: `ProjectSettings → Player → Version` = **1.0.0** (sale en la columna `version` de `intentos.csv`).

## Generar el build

1. Abrir el proyecto en Unity 6000.3.18f1, esperar a que compile y revisar que la consola tenga 0 errores.
2. **File → Build Profiles → Windows**, escenas `Iniciar sesion` y `SampleScene` (en ese orden).
3. **Build** en una carpeta fuera del repositorio, por ejemplo `…\V2\Build\CamaraGesell_v1.0\`, con el nombre **`CamaraHesel.exe`** (el que dicen los manuales).
4. Probar el build en una PC del laboratorio: login real, casos 1 y 4 completos y que la nota quede en `intentos.csv` (`%USERPROFILE%\AppData\LocalLow\DefaultCompany\Lab_psicologia\Intentos`) y en Firebase.
5. Comprimir la carpeta: `CamaraGesell_v1.0_Windows.zip`.

**Prueba del 23-dic-2026:** build de Windows desde `main` + #85 a #88 y la corrección de B15: 0 errores, 6 advertencias de scripts viejos (Standard Assets), unos 817 MB, en 71 s. Abre y llega al login sin excepciones en `Player.log`; el único aviso es la falta de `FirebaseConfig.json` en esa PC.

## Etiqueta y release

```bash
git checkout main && git pull
git tag -a v1.0 -m "Simulador Cámara de Gesell v1.0"
git push origin v1.0
gh release create v1.0 "C:\ruta\CamaraGesell_v1.0_Windows.zip" docs/manuales/Manual_de_Usuario.pdf --title "Cámara de Gesell v1.0" --notes-file docs/entrega/PRESENTACION.md
```

Si el zip pesa más de 2 GB (límite de GitHub por archivo), súbelo a la carpeta compartida del XRLab y pon el enlace en las notas de la release.

## Entrega al tutor

- Enlace a la release `v1.0` (build y manual de usuario en PDF).
- Enlace al repositorio y a los manuales: `docs/MANUAL_TUTOR_DOCENTE.md`, `docs/MANUAL_PROGRAMADOR.md`.
- Acta de la review final como comentario en #74.
