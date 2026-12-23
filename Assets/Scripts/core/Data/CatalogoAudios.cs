using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Audios de las preguntas y retroalimentaciones de los casos (#70 · B26).
/// Los JSON de los casos (y Firebase) nombran cada audio con "srcAudio", p. ej.
/// "AudiosPreguntas/Pregunta1.mp3". Antes se cargaban con Resources.Load, lo que obligaba a meter
/// TODA la carpeta Resources en el build. Ahora están en Assets/Audio y este catálogo los enlaza
/// por esa misma clave: solo entran al build los audios que figuran aquí.
/// Asset: Assets/Audio/CatalogoAudios.asset. Para un audio nuevo, agregar su clave y su clip.
/// </summary>
[CreateAssetMenu(fileName = "CatalogoAudios", menuName = "Cámara de Gesell/Catálogo de audios")]
public class CatalogoAudios : ScriptableObject
{
    [Serializable]
    public class Entrada
    {
        [Tooltip("La misma ruta que usa srcAudio, sin extensión. Ej.: AudiosPreguntas/Pregunta1")]
        public string clave;
        public AudioClip clip;
    }

    [SerializeField] private List<Entrada> audios = new List<Entrada>();

    private Dictionary<string, AudioClip> indice;

    /// <summary>Normaliza "Carpeta\Nombre.mp3" → "Carpeta/Nombre".</summary>
    public static string Clave(string srcAudio)
    {
        if (string.IsNullOrWhiteSpace(srcAudio)) return "";
        string c = srcAudio.Trim().Replace('\\', '/');
        int punto = c.LastIndexOf('.');
        if (punto > c.LastIndexOf('/')) c = c.Substring(0, punto);
        return c;
    }

    /// <summary>Devuelve el clip de un srcAudio, o null (con aviso en consola) si no está.</summary>
    public AudioClip Obtener(string srcAudio)
    {
        string clave = Clave(srcAudio);
        if (clave.Length == 0) return null;

        if (indice == null)
        {
            indice = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
            foreach (Entrada e in audios)
                if (e != null && e.clip != null && !string.IsNullOrEmpty(e.clave)) indice[Clave(e.clave)] = e.clip;
        }

        AudioClip clip;
        if (indice.TryGetValue(clave, out clip)) return clip;
        Debug.LogWarning("[CatalogoAudios] No hay audio para '" + srcAudio + "'. Agrégalo a Assets/Audio/CatalogoAudios.asset.", this);
        return null;
    }

    private void OnValidate()
    {
        indice = null;
    }
}
