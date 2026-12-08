# Limpieza del proyecto (B20 · #33)

Se borró `Assets/_Archivo_Obsoleto`: 1.454 archivos (assets y carpetas con sus `.meta`) que **nada del proyecto usa**. La carpeta `Assets` pasa de **1.558 MB a 852 MB** (−706 MB, −45 %).

## Peso antes y después

| Medida | Antes | Después |
| --- | --- | --- |
| Carpeta `Assets` en disco | 1.558 MB | 852 MB |
| `_Archivo_Obsoleto` | 707 MB | — |
| Archivos en Git LFS | 1.543 MB | 847 MB |

Medido el 2 de diciembre de 2026 con `du -sm Assets` y `git lfs ls-files -s`. El historial de git conserva los archivos: si algo hiciera falta, se recupera con `git checkout <commit anterior> -- Assets/_Archivo_Obsoleto/<ruta>`.

## Cómo se comprobó que nada lo usa

Unity enlaza los assets por **GUID** (en los `.meta`), no por ruta. Se tomaron los 829 GUID de `_Archivo_Obsoleto` y se buscaron en todos los archivos de texto del resto del proyecto: escenas (`.unity`), prefabs, materiales, controladores, animaciones, `.asset`, `.json`, scripts y todos los `.meta`, incluida la configuración de `ProjectSettings` (escenas del build).

- **Referencias encontradas: 0.**
- La carpeta no tenía scripts (`.cs`), carpetas `Resources` ni `StreamingAssets`, así que tampoco había nada cargado por ruta ni código que compilar.
- Solo las herramientas `Tools ▸ Limpieza Proyecto` y `Tools ▸ Lab Psicología` nombran la carpeta: si se vuelven a usar, la crean de nuevo.

**Falta comprobar en Unity:** abrir el proyecto, revisar que la consola no tenga errores ni referencias faltantes (*Missing*) y jugar los casos 1 y 4.

## Duplicados que quedan (no se borraron)

Fuera de `_Archivo_Obsoleto` hay 62 grupos de archivos idénticos. **No se borraron**, por dos motivos:

1. Las carpetas `*.fbm` las crea Unity al importar un FBX, y el importador puede buscar texturas **por nombre** en `Textures/` junto al modelo. Una copia con 0 referencias puede ser la que usa el modelo al reimportarse.
2. Los audios de `Resources` se cargan **por ruta** (`Resources.Load`), no por GUID: un 0 no significa que no se usen.

Hay que revisarlos en Unity con *Find References In Scene* antes de borrar. Entre paréntesis, cuántos archivos referencian cada copia por GUID:

| Copias (referencias por GUID) | Tamaño |

| --- | --- |

| `Animations/Triste/tristeF.fbm/Hair_Transparency_0_Diffuse.png` (1) · `Animations/tristeF/paciente2aa.fbm/Hair_Transparency_0_Diffuse.png` (1) | 0.9 MB |

| `Animations/Triste/tristeF.fbm/Hair_Transparency_1_Diffuse.png` (1) · `Animations/tristeF/paciente2aa.fbm/Hair_Transparency_1_Diffuse.png` (1) | 2.4 MB |

| `Animations/Triste/tristeF.fbm/Hair_Transparency_2_Diffuse.png` (1) · `Animations/tristeF/paciente2aa.fbm/Hair_Transparency_2_Diffuse.png` (1) | 0.8 MB |

| `Animations/Triste/tristeF.fbm/Hair_Transparency_Diffuse.png` (1) · `Animations/tristeF/paciente2aa.fbm/Hair_Transparency_Diffuse.png` (1) | 2.3 MB |

| `Animations/Triste/tristeF.fbm/Scalp_Transparency_Diffuse.png` (1) · `Animations/tristeF/paciente2aa.fbm/Scalp_Transparency_Diffuse.png` (1) | 0.9 MB |

| `Animations/Triste/tristeF.fbm/Slim_Jeans_Diffuse.jpg` (1) · `Animations/tristeF/paciente2aa.fbm/Slim_Jeans_Diffuse.jpg` (1) | 2.2 MB |

