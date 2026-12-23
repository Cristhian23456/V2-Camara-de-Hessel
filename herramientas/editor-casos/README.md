# Editor de casos (E3 · #67)

Prototipo de editor web para que el docente arme o modifique un caso clínico sin programar. Trabaja sobre el **paquete de caso** de E1 (`docs/casos/PAQUETE_CASO.md`).

**Cómo abrirlo:** doble clic en `index.html`. Funciona en Chrome, Edge o Firefox, sin instalar nada y sin conexión. No sube nada a internet.

## Qué hace

- **Nuevo caso** o **Abrir casoN.json** (por ejemplo, `Assets/StreamingAssets/Respaldo/caso4.json`).
- **Datos del caso:** paciente, motivo de consulta, textos de la introducción y la pareja de personajes de la escena.
- **Sesiones 1, 2 y 3:** agregar, ordenar y borrar diálogos, marcar los importantes y convertir un diálogo en pregunta, con 2 a 4 respuestas, la correcta, su retroalimentación y sus puntos. Cada diálogo muestra qué evento de la escena ocurre después (consentimiento, «¡Atención!», test de Beck…).
- **Ficha DSM y Beck:** criterios A1–A9 que cumple el paciente con su retroalimentación, puntaje del BDI-II (la categoría se calcula sola) y posiciones de los eventos y del llanto.
- **Revisar y vista previa:** las mismas reglas que `herramientas/casos/validar_paquetes.py` y el caso completo en orden, como lo leería el estudiante.
- **Descargar JSON:** guarda `casoN.json` listo para el juego. Abrir y descargar el caso 4 sin cambios da exactamente el mismo archivo.

## Cómo llega el caso al juego

1. Copiar `casoN.json` a `Assets/StreamingAssets/Respaldo/`.
2. Validar: `python herramientas/casos/validar_paquetes.py --casos N`.
3. Subirlo a Firebase: `python herramientas/firebase/importar_casos.py --clave … --casos N` (ver `docs/FIREBASE.md`).

## Lo que falta para producción

- **Guardar directo en Firebase con inicio de sesión** de cuentas autorizadas. Depende del proyecto institucional (B23) y de agregar a `firestore.rules` permiso de escritura para docentes.
- **Jugar un caso que no sea 1 ni 4:** el juego todavía sortea entre 1 y 4 y tiene lógica por caso en el código. Lo resuelve E2 (#66).
- **Respuestas del paciente en el cuestionario de Beck y personajes nuevos:** siguen en la escena y los prepara el diseñador.
- **Rúbrica:** se edita en Unity (`Resources/Rubricas/RubricaCasoN.asset`); el editor solo guarda la referencia.
