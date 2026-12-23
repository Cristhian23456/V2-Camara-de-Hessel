# Manual del tutor y del docente

**Simulador de realidad virtual «Cámara de Gesell» · XRLab UTPL**
Versión de diciembre de 2026 · D3 (#69)

Este manual es para el docente de Psicología que usa el simulador en clase y para el tutor del proyecto. Explica cómo está organizado un caso, cómo ver las notas, cómo ajustar la calificación y cómo crear o modificar un caso sin programar.

---

## 1. Qué es el simulador

El estudiante recorre una réplica 3D del laboratorio de psicología y, desde la sala de control, conduce una entrevista clínica con un paciente virtual. El caso tiene tres sesiones. Al final, el juego muestra la nota con retroalimentación y la guarda.

| Sesión | Qué hace el estudiante | Qué se califica |
| --- | --- | --- |
| **1 · Entrevista inicial** | Sigue la entrevista y responde preguntas sobre el encuadre: ubicación, confidencialidad, contención emocional… Al final llena la **ficha de criterios DSM-5-TR**. | Preguntas de la sesión 1 y ficha DSM |
| **2 · Aplicación de reactivos** | El paciente responde el **Inventario de Depresión de Beck (BDI-II)** y el estudiante lo califica. | Puntaje de Beck |
| **3 · Devolución** | Elige la **categoría de depresión** y el **diagnóstico presuntivo**, y la entrevista se cierra. | Categoría de Beck y diagnóstico |

**Casos disponibles:**

| Caso | Paciente | Diagnóstico esperado | Estado |
| --- | --- | --- | --- |
| 1 | Juan, 30 años, asistente financiero, presión laboral | 3 criterios DSM · Beck 11 (Mínima) | Diálogos de prueba: falta el guion real |
| 4 | Paola, 33 años, gestora de marca, desesperación | 8 criterios DSM · Beck 32 (Grave) · Depresión grave | Completo |

El caso de cada partida se elige al azar entre los disponibles. "Volver a intentarlo" repite el mismo caso.

### Modos de juego

- **Simulador:** práctica libre.
- **Evaluación:** el mismo recorrido; la nota cuenta como evaluación. En los dos modos se guarda el intento.

---

## 2. Ver y exportar las notas

Cada partida queda guardada como un **intento**: estudiante, caso, fecha y hora de inicio y fin, duración, nota sobre 10, si aprobó, el desglose por criterio y cada respuesta. Nunca se guarda la contraseña.

### 2.1 En la computadora del laboratorio

En cada computadora, los intentos quedan en:

```
C:\Users\<usuario de Windows>\AppData\LocalLow\DefaultCompany\Lab_psicologia\Intentos\
```

| Archivo | Contenido | Para qué |
| --- | --- | --- |
| `intentos.csv` | Un intento por fila: usuario, nombre, caso, modo, estado, inicio, fin, duración en minutos, nota, aprobado, puntos, avance, respuestas correctas | Abrir en Excel y calificar |
| `respuestas.csv` | Una fila por cada respuesta: pregunta, respuesta elegida, si era correcta, puntos y número de intento | Ver en qué se equivocó cada estudiante |
| `intentos.json` | Lo mismo, completo | Respaldo; no hace falta abrirlo |

Los CSV se abren con doble clic en Excel en español (separador `;`, coma decimal). Para unir varias computadoras, copia sus `intentos.csv` y pega las filas en una sola hoja.

> **Estado del intento:** `completado` si terminó el caso, `parcial` si eligió "Enviar y salir" a mitad, `en curso` si cerró el juego sin terminar. Para calificar, usa los `completado`.

### 2.2 En Firebase (todas las computadoras juntas)

Cuando el proyecto Firebase institucional esté configurado (B23), cada intento terminado se sube también a la colección **`intentos`**. Para verlos:

1. Entra a [console.firebase.google.com](https://console.firebase.google.com) con la cuenta institucional.
2. Abre el proyecto del simulador → **Firestore Database** → colección `intentos`.
3. Cada documento es un intento, con los mismos datos del CSV.

Si no hay internet, el intento se queda en la computadora y se sube solo la próxima vez que haya conexión. Las partidas hechas en modo desarrollador no se suben.

---

## 3. Ajustar la calificación (rúbrica)

La nota se calcula con una **rúbrica por caso**, editable en Unity sin programar.

1. Abre el proyecto en Unity y busca `Assets/Resources/Rubricas/RubricaCaso4.asset` (o `RubricaCaso1`).
2. En el **Inspector** se ven:

| Campo | Qué es | Valor actual |
| --- | --- | --- |
| Nota máxima | Escala de la nota | 10 |
| Nota de aprobación | Mínimo para aprobar | 7 |
| Umbral alto / bajo | Logro (0 a 1) que decide qué retroalimentación ve el estudiante | 0,8 y 0,5 |
| Criterios | Preguntas de la sesión 1, ficha DSM, Beck, categoría de Beck y diagnóstico | 5 |
| Peso de cada criterio | Importancia relativa | 0 en todos |
| Retroalimentación alta, media y baja | Mensaje según cómo le fue en ese criterio | Redactados para cada caso |
| Mensajes generales | Texto de aprobado y de no aprobado | — |

**Cómo se calcula la nota:**

- **Todos los pesos en 0 (como ahora):** la nota es *10 × puntos obtenidos / puntos posibles*. Cada error resta una parte del valor de la pregunta.
- **Con pesos:** la nota es el promedio ponderado del logro de cada criterio. Por ejemplo, con pesos 2, 1, 1, 1 y 1, las preguntas de la sesión 1 valen el doble que el resto.

Para comprobar un cambio sin jugar: **Tools ▸ Datos ▸ Probar rúbricas** muestra en la consola la nota de un intento aprobado y de uno reprobado.

---

## 4. Crear o modificar un caso

Un caso es un solo archivo, `casoN.json`, el **paquete de caso**. Lleva los datos del paciente, los diálogos de las tres sesiones, las preguntas con sus respuestas y retroalimentación, la ficha DSM, el puntaje de Beck y los eventos de la escena.

### 4.1 Con el editor web (recomendado)

1. Abre `herramientas/editor-casos/index.html` con doble clic. Se abre en el navegador, sin instalar nada y sin conexión.
2. **Nuevo caso** o **Abrir casoN.json** (los actuales están en `Assets/StreamingAssets/Respaldo/`).

![Datos del caso](img/editor_datos.png)

3. **Datos del caso:** paciente, motivo de consulta y textos que el estudiante ve antes de empezar.
4. **Sesión 1, 2 y 3:** escribe los diálogos en orden. Para convertir un diálogo en pregunta, marca *"Después de este diálogo, el estudiante responde una pregunta"* y llena la pregunta, de 2 a 4 respuestas, la correcta, la retroalimentación de cada una y los puntos.

![Sesión con una pregunta](img/editor_sesion.png)

   - **Importante:** el estudiante debe pulsar "Siguiente" para avanzar (úsalo en los síntomas clave).
   - **Etiquetas "Después: …":** muestran dónde ocurre un evento de la escena (consentimiento, «¡Atención!», test de Beck). En esos diálogos no puede haber una pregunta.

5. **Ficha DSM y Beck:** marca los criterios A1–A9 que el paciente cumple y escribe por qué (lo verá el estudiante al terminar la ficha). Escribe el puntaje de Beck; la categoría se calcula sola.

![Ficha DSM y Beck](img/editor_ficha.png)

6. **Revisar y vista previa:** corrige lo que salga en rojo. Los avisos en amarillo, como una retroalimentación vacía, no impiden usar el caso.

![Revisión](img/editor_revisar.png)

7. **Guardar en Firebase** (con conexión): pulsa **Firebase**, carga el `FirebaseConfig.json` que te da el equipo técnico, escribe tu correo y contraseña de docente e **Iniciar sesión**. Después, **Guardar en Firebase** reemplaza el caso en la base y el juego lo usa en la siguiente partida. Solo funciona con cuentas autorizadas (ver `docs/FIREBASE.md` → *Docentes del editor*). Con **Abrir caso desde Firebase** traes el caso que está en la base para modificarlo.

![Inicio de sesión en Firebase](img/editor_firebase.png)

   Sin conexión o sin cuenta: **Descargar JSON** y entrega el archivo al equipo técnico (paso 4.2).

### 4.2 Cargar el caso en el juego (equipo técnico)

1. Copiar `casoN.json` a `Assets/StreamingAssets/Respaldo/`.
2. Validar: `python herramientas/casos/validar_paquetes.py --casos N`.
3. Subir a Firebase: `python herramientas/firebase/importar_casos.py --clave <clave.json> --casos N` (ver `docs/FIREBASE.md`).
4. Crear su rúbrica: duplicar `RubricaCaso4.asset` como `RubricaCasoN.asset` y ajustar las retroalimentaciones.

> **Límite actual:** el juego sortea entre los paquetes `casoN.json` que hay en `Assets/StreamingAssets/Respaldo/` (E2 · #66). Un caso que solo está en Firebase todavía no entra en el sorteo: para un caso nuevo, copia también su `casoN.json` a esa carpeta antes del build. Los personajes y las respuestas del paciente en el cuestionario de Beck siguen preparados en la escena.

### 4.3 Modificar un caso existente

Abre su `casoN.json` en el editor, cambia lo necesario, descárgalo y repite 4.2. Se puede volver a importar las veces que haga falta: el importador reemplaza el caso, no lo duplica.

En los casos 1 y 4, **no cambies** los ids de pregunta `8YLueiNVSGXZ9LBFzS6r` (dónde se sienta el paciente) y `OWCRdkqf2t37Y4hrXtXl` (contención emocional), ni el texto exacto del diálogo del llanto. El juego los usa para las animaciones; el editor avisa si dejan de coincidir.

---

## 5. Preguntas frecuentes

**El juego dice "Modo sin conexión". ¿Las notas se pierden?**
No. Se usa la copia del caso guardada en la computadora y la nota se guarda igual. Se sube a Firebase cuando vuelva la conexión.

**Un estudiante cerró el juego a mitad del caso.**
Su intento queda `en curso` o `parcial`. Puede empezar de nuevo; se crea otro intento.

**¿Cómo sé qué preguntas fallan más?**
Abre `respuestas.csv` en Excel, filtra `correcta = No` y haz una tabla dinámica por `pregunta`.

**¿Puedo cambiar la nota mínima a 6?**
Sí: en la rúbrica de cada caso, campo *Nota de aprobación*.

**El juego no carga los diálogos.**
Revisa la conexión. Si persiste, el equipo técnico puede poner `"fuente": "local"` en `StreamingAssets/Config/fuente_datos.json` para usar los datos locales.

---

## 6. Contacto

| Rol | Persona |
| --- | --- |
| Desarrollo (datos, calificación, casos, editor) | Cristhian Quizhpe · GitHub `Cristhian23456` |
| Desarrollo (escena, cámara, Firebase, avatares) | Johan · GitHub `JohanW23M` |
| Tutor del proyecto | Mgtr. Daniel Roberto Granda Vélez |
| Repositorio | https://github.com/Cristhian23456/V2-Camara-de-Hessel |
