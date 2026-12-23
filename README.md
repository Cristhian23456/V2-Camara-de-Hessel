# Cámara de Gesell — Simulador clínico de la UTPL

Simulador en **Unity 6** en el que estudiantes de Psicología de la **Universidad Técnica Particular de Loja (UTPL)** practican una entrevista clínica dentro de una Cámara de Gesell virtual. Desarrollado en el **XRLab de la UTPL**.

El estudiante inicia sesión con su cuenta institucional, recorre el laboratorio de Psicología y, desde la Cámara de Gesell, conduce la entrevista de un paciente virtual en **tres sesiones**:

1. **Entrevista inicial:** encuadre, consentimiento informado con firma, preguntas con retroalimentación y audio, y la **ficha de criterios DSM-5-TR**.
2. **Aplicación de reactivos:** el paciente responde el **Inventario de Depresión de Beck (BDI-II)** y el estudiante lo califica.
3. **Devolución:** categoría de depresión y **diagnóstico presuntivo**.

Al terminar ve su **nota sobre 10** con un desglose por criterio, y el intento queda guardado para el docente (en `intentos.csv` en la PC y, si hay conexión, en Firebase).

| Dato | Valor |
| --- | --- |
| Motor | Unity **6000.3.18f1** (Built-in Render Pipeline) |
| Plataforma | Windows 64 bits (PC del laboratorio) |
| Versión | 1.0.0 (`ProjectSettings → Player → Version`) |
| Casos clínicos | **Caso 4 — Paola** (completo) y **Caso 1 — Juan** (preguntas y fichas reales; diálogos de prueba) |
| Datos clínicos | Firebase Firestore, con la API antigua y una copia local como respaldo |
| Control de versiones | Git + **Git LFS** (modelos, texturas, audio, video e imágenes) |

---

## Contenido

