# Paquete de caso (E1 · #63)

Primer paso para crear casos nuevos sin programar. Un **paquete de caso** es un solo archivo JSON con **todo** lo que un caso necesita: los diálogos y preguntas, y también lo que hoy está escrito por caso en el código o guardado en la escena.

- Archivos: `Assets/StreamingAssets/Respaldo/caso1.json` y `caso4.json`. Son los mismos del respaldo local (B03), ahora con el bloque `caso`.
- Validación: `python herramientas/casos/validar_paquetes.py`, sin red.
- Base para E2 (el juego lee todo del paquete) y E3 (editor web para el docente).

El juego todavía **no lee** el bloque `caso`: `JsonUtility` ignora los campos que no conoce, así que el respaldo local y el importador de Firebase siguen funcionando igual. E2 es quien conecta cada campo con su script.

## 1. Inventario: qué sigue escrito por caso

| Qué | Dónde está hoy | Campo del paquete |
| --- | --- | --- |
| Sorteo del caso (1 o 4) y personajes que se activan | `ApiManager.cs:90-112` (`personajesCasos` 0‑1 = caso 1, 2‑3 = caso 4) | `caso.id`, `caso.escena.personajesCasos` |
| Nombres de los objetos del terapeuta y del paciente | `DialogosManager.cs:185-186` (`casoConfigs`) y `:408-425` | `caso.escena.terapeuta`, `caso.escena.paciente` |
| Aviso "¡Atención!" tras el diálogo N | `DialogosManager.cs:721` (16 o 27) | `caso.eventos.Inicial.atencion` |
| Consentimiento, paciente se sienta, aplicación del test | `DialogosManager.cs:724-745` y `:823` (posiciones 6, 1, 8 y 1) | `caso.eventos.Inicial.consentimiento`, `Desarrollo.pacienteSeSienta`, `Desarrollo.aplicarTest`, `Final.pacienteSeSienta` |
| Se sientan al responder "Frente al terapeuta" | `DialogosManager.cs:963` y `:982` (id `8YLueiNVSGXZ9LBFzS6r`) | `caso.eventos.sentarseTrasPregunta` |
| La paciente llora y deja de llorar con la contención emocional | `DialogosManager.cs:620`, `:971` y `:989` (texto exacto, id y respuesta con espacio final) | `caso.eventos.llanto` |
| Ficha DSM: número de criterios correctos | escena, `FichaDiagnostico.listResultados` = [3, 8] | `caso.fichaDSM.criteriosCorrectos` |
| Ficha DSM: qué criterios se cumplen (A1–A9) | escena, `FichaDiagnostico.listRespuestaC1` y `C4`; código `:175-188`, `:314` | `caso.fichaDSM.respuestas` |
| Ficha DSM: retroalimentación de cada criterio | escena, `VistaFicha.FichaC1` y `FichaC4`; código `VistaFicha.cs:85` | `caso.fichaDSM.retroalimentacion` |
| Beck: puntaje correcto | escena, `BeckInventory.listResultados[nroCaso-1]` = 11 o 32 | `caso.beck.puntajeCorrecto` |
| Beck: categoría correcta | `FinalizarCaso.cs:111` (índice 0 o 3) | `caso.beck.categoriaCorrecta` |
| Beck: cuestionario que se muestra | `BeckInventory.cs:210-230` (`uiCuestionarioBeck[nroCaso-1]`) | `caso.beck.cuestionario` |
| Escenario del psicólogo trabajando | `FichaDiagnostico.cs:259-283`, `BeckInventory.cs:181-215` | E2: un objeto por caso, nombrado en `caso.escena` |
| Animación de abrir la puerta | `PresentarInfoSalas.cs:285-305`, `FichaDiagnostico.cs:363-405`, `BeckInventory.cs:288-335` | E2: idem |
| Textos de la introducción | escena, `IntroController.introCaso1` e `introCaso4`; código `:59-99` | `caso.textos.introCaso`, `caso.comun.introGeneral` |
| Bienvenida (nombre del psicólogo en la intro) | escena, `IntroController.listIntros` | `caso.textos.bienvenida`, `caso.terapeuta.nombreEnIntro` |
| Rúbrica y nota mínima | `Resources/Rubricas/RubricaCasoN.asset` (B11) | `caso.rubrica` |
| Audios de preguntas | `srcAudio` de cada pregunta + `CatalogoAudios` (B26) | ya están en los diálogos |

Los textos comunes a todos los casos (indicaciones de las sesiones 2 y 3, notas de la ficha DSM y de Beck, y categorías de Beck) van en `caso.comun`. Si algún día cambian por caso, ya tienen su lugar.

## 2. Esquema del bloque `caso`

