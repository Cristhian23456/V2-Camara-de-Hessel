# Presentación y entrega del simulador (B16 · D5 · #9)

Guion para presentar el simulador al tutor (Mgtr. Daniel Granda) y al docente de Psicología, y lista de lo que se entrega. Duración sugerida: **20 minutos** (12 de demo, 8 de preguntas).

## 1. Antes de la reunión (la noche anterior o 1 hora antes)

- [ ] `main` actualizado en la PC de la demo (`git pull`) y Unity abierto **sin errores en consola**.
- [ ] Build de Windows generado desde `main` (ver D5) y probado una vez de principio a fin.
- [ ] **Fuente de datos:** si hay internet y `FirebaseConfig.json`, `fuente_datos.json` en `firebase`; si no, el juego entra solo en **modo sin conexión** con los datos locales (sale el aviso en pantalla, la nota se guarda igual).
- [ ] Audífonos o parlantes probados: los diálogos y las retroalimentaciones tienen voz.
- [ ] Carpeta de intentos vacía (Tools ▸ Datos ▸ Abrir carpeta de intentos) para mostrar el intento nuevo.
- [ ] Abiertos en el navegador: el repositorio, el tablero de issues y el editor de casos (`herramientas/editor-casos/index.html`).
- [ ] Los tres manuales a mano: usuario (`docs/manuales/Manual_de_Usuario.pdf`), docente (`docs/MANUAL_TUTOR_DOCENTE.md`) y programador (`docs/MANUAL_PROGRAMADOR.md`).

## 2. Guion de la demo (12 min)

| Min | Quién | Qué se muestra | Issues |
| --- | --- | --- | --- |
| 0–1 | Cristhian | Qué es el simulador y qué se pidió en el practicum: terminar, corregir, documentar y entregar | — |
| 1–3 | Johan | Recorrido de bienvenida (saltar con Espacio), pilar dorado, puerta de vidrio con **E**, letreros flotantes, rótulos de las salas, escalera y planta alta, Sala de Observación con público, correr con **Shift** y pasos | B04–B09, B12, B14 |
| 3–4 | Johan | Letrero **«Iniciar simulación»** → presentación del caso | B07 |
| 4–8 | Cristhian | **Sesión 1** del caso 4: pregunta de dónde se sienta la paciente (responder **mal** una vez para mostrar la retroalimentación con audio y que igual se sientan), consentimiento con firma, aviso **«¡Atención!»**, llanto y contención emocional, ficha DSM con retroalimentación por criterio | B22, B11, fix #85 |
| 8–9 | Cristhian | **Sesión 2**: Inventario de Beck (puntaje) y categoría; **Sesión 3**: diagnóstico (se puede acelerar con el modo desarrollador) | B11 |
| 9–10 | Cristhian | **Pantalla de resultado**: nota sobre 10, desglose por criterio y **Volver a intentarlo** (mismo caso) / **Finalizar juego** | B10, B11, B19 |
| 10–11 | Johan | El intento guardado: `intentos.csv` y, con Firebase, la colección `intentos` | B10, B23 |
| 11–12 | Cristhian | **Editor web de casos**: abrir `caso4.json`, cambiar una retroalimentación, revisar, guardar (descarga o Firebase con cuenta de docente) | E1–E3 |

**Si algo falla en vivo:** decir qué se esperaba, pasar al siguiente punto y mostrarlo luego en el video o las capturas de `docs/img`. Con el **modo desarrollador** (Tools ▸ Desarrollo) se salta el login y se juega con los datos locales.

## 3. Lo que se entrega

| Entregable | Dónde | Estado |
| --- | --- | --- |
| Repositorio con todo el código, LFS y la historia de PR | github.com/Cristhian23456/V2-Camara-de-Hessel | ✅ |
| Build de Windows con número de versión (`v1.0`) | Release de GitHub `v1.0` | D5 |
| Manual de usuario (estudiantes), MD y PDF | `docs/MANUAL_USUARIO.md`, `docs/manuales/Manual_de_Usuario.pdf` | ✅ (#84, #90) |
| Manual del tutor y del docente | `docs/MANUAL_TUTOR_DOCENTE.md` | ✅ (#83) |
| Manual del programador | `docs/MANUAL_PROGRAMADOR.md` (+ PDF en D1) | D1 · Johan |
| Casos 1 y 4 como paquetes de datos | `Assets/StreamingAssets/Respaldo/caso1.json`, `caso4.json` | ✅ (caso 1 con guion de prueba) |
| Editor web de casos | `herramientas/editor-casos/` | ✅ prototipo (E3) |
| Lista de pruebas y resultados | `docs/qa/QA_CASOS.md` | B15 |

## 4. Estado de las dependencias externas (B25 · #65)

| Dependencia | Estado | Qué se pide en la reunión |
| --- | --- | --- |
| Cuenta institucional para Firebase (B23) | El proyecto y el script de verificación están listos; falta crear el proyecto con la cuenta de la UTPL | Quién crea el proyecto y con qué correo |
| Guion del caso 1, Juan (B22) | No hay video ni guion: el caso 1 usa diálogos de prueba con las preguntas reales que tienen audio | El guion o una grabación de partida; si no, aprobar que se entregue así |
| Retroalimentaciones y puntajes (B11) | Las retroalimentaciones del caso 4 ya salen de sus audios; los puntos por pregunta son 1 (provisional) y la rúbrica pesa los criterios | Confirmar los puntos y las opciones del diagnóstico del caso 1 |
| Token expuesto del login (#14) | Cerrado en el repositorio | Que el servicio de campus3d cambie el token |
| Gafas de realidad virtual (E4) | Fuera del alcance de esta entrega (issue cerrado) | — |
| Feria de proyectos (D4) | Fuera del alcance de esta entrega (issue cerrado) | — |

## 5. Preguntas que pueden hacer

- **¿Funciona sin internet?** Sí: si el servidor no responde, usa la copia del caso guardada en la PC y lo avisa; la nota se guarda en `intentos.csv`.
- **¿Cómo se agrega un caso nuevo?** Con el editor web: se arma el caso, se valida y se guarda (archivo o Firebase). Los personajes de la escena se reutilizan.
- **¿Quién ve las notas?** El docente, en `intentos.csv` de cada PC o en la colección `intentos` de Firebase. El juego no puede leer los intentos de otros.
- **¿Qué falta para producción?** Cuenta institucional de Firebase, guion real del caso 1, prueba en las PC del laboratorio (60 FPS) y, si se quiere, gafas de RV.

## 6. Después de la reunión

1. Anotar el acta (decisiones y pendientes) como comentario en **#49 (B16)** y en **#74 (D5)**.
2. Anotar las respuestas de las dependencias en **#65 (B25)**.
3. Corregir lo que salga, generar el build final y publicar la release `v1.0` (D5) antes del 5 de enero.