| `Animations/Triste/tristeF.fbm/Slim_Jeans_Normal.jpg` (1) · `Animations/tristeF/paciente2aa.fbm/Slim_Jeans_Normal.jpg` (1) | 3.6 MB |

| `Animations/Triste/tristeF.fbm/Sport_sneakers_Diffuse.jpg` (1) · `Animations/tristeF/paciente2aa.fbm/Sport_sneakers_Diffuse.jpg` (1) | 1.1 MB |

| `Animations/Triste/tristeF.fbm/Sport_sneakers_Normal.jpg` (1) · `Animations/tristeF/paciente2aa.fbm/Sport_sneakers_Normal.jpg` (1) | 1.7 MB |

| `Animations/Triste/tristeF.fbm/Std_Cornea_L_Diffuse.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Cornea_L_Diffuse.png` (1) | 0.9 MB |

| `Animations/Triste/tristeF.fbm/Std_Cornea_R_Diffuse.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Cornea_R_Diffuse.png` (1) | 1.0 MB |

| `Animations/Triste/tristeF.fbm/Std_Eye_L_Diffuse.jpg` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Eye_L_Diffuse.jpg` (1) | 0.3 MB |

| `Animations/Triste/tristeF.fbm/Std_Eye_L_Normal.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Eye_L_Normal.png` (1) | 0.1 MB |

| `Animations/Triste/tristeF.fbm/Std_Eye_Occlusion_L_Diffuse.png` (2) · `Animations/tristeF/paciente2aa.fbm/Std_Eye_Occlusion_L_Diffuse.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Eye_Occlusion_R_Diffuse.png` (1) | 0.0 MB |

| `Animations/Triste/tristeF.fbm/Std_Eye_R_Diffuse.jpg` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Eye_R_Diffuse.jpg` (1) | 0.3 MB |

| `Animations/Triste/tristeF.fbm/Std_Eye_R_Normal.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Eye_R_Normal.png` (1) | 0.1 MB |

| `Animations/Triste/tristeF.fbm/Std_Eyelash_Diffuse.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Eyelash_Diffuse.png` (1) | 1.2 MB |

| `Animations/Triste/tristeF.fbm/Std_Eyelash_Normal.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Eyelash_Normal.png` (1) | 0.1 MB |

| `Animations/Triste/tristeF.fbm/Std_Lower_Teeth_Diffuse.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Lower_Teeth_Diffuse.png` (1) | 0.5 MB |

| `Animations/Triste/tristeF.fbm/Std_Lower_Teeth_Normal.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Lower_Teeth_Normal.png` (1) | 0.6 MB |

| `Animations/Triste/tristeF.fbm/Std_Nails_Diffuse.jpg` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Nails_Diffuse.jpg` (1) | 1.1 MB |

| `Animations/Triste/tristeF.fbm/Std_Nails_Normal.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Nails_Normal.png` (1) | 1.0 MB |

| `Animations/Triste/tristeF.fbm/Std_Skin_Arm_Diffuse.jpg` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Skin_Arm_Diffuse.jpg` (1) | 1.1 MB |

| `Animations/Triste/tristeF.fbm/Std_Skin_Arm_Normal.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Skin_Arm_Normal.png` (1) | 4.5 MB |

| `Animations/Triste/tristeF.fbm/Std_Skin_Body_Diffuse.jpg` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Skin_Body_Diffuse.jpg` (1) | 1.2 MB |

| `Animations/Triste/tristeF.fbm/Std_Skin_Body_Normal.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Skin_Body_Normal.png` (1) | 4.7 MB |

| `Animations/Triste/tristeF.fbm/Std_Skin_Head_Normal.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Skin_Head_Normal.png` (1) | 4.2 MB |

| `Animations/Triste/tristeF.fbm/Std_Skin_Leg_Diffuse.jpg` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Skin_Leg_Diffuse.jpg` (1) | 1.1 MB |

| `Animations/Triste/tristeF.fbm/Std_Skin_Leg_Normal.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Skin_Leg_Normal.png` (1) | 4.3 MB |