- [Inicio rápido](#inicio-rápido)
- [Dónde está cada cosa](#dónde-está-cada-cosa)
- [Documentación](#documentación)
- [Cómo funciona por dentro](#cómo-funciona-por-dentro)
- [Herramientas](#herramientas)
- [Reglas del proyecto](#reglas-del-proyecto)
- [Para quien continúe el proyecto](#para-quien-continúe-el-proyecto)
- [Equipo](#equipo)

---

## Inicio rápido

```bash
git lfs install                 # una sola vez por PC
git clone https://github.com/Cristhian23456/V2-Camara-de-Hessel.git
cd V2-Camara-de-Hessel
git lfs pull
```

1. Abrir la carpeta con **Unity Hub** usando exactamente **6000.3.18f1** (otra versión reimporta todo y deja cambios en cientos de archivos).
2. Pedir al equipo los archivos que Git **no** sube y copiarlos en `Assets/Resources/Config/`:
   - `FirebaseConfig.json`: proyecto de Firebase (plantilla en `Assets/Scripts/core/Firebase/FirebaseConfig.example.json`).
   - `WebServiceConfig.json`: login institucional.

   Sin ellos el juego funciona igual en **modo sin conexión** (datos locales), avisa una vez en la consola y guarda los intentos en disco.
3. Configurar la fusión de escenas (una vez, Windows):
   ```powershell
   powershell -ExecutionPolicy Bypass -File herramientas/git/configurar-unityyamlmerge.ps1
   ```
4. Pulsar **Play**: siempre arranca en la escena de login.
   Para probar sin cuenta institucional: **Tools ▸ Desarrollo ▸ Modo desarrollador (saltar login, datos locales)**.

**Controles:** WASD moverse · mouse mirar · **Shift** correr · **E** interactuar (puertas, iniciar la simulación) · **Espacio** saltar el recorrido · clic en las respuestas.

---

## Dónde está cada cosa

```
V2-Camara-de-Hessel/
├── Assets/
│   ├── Scenes/                 Iniciar sesion.unity (login) → SampleScene.unity (laboratorio y simulación)
│   ├── Scripts/
│   │   ├── legacy/             Flujo clínico: ApiManager, DialogosManager, FichaDiagnostico,
│   │   │                       BeckInventory, FinalizarCaso, Calificacion, LoadData…
│   │   ├── core/Data/          Paquete de caso (Casos/), intentos (Intentos/), rúbricas
│   │   ├── core/Firebase/      Cliente REST de Firestore, FuenteDatos, FirebaseConfig
│   │   ├── core/Utilities/     SesionSimulacion (reintentar / finalizar), ModoDesarrollo
│   │   ├── Escenario/          Pilar, consentimiento con firma, narrador 3D, pasos, público, avisos
│   │   ├── Interaccion/        Tecla E: puertas, letreros flotantes
│   │   ├── Camara/             Cámara del jugador (Cinemachine)
│   │   └── UI/                 PantallaResultado
│   ├── LoginLab/               Login institucional (campus3d). No modificar sin coordinarlo
│   ├── Audio/                  Voces de preguntas y retroalimentaciones + CatalogoAudios.asset
│   ├── Resources/              Rubricas/ (RubricaCaso1, RubricaCaso4) y Config/ (archivos privados)
│   ├── StreamingAssets/
│   │   ├── Respaldo/           caso1.json, caso4.json (paquetes de caso) y caso5.json (solo pruebas)
│   │   └── Config/             fuente_datos.json (Firebase / API / local)
│   ├── Prefabs/                panelBeck y demás UI de la simulación
│   ├── Models/ Materials/ Animations/ Video/   Arte (en Git LFS)
│   └── Editor/                 Menús de Tools ▸ … (desarrollo, datos, escenario, limpieza)
├── docs/                       Toda la documentación (ver abajo)
├── herramientas/
│   ├── editor-casos/           Editor web de casos para el docente (index.html)
│   ├── casos/                  validar_paquetes.py: valida los paquetes casoN.json
│   ├── firebase/               importar_casos.py, verificar_produccion.py, firestore.rules
│   └── git/                    configurar-unityyamlmerge.ps1
├── ProjectSettings/  Packages/ Configuración de Unity (sí se versionan)
└── README.md                   Este archivo
```

---

## Documentación

| Documento | Para quién | Qué tiene |
| --- | --- | --- |
| [`docs/manuales/Manual_de_Usuario.pdf`](docs/manuales/Manual_de_Usuario.pdf) · [`docs/MANUAL_USUARIO.md`](docs/MANUAL_USUARIO.md) | Estudiantes | Controles, recorrido, las tres sesiones, resultado y problemas comunes |
| [`docs/MANUAL_TUTOR_DOCENTE.md`](docs/MANUAL_TUTOR_DOCENTE.md) | Tutor y docente | Notas e intentos, rúbrica, crear o editar casos con el editor web |
| [`docs/MANUAL_PROGRAMADOR.md`](docs/MANUAL_PROGRAMADOR.md) | Desarrolladores | Arquitectura, flujo de una sesión, fuente de datos, intentos, rúbrica, depuración |
| [`docs/FIREBASE.md`](docs/FIREBASE.md) | Desarrolladores | Proyecto de Firebase, reglas, subir casos, autorizar docentes del editor |
| [`docs/casos/`](docs/casos) | Todos | `PAQUETE_CASO.md` (esquema), `caso4_transcripcion.md` y `caso1_guion.md` (guiones con preguntas, fichas y Beck) |
| [`docs/qa/QA_CASOS.md`](docs/qa/QA_CASOS.md) | QA | Lista de pruebas de los casos 1 y 4 y resultados |
| [`docs/entrega/`](docs/entrega) | Equipo | `PRESENTACION.md` (guion de demo y dependencias) y `BUILD.md` (build final y release) |
| [`CONTRIBUTING.md`](CONTRIBUTING.md) | Desarrolladores | Reglas de ramas, commits, PR, escenas, LFS y datos |

---

## Cómo funciona por dentro

```
Login (LoginLab) ─► SampleScene ─► recorrido ─► letrero «Iniciar simulación»
                                                    │
        FuenteDatos (fuente_datos.json): Firebase ─► API ─► StreamingAssets/Respaldo/casoN.json
                                                    │
        CasoEnJuego: sortea un caso y carga su paquete (personajes, eventos, ficha DSM, Beck, rúbrica)
                                                    │
        DialogosManager: sesión 1 ─► FichaDiagnostico ─► sesión 2 ─► BeckInventory ─► sesión 3
                                                    │
        Calificacion + RubricaCaso ─► PantallaResultado ─► RegistroIntentos (intentos.csv) ─► EnvioIntentos (Firebase)
```

- **Un caso es un paquete de datos** (`casoN.json`): diálogos, preguntas con sus audios, eventos (consentimiento, «¡Atención!»), respuestas de la ficha DSM, puntaje y categoría del Beck y la rúbrica. El esquema está en [`docs/casos/PAQUETE_CASO.md`](docs/casos/PAQUETE_CASO.md).
- **La fuente de datos** se elige en `StreamingAssets/Config/fuente_datos.json`. Si Firebase falla, se intenta con la API y después con la copia local; el estudiante ve un aviso y su nota se guarda igual.
- **La nota** sale de la rúbrica del caso (`Assets/Resources/Rubricas`): cada criterio (preguntas de cada sesión, ficha DSM, Beck, categoría, diagnóstico) tiene su peso y su retroalimentación.

---

## Herramientas

| Herramienta | Dónde | Para qué |
| --- | --- | --- |
| Modo desarrollador | **Tools ▸ Desarrollo** | Saltar el login y jugar con los datos locales |
| Intentos | **Tools ▸ Datos** | Abrir la carpeta de intentos, regenerar el CSV, probar las rúbricas |
| Escenario | **Tools ▸ Escenario** | Cámara en vivo de la sala de control y avisos de área restringida |
| Editor de casos | `herramientas/editor-casos/index.html` | Crear o editar un caso sin Unity; descargar el JSON o guardarlo en Firebase con cuenta de docente |
| Validador | `python herramientas/casos/validar_paquetes.py` | Revisar que los paquetes `casoN.json` estén completos y coherentes |
| Firebase | `herramientas/firebase/` | Importar casos a Firestore, verificar el proyecto de producción, reglas de seguridad |

---

## Reglas del proyecto

Resumen; el detalle está en [`CONTRIBUTING.md`](CONTRIBUTING.md).

1. **Nadie trabaja directo en `main`.** Una rama por issue (`feature/…`, `fix/…`, `docs/…`) y se fusiona por **Pull Request** revisado por otro integrante.
2. **Commits pequeños y en español**, con el issue: `fix(#59): …`. El PR dice `Closes #N` si termina el issue o `Refs #N` si no. Sin líneas de coautoría automáticas.
3. **Antes de abrir un PR:** Unity abre sin errores en la consola y se probó en Play el flujo que cambió. Si se tocaron datos de casos, pasa `validar_paquetes.py`.
4. **Escenas y prefabs:** una sola persona a la vez en `SampleScene.unity`; avisar en el grupo antes de editarla. Fusionar con UnityYAMLMerge, nunca a mano.
5. **Binarios en Git LFS** (`.fbx`, `.png`, `.jpg`, `.mp3`, `.mp4`, `.pdf`…). Revisar con `git lfs ls-files` antes de subir.
6. **Nunca subir secretos:** `FirebaseConfig.json`, `WebServiceConfig.json` ni claves de servicio (`*firebase-adminsdk*.json`).
7. **Los datos clínicos los valida Psicología.** No se inventan preguntas, respuestas correctas ni retroalimentaciones; lo que falte se marca como pendiente.
8. **Cada `.cs` nuevo va con su `.meta`** en el mismo commit.

---

## Para quien continúe el proyecto

**Estado al cierre (v1.0, enero 2027):** se puede jugar el caso 4 completo, y el caso 1 con sus preguntas, ficha DSM y Beck reales pero diálogos de prueba. El QA de los dos casos está en [`docs/qa/QA_CASOS.md`](docs/qa/QA_CASOS.md).

**Pendientes conocidos** (ver los issues abiertos en GitHub):

- **Caso 1:** falta el guion real y la pregunta de diagnóstico (el audio `Pregunta4` ya existe). Ver [`docs/casos/caso1_guion.md`](docs/casos/caso1_guion.md).
- **Firebase institucional:** crear el proyecto con la cuenta de la UTPL, publicar `firestore.rules` y subir los casos con `importar_casos.py`.
- **Audios:** volver a grabar `Pregunta7R1` y `Pregunta7R2` (dicen «32»; el Beck correcto del caso 4 es 33).
- **Sesión 1:** una respuesta incorrecta no deja volver a responder; decidir con el docente si debe permitirlo.
- **Intentos parciales:** se califican solo con lo respondido; conviene que no cuenten como aprobados.
- **Token del login (campus3d):** pedir uno nuevo, porque el anterior quedó en el historial de Git.

**Ideas para seguir:**

- **Más casos sin programar:** el juego ya lee todo desde el paquete; falta que liste los casos que hay en Firestore en lugar de solo los de `StreamingAssets/Respaldo`.
- **Realidad virtual:** la interacción usa la tecla E y el mouse; para gafas, conviene el XR Interaction Toolkit o el SDK de Meta (rayos y manos) y paneles en el espacio del mundo.
- **Narrador:** hoy mueve la boca según el volumen del audio; con un modelo que tenga blendshapes se pueden usar visemas.
- **Panel del docente:** una página que lea la colección `intentos` de Firebase y muestre las notas por estudiante.
- **Pruebas automáticas:** hay un piloto automático usado en el QA (`docs/qa/QA_CASOS.md`); pasarlo a Unity Test Framework permitiría correrlo en cada PR.

**Antes de cambiar algo grande:** lee [`docs/MANUAL_PROGRAMADOR.md`](docs/MANUAL_PROGRAMADOR.md) (sección 5, flujo de una sesión) y la sección de problemas conocidos.

---

## Equipo

Proyecto de Practicum, **XRLab — UTPL**.

| Rol | Persona |
| --- | --- |
| Desarrollo | Cristhian ([@Cristhian23456](https://github.com/Cristhian23456)) |
| Desarrollo | Johan ([@JohanW23M](https://github.com/JohanW23M)) |
| Tutor | Mgtr. Daniel Roberto Granda Vélez |

Contenido clínico: docentes de Psicología de la UTPL. Uso académico dentro de la UTPL.
