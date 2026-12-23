# Manual del programador — Cámara de Gesell V2

Este manual es para quien continúe el desarrollo del simulador. Explica cómo abrir el proyecto, cómo está organizado el código, cómo fluye una sesión y qué hay que tener en cuenta al cambiarlo.

Estado del código: rama `main` al 26 de noviembre de 2026. Los cambios de los PR #21 y #22, todavía sin fusionar, se marcan como **(PR #21)** o **(PR #22)**.

---

## 1. Qué es el simulador

Es un simulador en Unity de una Cámara de Gesell para estudiantes de Psicología de la UTPL. El estudiante:

1. Inicia sesión con su usuario institucional.
2. Recorre el laboratorio en primera persona.
3. Observa una entrevista clínica entre un terapeuta y un paciente, en tres fases: **Inicial**, **Desarrollo** y **Final**.
4. Responde preguntas durante la entrevista, completa la ficha de criterios DSM‑5‑TR y puntúa el Inventario de Beck.

Hay dos casos clínicos, el **Caso 1** y el **Caso 4**. El caso se elige al azar al entrar a la escena.

## 2. Requisitos y puesta en marcha

| Requisito | Valor |
| --- | --- |
| Unity | **6000.3.18f1**, exactamente esta versión (`ProjectSettings/ProjectVersion.txt`) |
| Git | Git + **Git LFS**: los modelos, texturas y audios están en LFS |
| Sistema de entrada | Input Manager clásico (`Input.GetKeyDown`, etc.) |
| Serialización | Force Text (YAML) y Visible Meta Files |

```bash
git lfs install
git clone https://github.com/Cristhian23456/V2-Camara-de-Hessel.git
cd V2-Camara-de-Hessel
git lfs pull
```

