# Caso 1 — Juan (guion, preguntas y resultados)

> **Estado: guion de prueba.** No hay video ni guion clínico del caso 1 (B22 · #45): los diálogos son de prueba para que el caso se pueda jugar de principio a fin, escritos para que coincidan con la ficha DSM y el Beck. **Las preguntas, respuestas, retroalimentaciones y audios sí son los reales** (salen de `Assets/Audio`, transcritos el 23-dic-2026), igual que la ficha DSM y el Inventario de Beck de la escena. Fuente: `Assets/StreamingAssets/Respaldo/caso1.json`.

## Datos del caso

| Dato | Valor |
| --- | --- |
| Paciente | Juan, 30 años, masculino, casado |
| Ocupación | Asistente financiero en una entidad bancaria |
| Motivo de consulta | Gran presión laboral que ha tenido un impacto negativo en su vida. |
| Terapeuta | David (`TerapeutaC1`), paciente `PacienteC1` |
| Audio de bienvenida | `Bienvenida Caso 1` |
| Rúbrica | `Assets/Resources/Rubricas/RubricaCaso1.asset` |

**Presentación del caso (pantalla de introducción):** En este entorno virtual interactivo, tendrás la oportunidad de sumergirte en el rol del psicólogo, tu objetivo principal será interactuar con pacientes virtuales que presentarán una variedad de situaciones y trastornos psicológicos. Deberás analizar sus comportamientos, respuestas y expresiones, con el fin de realizar un diagnóstico preciso. A continuación, te presentamos el caso de Juan, un paciente de 30 años, casado y asistente financiero en una entidad bancaria, asiste a consulta debido a que se encuentra experimentando una gran presión laboral la cual ha tenido un impacto negativo en su vida últimamente.

⭐ = diálogo importante (evidencia para la ficha DSM).

## Inicial (Sesión 1)

0. **David:** (Datos de prueba) Buenos días, adelante. Soy el terapeuta que lo va a atender hoy.
1. **Juan:** Buenos días, doctor. Gracias por recibirme.

   **❓ PREGUNTA `8YLueiNVSGXZ9LBFzS6r`** (audio `AudiosPreguntas/Pregunta1`): ¿En qué lugar debería sentarse el paciente?

   - ❌ **No se sientan** — _Incorrecto, el terapeuta debe invitar a sentarse al paciente para que se sienta cómodo y tener un buen rapport con él._ (`AudioRetroalimentacion/Pregunta1R1`)
   - ❌ **Lejos del terapeuta** — _Incorrecto, el paciente se sentirá incómodo y se cohibirá al responder las preguntas del terapeuta._ (`AudioRetroalimentacion/Pregunta1R2`)
   - ✅ **Frente al terapeuta** — _Correcto, debido a que el terapeuta tendrá mejor contacto visual y accesibilidad al lenguaje no verbal del paciente._ (`AudioRetroalimentacion/Pregunta1R3`)
   - ❌ **A lado del terapeuta** — _Incorrecto, el terapeuta no tendrá buena comunicación y contacto visual con el paciente, lo cual dificultaría la sesión._ (`AudioRetroalimentacion/Pregunta1R4`)

2. **David:** Tome asiento, por favor. ¿Cómo prefiere que lo llame?
3. **David:** Antes de seguir, hay algo importante que debo comentarle.

   **❓ PREGUNTA `c1-p2`** (audio `AudiosPreguntas/Pregunta2`): Antes de continuar con la entrevista, ¿Qué debe realizar el terapeuta?

   - ❌ **Pasar directamente a las preguntas** — _Incorrecto, antes de iniciar con las preguntas al paciente se le debe dar a conocer aspectos como la confidencialidad y establecer la confianza del paciente._ (`AudioRetroalimentacion/Pregunta2R1`)
   - ❌ **Agendar la próxima sesión** — _Incorrecto, esto se debe realizar al final de la sesión, una vez que se conozca el motivo de consulta del paciente y la información general de su caso._ (`AudioRetroalimentacion/Pregunta2R2`)
   - ❌ **Responder dudas que tenga el paciente** — _Incorrecto, aún no se han dado a conocer indicaciones al paciente, por lo cual no hay dudas que responder; antes de ello se debe comentar sobre la confidencialidad._ (`AudioRetroalimentacion/Pregunta2R3`)
   - ✅ **Dar a conocer aspectos relacionados a la confidencialidad** — _Correcto, en este espacio el psicólogo debe hacer énfasis en las garantías para que la información del paciente sea protegida y brindar seguridad sobre los datos personales, preservando intacto el secreto profesional._ (`AudioRetroalimentacion/Pregunta2R4`)

4. **Juan:** Puede llamarme por mi nombre, está bien.
5. **David:** Antes de empezar, le voy a explicar cómo trabajaremos y le entregaré un consentimiento informado.
6. **Juan:** De acuerdo. — _📝 firma del consentimiento_
7. **David:** Gracias. Ahora sí, cuénteme, ¿qué lo trae por aquí?
8. **Juan:** Últimamente me siento desanimado casi todos los días.  ⭐
9. **David:** ¿Desde cuándo nota que se siente así?
10. **Juan:** Desde hace unos tres meses, más o menos.
11. **Juan:** Empezó cuando me subieron las metas en el banco y no he podido manejar toda la presión.
12. **David:** ¿Ha notado cambios en las actividades que disfrutaba?
13. **Juan:** Ya no tengo ganas de hacer lo que antes me gustaba.  ⭐
14. **David:** ¿Y cómo ha estado su energía durante el día?
15. **Juan:** Me siento cansado todo el tiempo.  ⭐
16. **David:** Entiendo. ¿Puede contarme un poco más? — _⚠️ aviso «¡Atención!»_
17. **Juan:** Sí... a veces me cuesta explicarlo.
18. **David:** ¿Cómo está afectando esto a su vida en casa y en el trabajo?
19. **Juan:** Llego agotado, discuto más con mi esposa y siento que ya no rindo como antes.
20. **David:** Gracias por compartirlo. Hagamos una pausa breve y luego continuamos.

   **❓ PREGUNTA `c1-p3`** (audio `AudiosPreguntas/Pregunta3`): En esta primera fase de la entrevista, desde tu punto de vista, ¿qué información relevante le falta recabar al terapeuta?

   - ❌ **Antecedentes no patológicos, Antecedentes judiciales, Antecedentes biológicos** — _Incorrecto, este tipo de información no es relevante para la historia clínica psicológica del paciente._ (`AudioRetroalimentacion/Pregunta3R2`)
   - ❌ **Situación Socioeconómica, Información relacionada al lugar donde vive, Antecedentes de su entorno social** — _Incorrecto, estos datos no son relevantes para la historia clínica psicológica del paciente._ (`AudioRetroalimentacion/Pregunta3R3`)
   - ✅ **Exámenes neurofisiológicos, Antecedentes familiares, Historial prenatal.** — _Correcto, mediante esta información proporcionada por el paciente se podría descartar lesiones durante el embarazo de la madre o daños físicos como lesiones cerebrales. Además, se podría descartar el padecimiento de algún trastorno psicológico en su familia._ (`AudioRetroalimentacion/Pregunta3R1`)


## Desarrollo (Sesión 2)

0. **David:** (Datos de prueba) Continuemos. Pase y tome asiento, por favor.
1. **Juan:** Gracias. — _🪑 el paciente se sienta_
2. **David:** ¿Cómo ha estado su sueño en las últimas semanas?
3. **Juan:** Duermo bien, eso no ha cambiado.
4. **David:** Entiendo. Revisemos ahora otros aspectos de su día a día.
5. **David:** ¿Y su apetito?
6. **Juan:** Normal, como igual que siempre.
7. **David:** Le voy a pedir que complete un cuestionario breve.
8. **Juan:** Está bien. — _📋 se aplica el Inventario de Beck_
9. **David:** Gracias. ¿Le cuesta concentrarse en sus actividades?
10. **Juan:** No mucho, puedo concentrarme en mis tareas. Lo que siento es cansancio y desánimo.
11. **David:** Entiendo. Revisaremos sus respuestas juntos.

## Final (Sesión 3)

0. **David:** (Datos de prueba) Hemos llegado al final de la sesión de hoy.
1. **Juan:** Gracias por escucharme. — _🪑 el paciente se sienta_
2. **David:** Con lo que conversamos, le propongo continuar con sesiones semanales.
3. **Juan:** Me parece bien.
4. **David:** Nos vemos la próxima semana. Cuídese mucho.

## Ficha de criterios DSM-5-TR (sesión 1)

Respuesta correcta: **3 de 9** criterios se marcan «Sí» (1, 2 y 6).

| Criterio | ¿Lo cumple? | Retroalimentación |
| --- | --- | --- |
| 1 | Sí | el paciente durante la entrevista mencionó que se ha sentido desanimado regularmente por no poder manejar todo por su cuenta. |
| 2 | Sí | el paciente mencionó que ha perdido el interés en las actividades que solía realizar. |
| 3 | No | el paciente durante la entrevista no mencionó algún síntoma relacionado con la pérdida de peso. |
| 4 | No | el paciente durante la entrevista no mencionó algún síntoma relacionado con problemas de sueño. |
| 5 | No | el paciente durante la entrevista no mencionó algún síntoma relacionado con problemas psicomotores. |
| 6 | Sí | el paciente manifestó que se ha sentido exhausto y frustrado. |
| 7 | No | el paciente durante la entrevista no mencionó algún síntoma relacionado con sentimientos de culpabilidad. |
| 8 | No | el paciente durante la entrevista no mencionó algún síntoma relacionado con su concentración. |
| 9 | No | el paciente durante la entrevista no mencionó algún síntoma relacionado con intentos suicidas. |

## Inventario de Depresión de Beck (BDI-II, sesión 2)

Respuestas que el paciente marcó en el cuestionario de la escena (`panelBeck` → `containerPreguntasCaso1`, con los cambios que hace `SampleScene` sobre el prefab):

| Ítem | Respuesta marcada | Puntos |
| --- | --- | --- |
| 1. Tristeza | 1 Me siento triste gran parte del tiempo | 1 |
| 2. Pesimismo | 0 No estoy desalentado respecto del mi futuro. | 0 |
| 3. Fracaso | 0 No me siento como un fracasado. | 0 |
| 4. Pérdida de Placer | 1 No disfruto tanto de las cosas como solía hacerlo. | 1 |
| 5. Sentimientos de Culpa | 1 Me siento culpable respecto de varias cosas que he hecho o que debería haber hecho. | 1 |
| 6. Sentimientos de Castigo | 0 No siento que este siendo castigado | 0 |
| 7. Disconformidad con uno mismo. | 2 Estoy decepcionado conmigo mismo. | 2 |
| 8. Autocrítica | 1 Estoy más crítico conmigo mismo de lo que solía estarlo | 1 |
| 9. Pensamientos o Deseos Suicidas | 0 No tengo ningún pensamiento de matarme. | 0 |
| 10. Llanto | 1 Lloro más de lo que solía hacerlo | 1 |
| 11. Agitación | 0 No estoy más inquieto o tenso que lo habitual. | 0 |
| 12. Pérdida de Interés | 1 Estoy menos interesado que antes en otras personas o cosas. | 1 |
| 13. Indecisión | 1 Me resulta más difícil que de costumbre tomar decisiones | 1 |
| 14. Desvalorización | 0 No siento que yo no sea valioso | 0 |
| 15. Pérdida de Energía | 1 Tengo menos energía que la que solía tener. | 1 |
| 16. Cambios en los Hábitos de Sueño | 0 No he experimentado ningún cambio en mis hábitos de sueño. | 0 |
| 17. Irritabilidad | 1 Estoy más irritable que lo habitual. | 1 |
| 18. Cambios en el Apetito | 0 No he experimentado ningún cambio en mi apetito. | 0 |
| 19. Dificultad de Concentración | 0 Puedo concentrarme tan bien como siempre. | 0 |
| 20. Cansancio o Fatiga | 0 No estoy más cansado o fatigado que lo habitual. | 0 |
| 21. Pérdida de Interés en el Sexo | 0 No he notado ningún cambio reciente en mi interés por el sexo. | 0 |
| | **Total** | **11** |

**Fichas y resultados:**

- Criterios DSM-5-TR: 3 de 9 se marcan «Sí» (1 ánimo deprimido, 2 pérdida de interés, 6 fatiga).
- Beck (BDI-2): 11 puntos (1+0+0+1+1+0+2+1+0+1+0+1+1+0+1+0+1+0+0+0+0).
- Categoría: **Mínima**. Rangos: Mínima 0–13, Leve 14–19, Moderada 20–28, Grave 29–63.
- El paquete espera `beck.puntajeCorrecto = 11` y `categoriaCorrecta = 0` (Mínima): cuadra con las marcas.
- Ojo para quien edite la escena: en el prefab `panelBeck` el ítem 12 trae por error las opciones del ítem 11 (Agitación) con el 0 marcado (sumaría 10); `SampleScene` lo corrige con overrides. No hay que aplicar ni revertir esos overrides del prefab sin revisarlo.

## Sesión 3 y diagnóstico

- El caso 1 todavía **no tiene la pregunta de diagnóstico presuntivo**. Existe su audio (`AudiosPreguntas/Pregunta4`, con retroalimentaciones `Pregunta4R1–R3`): dice que se cumplen 3 de 9 criterios y que el Beck da 11, pero faltan las opciones de respuesta y cuál es la correcta.
- Por eso su nota tiene 4 criterios en lugar de 5 (preguntas de la sesión 1, ficha DSM, puntaje de Beck y categoría).

## Pendiente de pedir al docente (B22 · #45)

- El guion real de las tres sesiones de Juan (o una grabación de una partida).
- Las opciones de la pregunta de diagnóstico y cuál es la correcta (el audio `Pregunta4` ya existe).
- Confirmar las opciones de la pregunta de información faltante: se copiaron del caso 4 porque su retroalimentación grabada es la misma.
- El texto completo de los 9 criterios del DSM y el valor de `calificacion` de cada pregunta.
