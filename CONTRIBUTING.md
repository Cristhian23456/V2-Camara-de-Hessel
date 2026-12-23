# Cómo contribuir al simulador Cámara de Gesell

Reglas de trabajo del equipo. Valen para quien continúe el proyecto en el XRLab de la UTPL.

## 1. Antes de empezar

- Unity **6000.3.18f1** exacto. Si Unity Hub ofrece "actualizar el proyecto", cancela.
- `git lfs install` una vez por PC, y `git lfs pull` después de clonar.
- Configura UnityYAMLMerge (Windows):
  `powershell -ExecutionPolicy Bypass -File herramientas/git/configurar-unityyamlmerge.ps1`
- Pide al equipo `Assets/Resources/Config/FirebaseConfig.json` y `WebServiceConfig.json`. **Nunca se suben.**
- Cada tarea empieza con un **issue** en GitHub (título con su código, criterios de aceptación y sprint).

## 2. Ramas

| Prefijo | Uso | Ejemplo |
| --- | --- | --- |
| `feature/` | Algo nuevo | `feature/B13-narrador-3d` |
| `fix/` | Corrección | `fix/beck-caso4` |
| `docs/` | Solo documentación | `docs/D1-manuales` |
| `release/` | Preparar una versión | `release/v1.1` |

- Siempre desde `main` actualizado: `git checkout main && git pull && git checkout -b feature/…`.
- **Nadie hace push directo a `main`.**
- Una rama por issue. Si una rama depende de otra, dilo en el PR ("va después de #NN").

## 3. Commits

- En español, en imperativo o en presente, con el tipo y el issue:
  `feat(B19): volver a intentar el mismo caso` · `fix(#59): cada pregunta cuenta una vez en la nota` · `docs(D2): manual de usuario`.
- Tipos: `feat`, `fix`, `docs`, `refactor`, `chore`, `test`.
- El cuerpo explica **qué** cambió y **por qué** (qué fallaba antes), no cómo se escribió el código.
- Un commit = un cambio con sentido. No mezclar escenas, código y documentación sin relación.
- Sin líneas de coautoría automáticas (`Co-Authored-By`) ni firmas de herramientas.
- Cada `.cs` nuevo se sube con su `.meta` en el mismo commit; si Unity genera un `.meta` nuevo, súbelo también.

## 4. Pull Requests

- Título: `B13 (#57): narrador 3D de medio cuerpo`.
- Cuerpo: qué hace, cómo probarlo en Unity y captura o video si cambia algo visible.
- `Closes #N` solo si se cumplen **todos** los criterios del issue; si no, `Refs #N` y lo que falta.
- **Lo revisa el otro integrante** antes de fusionar. Quien revisa abre el proyecto, juega el flujo y revisa la consola.
- Fusionar con **"Create a merge commit"**. No usar "Squash" si otras ramas salen de esta.
- Si hay conflicto en una escena: `git merge origin/main` en tu rama y `git mergetool --tool=unityyamlmerge`; si cada lado agregó un objeto, se conservan los dos (por ejemplo, en `SceneRoots`).

## 5. Lista de revisión antes del PR

- [ ] Unity abre y compila con **0 errores** en la consola.
- [ ] Se probó en **Play** el flujo que cambió (modo normal y, si aplica, modo desarrollador).
- [ ] Si se tocaron casos: `python herramientas/casos/validar_paquetes.py` pasa.
- [ ] Si se tocaron rúbricas: **Tools ▸ Datos ▸ Probar rúbricas**.
- [ ] Binarios nuevos en LFS (`git lfs ls-files` los muestra).
- [ ] Sin secretos ni archivos personales (`.vs/`, `Library/`, `Logs/`, `UserSettings/`).
- [ ] La documentación afectada está al día (manuales, `docs/casos`, `docs/qa`).

## 6. Escenas y prefabs

- `SampleScene.unity` es una sola escena grande: **avisa en el grupo antes de editarla** y cierra Unity o cambia de rama solo después de guardar.
- Prefiere cambios en prefabs o en scripts antes que en la escena.
- No apliques ni reviertas overrides de prefabs sin revisar qué cambian. Por ejemplo, el ítem 12 del Beck del caso 1 se corrige con un override de la escena sobre `panelBeck`.
- Si Unity deja cambios automáticos que no hiciste (fuentes TMP, `RenderVideo.renderTexture`, `packages-lock.json`), no los subas: `git restore` o `git stash`.

## 7. Datos clínicos

- Los diálogos, preguntas, respuestas correctas, retroalimentaciones y puntajes **los valida Psicología**. No se inventan; lo que falte se marca como pendiente en `docs/casos/`.
- Un caso nuevo se crea con el editor (`herramientas/editor-casos/`) o como paquete `casoN.json` (esquema en `docs/casos/PAQUETE_CASO.md`). Luego se valida y, para producción, se sube a Firestore (`importar_casos.py` o "Guardar en Firebase").
- Si cambia un número que el estudiante ve (puntaje de Beck, criterios DSM), actualiza en el mismo PR: el paquete, las retroalimentaciones que lo mencionan, la rúbrica y la documentación del caso.
- Los audios van en `Assets/Audio` y se registran en `CatalogoAudios.asset`; el paquete los nombra con `srcAudio`.

## 8. Secretos y datos de estudiantes

- Archivos ignorados que nunca se suben: `FirebaseConfig.json`, `WebServiceConfig.json`, `*firebase-adminsdk*.json`.
- Si un secreto llega a un commit, avisa enseguida: hay que cambiarlo. Borrarlo del último commit no basta, porque queda en el historial.
- Los intentos de los estudiantes (nombre, correo, notas) son datos personales: no se suben al repositorio ni se comparten fuera del equipo docente.

## 9. Versiones y entrega

- Versión en `ProjectSettings → Player → Version` (MAJOR.MINOR.PATCH). Sale en la columna `version` de `intentos.csv`.
- Para publicar: sigue `docs/entrega/BUILD.md` (build de Windows, etiqueta `vX.Y` y release en GitHub con el build y el manual de usuario).