```jsonc
{
  "caso": {
    "version": 1,
    "id": 4,                                   // número del caso; el archivo es casoN.json
    "estadoGuion": "real",                     // "real" o "prueba"
    "titulo": "Caso 4: Paola",
    "paciente": { "nombre", "edad", "genero", "estadoCivil", "ocupacion", "motivoConsulta" },
    "terapeuta": { "nombreEnIntro": "Camila" },
    "escena": { "terapeuta": "TerapeutaC4", "paciente": "PacienteC4", "personajesCasos": [2, 3] },
    "textos": { "introCaso": "…", "bienvenida": "…" },
    "eventos": {
      "Inicial":    { "consentimiento": 6, "atencion": 27 },   // posición desde 0 tras la cual ocurre
      "Desarrollo": { "pacienteSeSienta": 1, "aplicarTest": 8 },
      "Final":      { "pacienteSeSienta": 1 },
      "sentarseTrasPregunta": { "preguntaId": "8YLueiNVSGXZ9LBFzS6r", "respuesta": "Frente al terapeuta" },
      "llanto": {                               // null si el caso no tiene llanto
        "textoQueLoInicia": "Gracias, doctor. A veces siento…",
        "preguntaId": "OWCRdkqf2t37Y4hrXtXl",
        "respuestaQueLoDetiene": "Dar contención emocional a la paciente "   // el espacio final importa
      }
    },
    "fichaDSM": {
      "criteriosCorrectos": 8,                  // lo que el estudiante debe escribir
      "respuestas": [true, true, true, true, false, true, true, true, true],   // A1–A9
      "retroalimentacion": ["…", "… 9 textos"]
    },
    "beck": { "puntajeCorrecto": 32, "categoriaCorrecta": 3, "cuestionario": "uiCuestionarioBeck[3]" },
    "rubrica": "Resources/Rubricas/RubricaCaso4.asset",
    "comun": { "introGeneral", "indicacionesSesion2", "indicacionesSesion3", "notaFichaDSM", "notaBeck",
               "textoCategoriaBeck", "categoriasBeck": [{ "categoria": "Mínima", "desde": 0, "hasta": 13 }, …] }
  },
  "Inicial": [ … ], "Desarrollo": [ … ], "Final": [ … ]      // diálogos, formato de B03/B22
}
```

## 3. Qué revisa el validador

- Todos los campos obligatorios del bloque `caso`, con su tipo.
- Los diálogos, con las mismas reglas del importador de Firebase (`herramientas/firebase/importar_casos.py`): orden, personaje, contenido, preguntas, respuestas correctas, calificación y que no haya preguntas en las posiciones de los eventos.
- Que las posiciones de `eventos` existan, no caigan en una pregunta y coincidan con las que usa hoy el juego.
- Que el texto del llanto aparezca **exacto** en un diálogo, y que las respuestas de "sentarse" y "dejar de llorar" existan **exactas** en su pregunta.
- Ficha DSM: 9 respuestas y 9 retroalimentaciones. Si `criteriosCorrectos` no coincide con los marcados, avisa (en el caso 1 son 3 marcados y 3 correctos; en el caso 4, 8 y 8).
- Beck: el puntaje (0–63) corresponde a la categoría correcta.
- La rúbrica existe y sus criterios son los que usa `Calificacion`.

## 4. Estado de los casos

| Caso | Diálogos | Bloque `caso` | Pendiente |
| --- | --- | --- | --- |
| 1 · Juan | **De prueba** (B03) | Completo, sacado de la escena y del código | Guion real del docente (B22 · #45); el llanto queda en `null` hasta tenerlo |
| 4 · Paola | Reales (B22) | Completo | Retroalimentaciones de algunas respuestas incorrectas (marcadas PENDIENTE) |

## 5. Cómo lo usa el juego (E2 · #66)

- `CasoEnJuego` (`Assets/Scripts/core/Data/Casos/`) elige el caso entre los paquetes `casoN.json` que existan y expone el bloque `caso`. Ya no hay sorteo entre 1 y 4: **para agregar un caso basta con agregar su archivo** (y, si se usa Firebase, importarlo).
- Los scripts leen del paquete: personajes y nombres de la escena (`ApiManager`, `DialogosManager`), posiciones de los eventos, "sentarse" y llanto (`DialogosManager`), ficha DSM (`FichaDiagnostico`, `VistaFicha`), puntaje, categoría y cuestionario de Beck (`BeckInventory`, `FinalizarCaso`), textos de la introducción (`IntroController`) y rúbrica (`RubricaCaso`, campo `caso.rubrica`).
- **Juego de objetos de la escena.** La escena tiene dos juegos de personajes, puertas, escenarios y cuestionario de Beck: el del caso 1 y el del caso 4. Un caso nuevo elige uno con `escena.personajesCasos`: `[0, 1]` usa el del caso 1 y `[2, 3]` el del caso 4. El llanto solo existe en el juego del caso 4.
- **Audio de la introducción.** Los audios grabados narran la intro de los casos 1 y 4; un caso nuevo muestra su texto sin audio. Los audios de las preguntas se enlazan por `srcAudio` en `CatalogoAudios`.
- **Firebase.** El importador sube el bloque `caso` como texto en `casos/casoN.paqueteJson`. Si existe, el juego lo usa en lugar del local; el archivo local sigue siendo necesario para que el caso aparezca en la lista.
- **Casos de prueba.** `"soloPrueba": true` hace que el caso aparezca solo en el modo desarrollador. `caso5.json` es un caso corto de prueba con el juego de escena del caso 1: se juega sin cambiar código.
- El importador y el validador leen las posiciones de los eventos y la lista de casos de los paquetes, no de valores fijos.
