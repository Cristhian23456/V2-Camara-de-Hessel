# Base de datos en Firebase (B21 · #44)

Reemplazo temporal de la API de Render, que responde HTTP 500 (#11). El juego lee los casos 1 y 4 desde Firestore y puede crear intentos. Usa la API REST, así que no hay que instalar el SDK de Firebase en Unity.

## Elegir la fuente de datos

Se cambia en un solo archivo, `Assets/StreamingAssets/Config/fuente_datos.json`, también en un juego ya compilado:

| Valor de `fuente` | De dónde lee |
| --- | --- |
| `firebase` | Firestore (valor actual) |
| `api` | API antigua de Render |
| `local` | `StreamingAssets/Respaldo/casoN.json`, sin red |

Desde B18 (#61), el mismo archivo define también los respaldos:

| Campo | Valor por defecto | Qué hace |
| --- | --- | --- |
| `apiComoRespaldo` | `true` | Si Firebase falla, se intenta la API antigua |
| `respaldoLocal` | `true` | Si todo falla, se usan los datos locales, también en el build final |
| `urlApi` | `https://api-labpsicologia.onrender.com/api` | URL de la API antigua (la única del juego) |

Cada respaldo muestra un aviso en pantalla ("Servidor de respaldo" o "Modo sin conexión"). Si `respaldoLocal` es `false` y nada responde, el build muestra el error con el botón para reintentar. En el Editor y en los *Development Build* los datos locales se usan siempre como último recurso. El modo desarrollador (B03) siempre usa los datos locales.

## Crear el proyecto (una sola vez)

1. Entra a [console.firebase.google.com](https://console.firebase.google.com) con la **cuenta institucional de la UTPL** y crea un proyecto en el plan gratuito (Spark). No hace falta Google Analytics.
2. **Configuración del proyecto → Usuarios y permisos:** agrega al otro integrante como *Propietario*.
3. **Firestore Database → Crear base de datos:** modo de producción. La ubicación no se puede cambiar después.
4. **Firestore → Reglas:** pega el contenido de `herramientas/firebase/firestore.rules` y publica.
5. **Authentication → Método de acceso:** activa **Anónimo**. El juego lo usa para abrir una sesión; no reemplaza al login de campus3d.
6. **Configuración del proyecto → General → Tus apps:** registra una app web y copia `projectId` y `apiKey`.
7. Copia `Assets/Scripts/core/Firebase/FirebaseConfig.example.json` a `Assets/Resources/Config/FirebaseConfig.json` y pon ahí esos dos valores. Git ignora ese archivo: cada integrante crea el suyo.

La `apiKey` web viaja dentro del juego y no es un secreto. Lo que protege los datos son las reglas.

## Subir los casos

1. **Configuración del proyecto → Cuentas de servicio → Generar clave privada.** Guarda el archivo **fuera del repositorio**: da acceso total a la base.
2. Instala la librería y revisa los archivos:

```bash
pip install firebase-admin
python herramientas/firebase/importar_casos.py --validar
```

3. Súbelos:

```bash
python herramientas/firebase/importar_casos.py --clave C:\ruta\clave.json
```

Se puede ejecutar las veces que haga falta: reemplaza lo que cambió, borra lo que ya no está en el JSON y no duplica. Si un caso tiene errores, no sube nada.

Los JSON actuales son **datos de prueba** y el importador los rechaza. Para probar la conexión antes de tener el guion real (B22), agrega `--permitir-prueba`. Al reemplazarlos por los reales hay que quitar el campo `_nota`.

El importador revisa, entre otras cosas, que no haya preguntas en las posiciones donde el juego lanza un evento (firma, punto de atención, sentarse, test), que cada pregunta tenga una respuesta correcta y que los audios existan en `Assets/Resources`.

## Colecciones

**`casos/caso1`, `casos/caso4`:** `numero`, `dialogos` y `preguntas` (cantidades).

**`casos/{caso}/dialogos/{Fase-orden}`**, por ejemplo `Inicial-007`:

| Campo | Tipo |
| --- | --- |
| `fase` | texto: `Inicial`, `Desarrollo` o `Final` |
| `orden` | entero |
| `personaje`, `contenido` | texto |
| `tienePregunta`, `esImportante` | sí/no |
| `preguntaId` | texto, vacío si no tiene pregunta |

**`casos/{caso}/preguntas/{preguntaId}`:** `pregunta`, `calificacion` (entero), `personajePregunta`, `tieneDialogo`, `srcAudio` y `respuestas`, una lista de `{respuesta, esCorrecta, retroalimentacion, srcAudio}`.

**`intentos/{id}`:** `uid`, `usuario`, `nombre`, `cedula`, `caso`, `modo`, `fechaInicio`, `fechaFin`, `nota` (0 a 10), `porcentaje` (0 a 100) y `respuestas`, una lista de `{preguntaId, pregunta, respuesta, correcta, puntos}`. El juego solo puede crear los suyos; el docente los ve en la consola de Firebase.

> El issue menciona un "documento de base de datos" que no está en el repositorio. Esta estructura sale de lo que piden #44 y #46: hay que compararla con ese documento antes de cargar datos reales.

## Guardar un intento (para B10 · #46)

```csharp
var intento = new IntentoRemoto { usuario = "…", nombre = "…", caso = 1, nota = 8.5, /* … */ };
intento.respuestas.Add(new RespuestaRemota { preguntaId = "…", correcta = true, puntos = 1 });

var resultado = new FirebaseClient.Resultado();
yield return new FirebaseClient(FirebaseConfig.Cargar()).CrearIntento(intento, resultado);
if (!resultado.Exito) { /* guardar en local y reintentar después con el mismo intento.id */ }
```

Reenviar un intento con el mismo `id` no lo duplica. Las reglas rechazan el intento si `usuario` está vacío o si la nota sale del rango de 0 a 10.

## Pruebas

```bash
cd herramientas/firebase
python -m unittest test_importar_casos
```