| `Animations/Triste/tristeF.fbm/Std_Tearline_L_Diffuse.png` (2) · `Animations/tristeF/paciente2aa.fbm/Std_Tearline_L_Diffuse.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Tearline_R_Diffuse.png` (1) | 0.0 MB |

| `Animations/Triste/tristeF.fbm/Std_Tongue_Diffuse.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Tongue_Diffuse.png` (1) | 1.1 MB |

| `Animations/Triste/tristeF.fbm/Std_Tongue_Normal.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Tongue_Normal.png` (1) | 1.0 MB |

| `Animations/Triste/tristeF.fbm/Std_Upper_Teeth_Diffuse.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Upper_Teeth_Diffuse.png` (1) | 0.5 MB |

| `Animations/Triste/tristeF.fbm/Std_Upper_Teeth_Normal.png` (1) · `Animations/tristeF/paciente2aa.fbm/Std_Upper_Teeth_Normal.png` (1) | 0.6 MB |

| `Animations/Triste/tristeF.fbm/Turtleneck_sweater_Diffuse.jpg` (1) · `Animations/tristeF/paciente2aa.fbm/Turtleneck_sweater_Diffuse.jpg` (1) | 1.5 MB |

| `Animations/Triste/tristeF.fbm/Turtleneck_sweater_Normal.jpg` (1) · `Animations/tristeF/paciente2aa.fbm/Turtleneck_sweater_Normal.jpg` (1) | 2.2 MB |

| `LabPsicologia.fbx` (1) · `Models/LabPsicologia.fbx` (0) | 3.9 MB |

| `Models/LabPsicologia.fbm/Asset 4.png` (0) · `Models/LabPsicologia2.fbm/Asset 4.png` (0) · `Models/Textures/Asset 4.png` (1) · `Scenes/Asset 4.png` (2) | 0.0 MB |

| `Models/LabPsicologia.fbm/E7_ColorBase.jpg` (0) · `Models/LabPsicologia2.fbm/E7_ColorBase.jpg` (0) · `Models/Textures/E7_ColorBase.jpg` (0) · `Scenes/E7_ColorBase.jpg` (2) | 0.4 MB |

| `Models/LabPsicologia.fbm/MainText.png` (1) · `Scenes/MainText.png` (2) | 0.0 MB |

| `Models/LabPsicologia.fbm/Mural_ED7_corregido.jpeg` (0) · `Models/Textures/Mural_ED7_corregido.jpeg` (0) · `Scenes/Mural_ED7_corregido.jpeg` (2) | 0.4 MB |

| `Models/LabPsicologia.fbm/Recurso 1@3x.png` (1) · `Scenes/Recurso 1@3x.png` (2) | 0.0 MB |

| `Models/LabPsicologia.fbm/T_baldosa_posterior.jpg` (1) · `Scenes/T_baldosa_posterior.jpg` (2) | 0.4 MB |

| `Models/LabPsicologia.fbm/T_madera_roja_1024.jpg` (1) · `Models/LabPsicologia2.fbm/T_madera_roja_1024.jpg` (0) · `Models/Textures/T_madera_roja_1024.jpg` (1) · `Scenes/T_madera_roja_1024.jpg` (2) | 0.3 MB |

| `Models/LabPsicologia.fbm/piso.jpg` (0) · `Models/Textures/piso.jpg` (1) · `Scenes/piso.jpg` (2) | 0.3 MB |

| `Models/LabPsicologia.fbm/t_ED7_POSTERIOR.jpg` (0) · `Models/Textures/t_ED7_POSTERIOR.jpg` (0) · `Scenes/t_ED7_POSTERIOR.jpg` (2) | 0.1 MB |

| `Models/LabPsicologia.fbm/vereda.jpg` (0) · `Models/Textures/vereda.jpg` (1) · `Scenes/vereda.jpg` (2) | 0.1 MB |

| `Models/LabPsicologia.fbm/zinc.jpg` (0) · `Models/Textures/zinc.jpg` (0) · `Scenes/zinc.jpg` (2) | 0.0 MB |

| `Models/LabPsicologia2.fbm/Archivo.png` (0) · `Models/Textures/Archivo.png` (0) · `Models/letreos/Archivo.png` (1) · `Models/letreros.fbm/Archivo.png` (2) | 0.0 MB |

