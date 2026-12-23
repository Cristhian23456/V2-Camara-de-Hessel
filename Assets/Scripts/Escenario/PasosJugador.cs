using System;
using UnityEngine;

/// <summary>
/// Sonido de pasos del jugador según el suelo (#58 · B14). Va en el mismo objeto que
/// PlayerController. Da un paso cada cierta distancia recorrida (más larga al correr) y elige
/// volumen y tono según el material del suelo que tiene debajo.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PasosJugador : MonoBehaviour
{
    [Serializable]
    public class Suelo
    {
        public string nombre;
        [Tooltip("Si el nombre del material o del objeto del suelo contiene alguna de estas palabras, se usa este suelo.")]
        public string[] palabrasClave = new string[0];
        [Range(0f, 1f)] public float volumen = 0.5f;
        [Range(0.5f, 2f)] public float tono = 1f;
    }

    [SerializeField] private AudioClip[] sonidos = new AudioClip[0];
    [Tooltip("Metros entre un paso y el siguiente al caminar y al correr.")]
    [SerializeField] private float zancadaCaminar = 0.7f;
    [SerializeField] private float zancadaCorrer = 1.05f;
    [SerializeField, Range(0f, 0.3f)] private float variacionTono = 0.08f;
    [SerializeField] private LayerMask capasSuelo = ~0;

    [Tooltip("Se usa cuando ningún otro suelo coincide.")]
    [SerializeField] private Suelo sueloPorDefecto = new Suelo { nombre = "Baldosa", volumen = 0.45f, tono = 1f };
    [SerializeField] private Suelo[] suelos =
    {
        new Suelo { nombre = "Madera", palabrasClave = new[] { "madera", "wood", "parquet" }, volumen = 0.5f, tono = 0.85f },
        new Suelo { nombre = "Alfombra", palabrasClave = new[] { "alfombra", "carpet", "tela", "fabric" }, volumen = 0.2f, tono = 0.75f },
        new Suelo { nombre = "Exterior", palabrasClave = new[] { "vereda", "concreto", "cemento", "asfalto", "exterior", "piedra" }, volumen = 0.5f, tono = 0.92f },
    };

    private PlayerController jugador;
    private AudioSource fuente;
    private float recorrido;
    private int ultimo = -1;
    private Collider ultimoCollider;
    private Suelo ultimoSuelo;

    private void Awake()
    {
        jugador = GetComponent<PlayerController>();
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f; // es el propio jugador: se oye igual con cualquier cámara
    }

    private void OnDisable()
    {
        recorrido = 0f;
    }

    private void Update()
    {
        if (sonidos.Length == 0 || !jugador.enabled || !jugador.EnSuelo || jugador.VelocidadActual < 0.3f)
        {
            recorrido = Mathf.Min(recorrido, 0.25f); // al arrancar, el primer paso suena enseguida
            return;
        }

        recorrido += jugador.VelocidadActual * Time.deltaTime;
        float zancada = (jugador.Corriendo ? zancadaCorrer : zancadaCaminar) * transform.lossyScale.y;
        if (recorrido < zancada) return;
        recorrido -= zancada;

        Suelo suelo = SueloDebajo();
        int i = sonidos.Length == 1 ? 0 : (ultimo + 1 + UnityEngine.Random.Range(0, sonidos.Length - 1)) % sonidos.Length;
        ultimo = i; // nunca el mismo sonido dos veces seguidas
        fuente.pitch = suelo.tono * (1f + UnityEngine.Random.Range(-variacionTono, variacionTono));
        fuente.PlayOneShot(sonidos[i], suelo.volumen * (jugador.Corriendo ? 1.2f : 1f));
    }

    private Suelo SueloDebajo()
    {
        Vector3 origen = transform.position + Vector3.up * 0.3f;
        if (!Physics.Raycast(origen, Vector3.down, out RaycastHit hit, 1f, capasSuelo, QueryTriggerInteraction.Ignore))
            return sueloPorDefecto;
        if (hit.collider == ultimoCollider) return ultimoSuelo; // mismo suelo que el paso anterior

        ultimoCollider = hit.collider;
        ultimoSuelo = Clasificar(hit.collider);
        return ultimoSuelo;
    }

    private Suelo Clasificar(Collider c)
    {
        string texto = c.name;
        Renderer r = c.GetComponent<Renderer>();
        if (r != null)
            foreach (Material m in r.sharedMaterials)
                if (m != null) texto += " " + m.name;
        texto = texto.ToLowerInvariant();

        foreach (Suelo s in suelos)
            foreach (string palabra in s.palabrasClave)
                if (!string.IsNullOrEmpty(palabra) && texto.Contains(palabra.ToLowerInvariant())) return s;
        return sueloPorDefecto;
    }
}
