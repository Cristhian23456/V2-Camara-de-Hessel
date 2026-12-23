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

## 2. Recorrido (igual para los dos casos)

| # | Prueba | Caso 1 | Caso 4 |
| --- | --- | --- | --- |
| 1 | Login con usuario UTPL (o modo desarrollador) | | |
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
| 11 | Introducción con el texto del caso correcto (Juan / Paola) | | |
| 12 | Sesión 1: diálogos en orden, con nombre y audio correctos | | |
| 13 | Pregunta "¿Dónde se sienta?": al acertar se sientan los dos | | |
| 14 | Consentimiento informado con firma tras el 7.º diálogo | | |
| 15 | Aviso "¡Atención!" en su posición (17.º diálogo en el caso 1, 28.º en el caso 4) | | |
| 16 | Caso 4: la paciente llora y deja de llorar con "Dar contención emocional" | — | |
| 17 | Respuesta incorrecta: retroalimentación, resta puntos y deja reintentar | | |
| 18 | Ficha DSM: criterios (3 en el caso 1, 8 en el caso 4) y retroalimentación de cada criterio | | |
| 19 | Sesión 2: el paciente se sienta y se aplica el Inventario de Beck tras el 9.º diálogo | | |
| 20 | Beck: puntaje correcto (11 en el caso 1, 32 en el caso 4) | | |
| 21 | Categoría de depresión correcta (Mínima / Grave) | | |
| 22 | Sesión 3 y diagnóstico presuntivo | | |
| 23 | Pantalla de resultado: nota, aprobado/no aprobado y desglose por criterio | | |
| 24 | "Volver a intentarlo": se repite el **mismo** caso desde la sesión 1 | | |
| 25 | "Finalizar juego": vuelve al login sin errores en consola | | |
| 26 | "Enviar y salir" a mitad de una sesión: vuelve al login y guarda el intento como parcial | | |

## 4. Datos y notas

| # | Prueba | Caso 1 | Caso 4 |
| --- | --- | --- | --- |
| 27 | Tools ▸ Datos ▸ Abrir carpeta de intentos: hay una fila nueva en `intentos.csv` con la nota correcta | | |
| 28 | `respuestas.csv` tiene cada respuesta, también las incorrectas | | |
| 29 | Con Firebase activo, el intento aparece en la colección `intentos` (B23) | | |
| 30 | Modo desarrollador: el intento se guarda en disco y **no** se sube | | |

## 5. Audio y lip-sync

| # | Prueba | Caso 1 | Caso 4 |
| --- | --- | --- | --- |
| 31 | Cada pregunta y cada retroalimentación suena (CatalogoAudios, B26) | | |
| 32 | La boca se mueve solo en el personaje que habla | | |
| 33 | La música no tapa las voces | | |

## 6. Errores encontrados

| Issue | Prueba | Caso | Descripción corta | Estado |
| --- | --- | --- | --- | --- |
| | | | | |
