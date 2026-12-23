# QA de los casos 1 y 4 (B15 · #59)

Lista de pruebas para jugar cada caso de principio a fin. Se repite antes de cada entrega (D5) y después de cualquier cambio grande en la escena o en los diálogos.

- **Reparto:** Cristhian, caso 4; Johan, caso 1 (cuando esté su guion, B22 · #45).
- **Cómo anotar:** ✅ funciona · ❌ falla (abrir un issue con los pasos para reproducirlo y su número aquí) · — no aplica.
- **Modos de datos:** L = respaldo local (`fuente_datos.json` → `local`), F = Firebase, D = modo desarrollador (Tools ▸ Desarrollo).

## 1. Revisiones automáticas (antes de jugar)

| Revisión | Cómo | Resultado al 22-dic-2026 |
| --- | --- | --- |
| Compila sin errores | Abrir Unity, consola en 0 errores | ✅ con `main` + B14, B24, B26, B18 y B19 |
| Paquetes de caso válidos | `python herramientas/casos/validar_paquetes.py` | ✅ casos 1 y 4 (el caso 1 avisa que sus diálogos son de prueba) |
| Diálogos listos para Firebase | `python herramientas/firebase/importar_casos.py --validar` | ✅ casos 1 y 4 |
| Rúbricas | Tools ▸ Datos ▸ Probar rúbricas | ✅ aprobado y reprobado en los dos casos |
| Cadena de respaldos (B18) | Firebase sin configurar → API (HTTP 500) → datos locales | ✅ cargan 38 + 15 + 14 diálogos del caso 4 y sale el aviso en pantalla |
| Volver a intentarlo (B19) | Reintentar desde el caso 1 pidiendo el caso 4 | ✅ la escena recarga con el caso pedido |

**Partidas completas del 23-dic-2026** (Editor, `main` con #85–#88, modo normal: sin FirebaseConfig y con la API caída, así que el juego usa el respaldo local como lo haría un build sin conexión). Se jugaron con un piloto automático que responde, firma, llena la ficha y el Beck y anota cada audio y cada error de consola: caso 4 completo fallando la primera pregunta, caso 1 completo fallando la primera pregunta, «Volver a intentarlo», «Finalizar juego» y «Enviar y salir» en la sesión 2. Lo que necesita a una persona (login real, recorrido, lip-sync, música) queda para la prueba en la PC del laboratorio (D5).

## 2. Recorrido (igual para los dos casos)

| # | Prueba | Caso 1 | Caso 4 |
| --- | --- | --- | --- |
| 1 | Login con usuario UTPL (o modo desarrollador) | — | — |
| 2 | Tutorial y pilar: se entra desde cualquier ángulo | | |
| 3 | Puerta de vidrio con E; puertas de consultorios | | |
| 4 | Letreros flotantes: aparecen al acercarse, uno a la vez, se leen sin tapar al jugador | | |
| 5 | Rótulos Consultorio 1, 2 y 3 visibles | | |
| 6 | Cámara con mouse; no atraviesa paredes | | |
| 7 | Correr con Shift y pasos según el suelo (B14) | | |
| 8 | Recorrer la planta alta y la escalera | | |
| 9 | Sala de Observación con los 7 avatares | | |
| 10 | Letrero "Iniciar simulación": botón Empezar y tecla E | | |

## 3. Simulación

| # | Prueba | Caso 1 | Caso 4 |
| --- | --- | --- | --- |
| 11 | Introducción con el texto del caso correcto (Juan / Paola) | ✅ Juan, audio «Bienvenida Caso 1» | ✅ Paola, audio «Bienvenida Caso 2» |
| 12 | Sesión 1: diálogos en orden, con nombre y audio correctos | ✅ 21 diálogos (guion de prueba) | ✅ 38 diálogos |
| 13 | Pregunta "¿Dónde se sienta?": al acertar se sientan los dos | ✅ fallando a propósito: retroalimentación y luego se sientan | ✅ idem |
| 14 | Consentimiento informado con firma tras el 7.º diálogo | ✅ | ✅ |
| 15 | Aviso "¡Atención!" en su posición (17.º diálogo en el caso 1, 28.º en el caso 4) | ✅ con «AudioAtencion» | ✅ con «AudioAtencion» |
| 16 | Caso 4: la paciente llora y deja de llorar con "Dar contención emocional" | — | ✅ deja de llorar con «Dar contención emocional» |
| 17 | Respuesta incorrecta: retroalimentación, resta puntos y deja reintentar | ⚠️ ver nota 1 | ⚠️ ver nota 1 |
| 18 | Ficha DSM: criterios (3 en el caso 1, 8 en el caso 4) y retroalimentación de cada criterio | ✅ 3 criterios | ✅ 8 criterios |
| 19 | Sesión 2: el paciente se sienta y se aplica el Inventario de Beck tras el 9.º diálogo | ✅ | ✅ |
| 20 | Beck: puntaje correcto (11 en el caso 1, 33 en el caso 4) | ✅ 11 | ✅ 33 (antes 32, ver tabla 6) |
| 21 | Categoría de depresión correcta (Mínima / Grave) | ✅ Mínima | ✅ Grave |
| 22 | Sesión 3 y diagnóstico presuntivo | ⚠️ sin pregunta de diagnóstico (B22) | ✅ «Depresión grave.» |
| 23 | Pantalla de resultado: nota, aprobado/no aprobado y desglose por criterio | ✅ 7,92 / 10 con 5 criterios | ✅ 9,64 / 10 (con el error 1, ver tabla 6) |
| 24 | "Volver a intentarlo": se repite el **mismo** caso desde la sesión 1 | | ✅ recarga el caso 4 desde el inicio |
| 25 | "Finalizar juego": vuelve al login sin errores en consola | ✅ vuelve al login; tiempo, cursor y audio normales | |
| 26 | "Enviar y salir" a mitad de una sesión: vuelve al login y guarda el intento como parcial | | ✅ en la sesión 2: vuelve al login y el intento queda «parcial», fase «Desarrollo» (ver nota 2) |

## 4. Datos y notas

| # | Prueba | Caso 1 | Caso 4 |
| --- | --- | --- | --- |
| 27 | Tools ▸ Datos ▸ Abrir carpeta de intentos: hay una fila nueva en `intentos.csv` con la nota correcta | ✅ fila con nota 7,92, avance 100 % | ✅ fila con nota y respuestas |
| 28 | `respuestas.csv` tiene cada respuesta, también las incorrectas | ✅ incluye la incorrecta con −0,25 | ✅ incluye la incorrecta con −0,25 |
| 29 | Con Firebase activo, el intento aparece en la colección `intentos` (B23) | — sin FirebaseConfig en esta PC | — sin FirebaseConfig en esta PC |
| 30 | Modo desarrollador: el intento se guarda en disco y **no** se sube | | |

## 5. Audio y lip-sync

| # | Prueba | Caso 1 | Caso 4 |
| --- | --- | --- | --- |
| 31 | Cada pregunta y cada retroalimentación suena (CatalogoAudios, B26) | ✅ Pregunta1–3 y sus retroalimentaciones | ✅ Pregunta1, 2, 5, 6, 7 y sus retroalimentaciones |
| 32 | La boca se mueve solo en el personaje que habla | | |
| 33 | La música no tapa las voces | | |

## 6. Errores encontrados

| Issue | Prueba | Caso | Descripción corta | Estado |
| --- | --- | --- | --- | --- |
| #59 | 23, 27 | 1 y 4 | Tras fallar una pregunta de la sesión 1, la pregunta siguiente no sumaba a los puntos posibles ni al avance (caso 4: sesión 1 con 3 de 4 puntos posibles, avance 87 %, nota inflada) | ✅ corregido en esta rama (`DialogosManager.ActivarBotones` cuenta por pregunta) |
| — | consola | 1 y 4 | Sin `FirebaseConfig.json` y con la API caída salen 4 errores al empezar (Firebase y API ×3). Es el aviso esperado de B18; el juego sigue con los datos locales | ℹ️ desaparece con el Firebase institucional (B23) |
| — | 20 | 4 | Las respuestas marcadas en el cuestionario de Beck de Paola suman **33**, pero el juego esperaba 32 (el valor del guion original) y daba error al escribir la suma correcta | ✅ corregido: `beck.puntajeCorrecto` = 33 y retroalimentaciones del diagnóstico. Los audios `Pregunta7R1` y `R2` todavía dicen «32» |
| #45 | 22 | 1 | El caso 1 no tiene pregunta de diagnóstico: hay audio (`Pregunta4`) pero faltan sus opciones | ⏳ depende del guion (B22) |

**Nota 2 (prueba 26).** El intento parcial se califica solo con lo que se alcanzó a responder: en la prueba quedó con 10 / 10 y «aprobado» en `intentos.csv` aunque faltaba la sesión 3. La columna `estado = parcial` lo distingue; conviene que el docente filtre por esa columna o que la nota de un parcial no cuente como aprobada.

**Nota 1 (prueba 17).** En la **sesión 1** una respuesta incorrecta muestra su retroalimentación con audio, resta puntos y la entrevista sigue sola: no se vuelve a responder. En las sesiones 2 y 3 sí se vuelve a la pregunta. Así funcionaba desde antes; los manuales dicen «puedes volver a intentarlo», hay que decidir con el docente cuál de los dos comportamientos se quiere.