1. Abre la carpeta con Unity Hub usando la versión 6000.3.18f1.
2. **(PR #21)** Copia `Assets/LoginLab/WebServiceConfig.example.json` a `Assets/Resources/Config/WebServiceConfig.json` y pon el token de campus3d. Git ignora ese archivo. Sin él, el login responde "error del servidor".
3. Pulsa Play. `Assets/Editor/PlayModeStartSceneSetter.cs` hace que el juego siempre empiece en la escena de login, aunque tengas abierta otra.

> Si después de clonar ves modelos rosados o audios vacíos, falta `git lfs pull`.

## 3. Escenas

| Orden en el build | Escena | Qué contiene |
| --- | --- | --- |
| 0 | `Assets/Scenes/Iniciar sesion.unity` | Login, menú de opciones e historial de partidas |
| 1 | `Assets/Scenes/SampleScene.unity` | Laboratorio, salas, entrevista, ficha DSM, Inventario de Beck y cierre |

El cambio de escena se hace con `SceneChange.changeScena(nombre)` o, tras un login correcto, con `SceneManager.LoadScene("SampleScene")` en `LoginUsuario`.

## 4. Organización del código

```
Assets/
  LoginLab/              Login institucional (campus3d)
  Scripts/
    legacy/              Lógica EN USO por las escenas
      Entidades/         Clases de datos que llegan de la API (Dialogos, Preguntas, Historial…)
    Escenario/           Sala de control: cámara en vivo, consentimiento con firma, áreas restringidas
    core/                Datos (intentos, rúbricas, Firebase), modo desarrollador y utilidades
    UI/                  Pantalla de resultado (B11)
  Editor/                Herramientas de Editor (menú Tools)
  Resources/             Audios de preguntas y retroalimentación (se cargan por ruta)
docs/                    Documentación (este manual)
```

### 4.1 Login (`Assets/LoginLab/`)

| Script | Función |
| --- | --- |
| `LoginUsuario` | Pantalla de login: valida los campos, evita el envío doble, muestra los errores y carga `SampleScene` |
| `WebService` | `POST` a `https://campus3d.utpl.edu.ec/virtopsia-admin/api/authentication`. Devuelve `LoginResultado`: `Ok`, `CredencialesIncorrectas`, `SinConexion` o `ErrorServidor`. Timeout de 15 s |
| `DataUsers` | Singleton con `DontDestroyOnLoad` que guarda nombre, usuario y correo del estudiante entre escenas |
| `Storage` | Claves de `PlayerPrefs` |
| `Model` | Clases JSON de la respuesta de campus3d (`UserData`, `Role`, `Permissions`) |

El usuario se acepta como `usuario` o como `usuario@utpl.edu.ec`, y se envía sin el dominio. **(PR #21)** La contraseña ya no se guarda en `PlayerPrefs`, y el token se lee de `Resources/Config/WebServiceConfig.json`.

### 4.2 Simulación (`Assets/Scripts/legacy/`)

| Script | Función |
| --- | --- |
| `ApiManager` | Elige el caso (1 o 4), activa los personajes y descarga los diálogos de las tres fases. Tiene reintentos con espera creciente y diagnóstico de errores HTTP |
| `DialogosManager` | Corazón de la entrevista: muestra los diálogos, la cámara, las animaciones y el lip-sync; lanza las preguntas, la retroalimentación y los eventos especiales de cada fase |
| `FichaDiagnostico` / `VistaFicha` | Ficha DSM‑5‑TR: el estudiante marca los criterios y escribe cuántos hay. `VistaFicha` muestra la retroalimentación por criterio (`FichaC1` o `FichaC4`) |
| `BeckInventory` | Inventario de Depresión de Beck |
| `Calificacion` | Acumula el puntaje: `incrementar`, `decrementar`, `valorPregunta`, `valorIncorrecto` |
| `FinalizarCaso` | Pantalla de cierre del caso |
| `IntroController`, `PresentarInfoSalas` | Textos de bienvenida e información de cada sala |
| `ManejadorCamara`, `ControladorCinematica` | Cámaras: general, terapeuta, paciente y cinemática de entrada |
| `CamaraJugador` (`Scripts/Camara/`) | Cámara del recorrido: orbita con el mouse (Cinemachine 3), esquiva paredes y bloquea el cursor. Va en la cámara hija del jugador y se ajusta en su Inspector |
| `PlayerController`, `MovimientoInteractivo`, `ColisionTutorial` | Movimiento en primera persona y tutorial |
| `LoadData`, `HistoryManager`, `ManagerData` | Historial de partidas del usuario y reanudación desde una fase |
| `SaveData` | Registro de partida e intentos (**hoy solo imprime en consola: no guarda nada**) |
| `OpcionesGame`, `LogicaBrillo`, `LogicaVolumen`, `ToggleHandler` | Menú de opciones |

### 4.3 Escenario (`Assets/Scripts/Escenario/`)

| Script | Función |
| --- | --- |
| `CamaraEnVivo` | Renderiza la sala de entrevista en una `RenderTexture` para el monitor de la sala de control |
| `ConsentimientoFirma` + `LienzoFirma` | Documento de consentimiento informado que el estudiante firma dibujando. La UI se construye en tiempo de ejecución |
| Objeto `RecorridoEdificio` (SampleScene) | Colliders invisibles: rampas sobre los dos tramos de la escalera y límites del patio trasero, donde se acaba el piso |
| `MovimientoInteractivo.paredesTutorial` | Paredes invisibles que encierran al jugador en el tutorial; se quitan al terminarlo |
| `RescateCaida` | Devuelve al jugador al último punto seguro si cae al vacío |
| `AreaRestringida` + `AvisoUI` | Avisos tipo toast al acercarse a una puerta restringida |
| `PublicoObservacion` (prefab en `Prefabs/Observacion/`) | Las 7 personas sentadas en la sala de Observación. Para mover a alguien se mueve su `Asiento_N`; para cambiar el modelo se reemplaza el hijo del asiento |

### 4.4 Arquitectura nueva sin conectar (eliminada en B18)

Hasta diciembre de 2026 había una arquitectura nueva que nunca se conectó a las escenas (issue #16): `UIManager`, `SessionManager`, `AssessmentSystem`, `RetryManager`, `CameraDirector`, `UIRouter`, `EventBus` y otros 14 scripts. En B18 (#61) se eliminaron los 21 scripts después de comprobar que ninguna escena, prefab, asset ni script en uso los referenciaba. Quedan en el historial de git si alguien los necesita.

Se conservan `CaseSetupSO` y `CasoClinicoSO`, porque `ApiManager`, `DialogosManager`, `BeckInventory` y `FichaDiagnostico` los consultan. Todavía no existen assets `CaseSetupSO`, así que `ApiManager.GetCaseSetup()` devuelve `null` y el código usa la configuración "legacy" (la lista `casoConfigs` de `DialogosManager`). E1 y E2 los reemplazan por el paquete de caso.

Sí están en uso desde `core/Utilities`:
- `AvatarLipSync`: mueve la boca solo del avatar que habla (`SetSpeaking`).
- **(PR #22)** `TextoEscrito`: efecto máquina de escribir común. Se puede saltar con clic, Espacio o Enter, el tiempo de lectura depende del largo y el texto se achica si no cabe.

## 5. Flujo de una sesión

1. **Login** (`Iniciar sesion`): `LoginUsuario.IniciarSesion` → `WebService.Login` → `WebServiceCallback(LoginResultado)`. Si es `Ok`, llena `DataUsers` y carga `SampleScene`.
2. **Historial (opcional):** `HistoryManager.funBtnHistorial` → `LoadData.getHistory` → el estudiante elige una partida → `LoadData.tieneHistorial = true` y `LoadData.fase`.
3. **Inicio de `SampleScene`:** `ApiManager.Start` elige el caso (el mismo de antes si viene de "Volver a intentarlo", B19) y activa sus personajes (`personajesCasos`: 0‑1 son del Caso 1, 2‑3 del Caso 4). `ManagerData.Start` decide si se reanuda desde el historial (salta la cinemática) o se empieza desde cero.
4. **Carga de diálogos:** `ApiManager.CargarRecursosCaso` pide las fases Inicial, Desarrollo y Final a la fuente configurada (ver 6.0) y avisa con `DialogosCargadosEvent`, `DialogosCargadosDesarrolladoEvent` y `DialogosCargadosFinalEvent`. Si falla, se dispara `DialogosErrorEvent` y `ReintentarCarga()` permite volver a intentarlo.
5. **Entrevista:** `DialogosManager` recorre `dialogosList[contador]`. En cada diálogo:
   - si el personaje es el psicólogo o terapeuta, activa su cámara y su lip-sync; si no, los del paciente;
   - si `tienePregunta`, carga la pregunta (`get-questionsId`) y muestra las respuestas;
   - si `esImportante`, espera a que el estudiante pulse "Siguiente"; si no, avanza solo.
6. **Eventos por fase** (`DialogosManager`, alrededor de la línea 700):
   - Inicial, `contador == counterAtencion`: alerta de "¡Atención!".
   - Inicial, `contador == 6`: consentimiento informado (firma).
   - Desarrollo, `contador == 1`: el paciente se sienta.
   - Desarrollo, `contador == 8`: aplicación del test.
7. **Evaluación:** ficha DSM (`FichaDiagnostico`), Inventario de Beck (`BeckInventory`) y puntaje (`Calificacion`).
8. **Cierre:** `FinalizarCaso` guarda el intento y abre `PantallaResultado`. "Volver a intentarlo" llama a `SesionSimulacion.VolverAIntentar(caso)`, que recarga la escena con el mismo caso desde la sesión 1. "Finalizar juego" y "Enviar y salir" llaman a `SesionSimulacion.Finalizar()`, que vuelve al login. Las dos limpian el historial de fases, el tiempo, el audio y el cursor (B19).

> Los eventos dependen del **número de orden** del diálogo. Si se agregan o quitan diálogos en Firestore, hay que revisar estos índices.

## 6. Fuente de datos y API de contenido clínico

### 6.0 Fuente de datos única (B18 · #61)

Todo se configura en `Assets/StreamingAssets/Config/fuente_datos.json`. Como está en StreamingAssets, también se puede cambiar en un build:

```json
{
  "fuente": "firebase",
  "apiComoRespaldo": true,
  "respaldoLocal": true,
  "urlApi": "https://api-labpsicologia.onrender.com/api"
}
```

| Campo | Qué hace |
| --- | --- |
| `fuente` | `firebase` (principal), `api` (API antigua de Render) o `local` (solo `StreamingAssets/Respaldo`) |
| `apiComoRespaldo` | Si Firebase falla, se intenta la API antigua |
| `respaldoLocal` | Si todo falla, se usan los datos locales, también en el build final. En el Editor y en un Development Build se usan siempre |
| `urlApi` | URL de la API antigua. Es la **única** del juego: la usan `ApiManager` y `LoadData` por `FuenteDatos.UrlApi` |

Con `fuente = firebase` el orden es: Firebase → API (si `apiComoRespaldo`) → datos locales (si `respaldoLocal`). Cada vez que se usa un respaldo, el estudiante ve un aviso en pantalla (`AvisoUI`), no solo un mensaje en la consola. Si ninguna fuente responde, se dispara `DialogosErrorEvent` y el botón "Reintentar" vuelve a probar.

El historial de partidas (`get-user-history`) solo existe en la API antigua. Si la fuente no es `api` y la API no responde, queda como aviso en la consola, no como error.

### 6.1 API antigua (respaldo)

Los diálogos y las preguntas venían de una API Express en Render respaldada por Firebase Firestore (hoy responde HTTP 500, #11). **El código del backend no está en este repositorio.**

| Endpoint (`https://api-labpsicologia.onrender.com/api`) | Lo usa | Devuelve |
| --- | --- | --- |
| `GET /get-dialogos?caso={1\|4}&fase={Inicial\|Desarrollo\|Final}` | `ApiManager` | Lista de `Dialogos` |
| `GET /get-questionsId/{preguntaId}` | `ApiManager` | Una `Preguntas` con sus `Respuestas` |
| `GET /get-user-history/{usuario}` | `LoadData` | `HistorialContainer` |

La URL base sale de `fuente_datos.json` (`urlApi`); ya no está escrita en el código.

Ajustes de red en el Inspector de `ApiManager`: `timeoutSegundos` (60), `maxIntentos` (3) y `esperaInicialSegundos` (2, se duplica en cada reintento). El plan gratuito de Render "duerme" el servicio, así que la primera petición puede tardar.

**Modelo de datos** (`Scripts/legacy/Entidades/`):
- `Dialogos`: `orden`, `contenido`, `personaje`, `tienePregunta`, `preguntaId`, `esImportante`, `caso`.
- `Preguntas`: `id`, `pregunta`, `calificacion`, `srcAudio`, `respuestas[]`.
- `Respuestas`: `respuesta`, `esCorrecta`, `retroalimentacion`, `srcAudio`.
- `Historial`: `fecha`, `fase`, `progreso`.

Los audios se cargan con `Resources.Load<AudioClip>(srcAudio sin extensión)`. El archivo tiene que estar dentro de `Assets/Resources` con esa misma ruta.

### 6.2 Intentos de los estudiantes (B10 · #46)

Cada partida queda registrada como un **intento**. El código está en `Scripts/core/Data/Intentos/`.

| Momento | Quién llama | Estado del intento |
| --- | --- | --- |
| Empieza una fase (`DialogosManager.darFuncionBtnAceptar`) | `RegistroIntentos.Asegurar` | abre uno nuevo si no hay uno en curso |
| El estudiante responde una pregunta (`darFuncionBtn`) | `RegistroIntentos.RegistrarRespuesta` | — |
| "Continuar" al terminar Inicial o Desarrollo | `SaveData.GuardarIntento(EN_CURSO, fase)` | `en curso` |
| "Enviar y salir" | `FinalizarCaso.FuncionEnviarSalir` | `parcial` |
| Fin del caso | `FinalizarCaso.activarRetroFinal` | `completado` |

Se guarda en todos los modos, también en "Evaluacion". **Nunca** se guarda la contraseña ni el token.

**En disco** (`Application.persistentDataPath/Intentos`; en Windows `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Lab_psicologia\Intentos`):
- `intentos.json`: todos los intentos (fuente de verdad local).
- `intentos.csv`: un intento por fila (usuario, nombre, caso, inicio, fin, duración, nota, aprobado, puntos, avance…).
- `respuestas.csv`: una fila por respuesta.

Los CSV son para Excel en español: separador `;`, coma decimal y UTF-8 con BOM. Se regeneran en cada guardado. En el Editor: **Tools ▸ Datos ▸ Abrir carpeta de intentos**.

**En Firebase:** `EnvioIntentos` manda los intentos cerrados (`parcial` o `completado`) a la colección `intentos` con el cliente de B21: `FirebaseClient.CrearIntento`, con sesión anónima. Ver `docs/FIREBASE.md`.
- **Configuración:** la misma de B21, `Assets/Resources/Config/FirebaseConfig.json`. Solo se envía si `fuente_datos.json` dice `firebase`.
- **Formato:** el documento lleva exactamente los campos que exigen las reglas (`uid`, `usuario`, `nombre`, `cedula`, `caso`, `modo`, `fechaInicio`, `fechaFin`, `nota`, `porcentaje`, `respuestas`). El desglose de la rúbrica (B11) se queda en el JSON y el CSV locales.
- **Sin duplicados:** el id del documento es el del intento, así que reenviar no duplica.
- **Sin conexión:** el intento queda pendiente y se reintenta al abrir el juego, al cerrar otro intento y cada 5 minutos.
- **Rechazos:** si las reglas lo rechazan (HTTP 400/403), se marca `rechazado` con el motivo en `error_envio` y no se reintenta.
- **Lo que no se envía:** los intentos del modo desarrollador (`modo = Desarrollador`), los que no tienen usuario y los de casos que no sean 1 o 4.

### 6.3 Rúbrica y resultado (B11 · #47)

La nota de cada caso se define en una rúbrica editable, sin programar: `Assets/Resources/Rubricas/RubricaCaso{N}.asset` (clase `RubricaCaso`, menú *Create ▸ Cámara de Gesell ▸ Rúbrica de caso*). Se carga sola por número de caso.

| Campo | Para qué |
| --- | --- |
| `notaMaxima` / `notaAprobacion` | 10 y 7 por defecto |
| `criterios[]` | `id`, nombre visible, `peso` y tres retroalimentaciones (logro alto, medio y bajo) |
| `umbralAlto` / `umbralBajo` | logro (0 a 1) que separa las tres retroalimentaciones; 0,8 y 0,5 |

Los `id` de criterio son los que usa el código al sumar o restar puntos en `Calificacion`: `preguntas_inicial`, `preguntas_desarrollo`, `preguntas_final` (`DialogosManager`), `ficha_dsm` (`FichaDiagnostico`), `inventario_beck` (`BeckInventory`) y `categoria_beck` (`FinalizarCaso`). No los cambies.

**Cálculo:**
- Si **todos los pesos son 0**, la nota es la fórmula histórica: `notaMaxima × puntos / puntos posibles`. Así están las rúbricas de los casos 1 y 4, para que la nota no cambie.
- Si algún peso es mayor que 0, la nota es el promedio ponderado del logro de cada criterio (puntos / posibles, entre 0 y 1). Los criterios sin actividad en la partida no cuentan.

Al terminar el caso, `FinalizarCaso` guarda el intento (B10), con la nota y el desglose que calcula la rúbrica, y abre `PantallaResultado`. Esa pantalla se arma por código y muestra la nota, si aprobó, y cada criterio con su barra de logro y su retroalimentación. Sus botones son la base de B19: "Volver a intentarlo" recarga la escena desde la fase inicial y "Finalizar juego" vuelve al login.

Para probar las rúbricas sin jugar, usa **Tools ▸ Datos ▸ Probar rúbricas**: imprime en la consola un intento aprobado y uno reprobado por caso.

### 6.4 Paquete de caso (E1 · #63)

Cada `StreamingAssets/Respaldo/casoN.json` lleva, además de los diálogos, un bloque `caso` con todo lo que hoy está escrito por caso en el código y en la escena: eventos por posición, llanto, ficha DSM, Beck, textos de la introducción y rúbrica. El juego todavía no lo lee; lo conecta E2. El esquema y el inventario de lo que falta mover están en `docs/casos/PAQUETE_CASO.md`.

Para validar los paquetes, sin red: `python herramientas/casos/validar_paquetes.py`.

## 7. Herramientas de Editor (menú Tools)

| Menú | Archivo | Para qué |
| --- | --- | --- |
| Tools ▸ Escenario ▸ … | `Editor/Escenario/EscenarioSetup.cs` | Monta la cámara en vivo y los avisos de área restringida en la escena |
| Tools ▸ Limpieza Proyecto ▸ … | `Editor/Limpieza/ProjectCleanupTool.cs` | Analiza dependencias, re-vincula duplicados y mueve huérfanos a `_Archivo_Obsoleto` (con opción de revertir) |
| Tools ▸ Lab Psicología ▸ … | `Editor/Limpieza/LabPsicologiaUnifier.cs` | Unifica las versiones duplicadas de LabPsicologia |
| Tools ▸ Datos ▸ Abrir carpeta de intentos / Regenerar CSV | `Editor/Datos/IntentosMenu.cs` | Abre la carpeta con `intentos.csv` y `respuestas.csv` (B10) |
| Tools ▸ Datos ▸ Probar rúbricas | `Editor/Datos/RubricasMenu.cs` | Calcula un intento aprobado y uno reprobado por caso (B11) |
| **(PR #21)** Tools ▸ UI ▸ Aplicar estilos a escenas del Build | `Editor/UI/UIStyleBaker.cs` | Aplica una vez los colores de los paneles, la ubicación de los botones y la sensibilidad del scroll. Reemplaza a `UIPanelStyler` y `ScrollSensitivityAdjuster` |

## 8. Cómo hacer cambios frecuentes

**Agregar o cambiar diálogos y preguntas:** se hace en Firestore, no en Unity. Después revisa los índices de eventos de la sección 5 y que existan los audios en `Resources`.

**Agregar un caso clínico nuevo (por ejemplo, Caso 5):**
1. Crea el contenido en Firestore con `caso = 5`.
2. Agrega el terapeuta y el paciente a la escena y a `ApiManager.personajesCasos`.
3. Cambia el sorteo en `ApiManager.Start`, que hoy solo elige entre 1 y 4.
4. Agrega el caso a la lista `casoConfigs` de `DialogosManager`, junto a las de los casos 1 y 4: nombres de objetos y `counterAtencion`, que hoy es 16 en el Caso 1 y 27 en el Caso 4.
5. Agrega `listRespuestaC5` en `FichaDiagnostico` y `FichaC5` en `VistaFicha`. Sin ellos, la ficha usa un texto genérico.
6. Revisa `BeckInventory` y `FinalizarCaso`, que también tienen ramas por caso.

**Cambiar la velocidad del texto (PR #22):** Inspector de `DialogosManager`, sección "Diálogos (#4)".

**Cambiar colores de la UI (PR #21):** edita las constantes de `UIStyleBaker`, ejecuta el menú y haz commit de las escenas.

## 9. Flujo de trabajo en git

- `main` es la rama estable. Nadie hace push directo a `main`.
- Una rama por tarea con prefijo: `fix/…`, `feature/…`, `docs/…`, `release/…`.
- Commits con el número del issue: `fix(#13): lip-sync solo en el avatar que habla`.
- Cada rama entra por **Pull Request** con revisión del otro integrante. El PR usa `Closes #N` para cerrar el issue al fusionar, o `Refs #N` si el issue sigue abierto.
- Antes de fusionar: abrir el proyecto en Unity, comprobar que no hay errores en la consola y probar el flujo afectado.
- Escenas y prefabs: evitar que dos personas editen la misma escena a la vez. Para fusionar los cambios de Unity, cada integrante configura **UnityYAMLMerge** una vez:

  ```powershell
  powershell -ExecutionPolicy Bypass -File herramientas/git/configurar-unityyamlmerge.ps1
  ```

  Si Unity no está en la carpeta de Unity Hub, se agrega `-RutaUnity "D:\ruta\6000.3.18f1"`. El script apunta al `UnityYAMLMerge.exe` de la instalación (junto a su `mergespecfile.txt`) y deja un conflicto pendiente para `git mergetool --tool=unityyamlmerge`.
- Los commits no llevan líneas de coautoría automáticas.
- No subir secretos. `WebServiceConfig.json` y `FirebaseConfig.json` están en `.gitignore`.

## 10. Problemas conocidos

| Problema | Issue | Estado |
| --- | --- | --- |
| La API responde HTTP 500 en todas las lecturas de Firestore (falla en el backend de Render, no en Unity) | #11 | Abierto: revisar los logs y las variables de entorno en Render |
| Arquitectura nueva sin conectar; no existen assets `CaseSetupSO` | #16 | Resuelto en B18: se eliminaron los 21 scripts sin uso. `CaseSetupSO` queda para E1 y E2 |
| `SaveData` no persiste nada: solo imprime en consola | #46 | Resuelto en B10: ver sección 6.2 |
| El token de campus3d quedó en el historial de git | #14 | Hay que pedir uno nuevo a campus3d |
| Los textos de `FichaC4` son un borrador | #12 | Validar con Psicología |
| Faltan capturas de antes y después de las mejoras de diálogos | #4 | PR #22 |

## 11. Depuración

- Los logs de red tienen prefijo: `[ApiManager]`, `[WebService]`, `[Login]`, `[LipSync]`, `[UIStyleBaker]`. Filtra la consola por ese texto.
- Si los diálogos no cargan, `ApiManager` escribe un diagnóstico con el código HTTP y la causa probable (404 = ruta incorrecta, 5xx = backend, timeout = Render dormido o sin red).
- Si un personaje no aparece, revisa que `personajesCasos` tenga sus 4 elementos asignados en el Inspector de `ApiManager`.