| `Models/LabPsicologia2.fbm/Consultorio.png` (0) · `Models/Textures/Consultorio.png` (0) · `Models/letreros.fbm/Consultorio.png` (1) | 0.0 MB |

| `Models/LabPsicologia2.fbm/Control.png` (0) · `Models/letreos/Control.png` (1) · `Models/letreros.fbm/Control.png` (2) | 0.0 MB |

| `Models/LabPsicologia2.fbm/Gesell.png` (0) · `Models/letreos/Gesell.png` (1) · `Models/letreros.fbm/Gesell.png` (2) | 0.0 MB |

| `Models/LabPsicologia2.fbm/Laboratorio de Psicología.png` (0) · `Models/Textures/Laboratorio de Psicología.png` (0) | 0.0 MB |

| `Models/LabPsicologia2.fbm/Laboratorio.png` (0) · `Models/letreos/Laboratorio.png` (1) · `Models/letreros.fbm/Laboratorio.png` (2) | 0.0 MB |

| `Models/LabPsicologia2.fbm/Observacion.png` (0) · `Models/letreos/Observacion.png` (1) · `Models/letreros.fbm/Observacion.png` (2) | 0.0 MB |

| `Models/etiquetas.fbm/Consultorio1.png` (0) · `Models/letreos/Consultorio1.png` (2) | 0.0 MB |

| `Models/etiquetas.fbm/Consultorio2.png` (0) · `Models/letreos/Consultorio2.png` (2) | 0.0 MB |

| `Models/etiquetas.fbm/Consultorio3.png` (0) · `Models/letreos/Consultorio3.png` (2) | 0.0 MB |

| `Resources/AudioRetroalimentacion/Pregunta4R2.mp3` (0) · `Resources/AudioRetroalimentacion/Pregunta4R3.mp3` (0) | 0.3 MB |

| `Resources/AudioRetroalimentacion/Pregunta5R2.mp3` (0) · `Resources/AudioRetroalimentacion/Pregunta5R3.mp3` (0) | 0.2 MB |

| `Resources/AudioRetroalimentacion/Pregunta7R1.mp3` (0) · `Resources/AudioRetroalimentacion/Pregunta7R3.mp3` (0) | 0.4 MB |

| `Sprites/UI/criterios.png` (1) · `Sprites/criterios.png` (0) | 0.1 MB |


## Plan para sacar los audios de `Resources`

Hoy hay unos 25 MB en `Assets/Resources` (preguntas, retroalimentación, audios adicionales y el video del tutor). Unity mete **todo** `Resources` en el build, se use o no, y los carga por una ruta escrita a mano (`srcAudio` en Firestore).

1. **Catálogo de audios.** Crear un `ScriptableObject` `CatalogoAudios` con una lista `clave → AudioClip` (la clave es el `srcAudio` actual, por ejemplo `AudiosPreguntas/Pregunta1`). Así Unity sabe qué audios se usan y avisa si falta uno.
2. **Mover los archivos** a `Assets/Audio/` (fuera de `Resources`) y asignarlos en el catálogo. Los `.meta` se mueven con ellos, así que no cambia ningún GUID.
3. **Cambiar las dos llamadas** a `Resources.Load<AudioClip>` de `DialogosManager` (preguntas y retroalimentación) por `catalogo.Obtener(srcAudio)`, que devuelve `null` con un aviso en consola si la clave no existe.
4. **Quitar los duplicados de audio**: `Pregunta4R2 = Pregunta4R3`, `Pregunta5R2 = Pregunta5R3` y `Pregunta7R1 = Pregunta7R3` son el mismo archivo. Confirmar con Psicología si es correcto o si falta grabar alguno.
5. **Dejar en `Resources`** solo lo que de verdad se carga por ruta: `Config/WebServiceConfig.json` y `BillingMode.json`.
6. Más adelante, si el contenido crece, pasar el catálogo a **Addressables** para cargar los audios bajo demanda.

Estimación: 3 h, más la prueba de los dos casos.
