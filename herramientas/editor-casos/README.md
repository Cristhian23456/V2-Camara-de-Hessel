# Editor de casos (E3 · #67)

Prototipo de editor web para que el docente arme o modifique un caso clínico sin programar. Trabaja sobre el **paquete de caso** de E1 (`docs/casos/PAQUETE_CASO.md`).

**Cómo abrirlo:** doble clic en `index.html`. Funciona en Chrome, Edge o Firefox, sin instalar nada. Todo funciona sin conexión salvo **Firebase** y **Guardar en Firebase**.

## Qué hace

- **Nuevo caso** o **Abrir casoN.json** (por ejemplo, `Assets/StreamingAssets/Respaldo/caso4.json`).
- **Datos del caso:** paciente, motivo de consulta, textos de la introducción y la pareja de personajes de la escena.
- **Sesiones 1, 2 y 3:** agregar, ordenar y borrar diálogos, marcar los importantes y convertir un diálogo en pregunta, con 2 a 4 respuestas, la correcta, su retroalimentación y sus puntos. Cada diálogo muestra qué evento de la escena ocurre después (consentimiento, «¡Atención!», test de Beck…).
- **Ficha DSM y Beck:** criterios A1–A9 que cumple el paciente con su retroalimentación, puntaje del BDI-II (la categoría se calcula sola) y posiciones de los eventos y del llanto.
- **Revisar y vista previa:** las mismas reglas que `herramientas/casos/validar_paquetes.py` y el caso completo en orden, como lo leería el estudiante.
- **Descargar JSON:** guarda `casoN.json` listo para el juego. Abrir y descargar el caso 4 sin cambios da exactamente el mismo archivo.
- **Firebase:** inicio de sesión con correo y contraseña de un docente autorizado (colección `docentes`, ver `docs/FIREBASE.md` → *Docentes del editor*). La configuración (`projectId` y `apiKey`) se carga desde el mismo `FirebaseConfig.json` del juego; la contraseña no se guarda.
- **Guardar en Firebase:** valida el caso (no deja guardar con errores) y lo escribe en `casos/casoN` con el mismo esquema que `importar_casos.py`, en un solo lote: o se guarda todo o nada. Borra los diálogos y preguntas que ya no están.
- **Abrir caso desde Firebase:** trae `casos/casoN` para editarlo. Guardar y volver a abrir da el mismo caso.

## Cómo llega el caso al juego

**Con Firebase:** Guardar en Firebase. El juego lo usa en la siguiente partida cuando la fuente de datos es Firebase (`StreamingAssets/Config/fuente_datos.json`).

**Sin Firebase:**

1. Copiar `casoN.json` a `Assets/StreamingAssets/Respaldo/`.
2. Validar: `python herramientas/casos/validar_paquetes.py --casos N`.
3. Subirlo a Firebase: `python herramientas/firebase/importar_casos.py --clave … --casos N` (ver `docs/FIREBASE.md`).

## Lo que falta para producción

- **Casos que solo están en Firebase:** el juego sortea entre los `casoN.json` de `StreamingAssets/Respaldo` (E2). Un caso nuevo guardado solo en Firebase no entra en el sorteo hasta copiar su paquete a esa carpeta; para producción, el juego debería listar los casos de Firestore.
- **Gestión de docentes desde la web:** hoy se autorizan en la consola de Firebase (colección `docentes`).
- **Historial y bloqueo de edición:** si dos docentes guardan el mismo caso, gana el último. Faltaría una versión por guardado y un aviso de conflicto.
- **Audios:** el editor solo guarda el nombre del audio (`srcAudio`); los archivos se agregan en Unity (`Assets/Audio` y `CatalogoAudios`).
- **Hospedaje:** hoy se abre como archivo local; se puede publicar en Firebase Hosting del mismo proyecto.
- **Respuestas del paciente en el cuestionario de Beck y personajes nuevos:** siguen en la escena y los prepara el diseñador.
- **Rúbrica:** se edita en Unity (`Resources/Rubricas/RubricaCasoN.asset`); el editor solo guarda la referencia.
