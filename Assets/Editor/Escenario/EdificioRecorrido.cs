using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Herramientas para recorrer todo el edificio (#32 · B09). Menú Tools ▸ Escenario ▸ Edificio.
///
/// El edificio (LabPsicologia1.fbx) trae MeshColliders generados al importar y sus mallas
/// tienen nombres genéricos (Cube.003, Plane.012…), así que las escaleras se detectan por su
/// FORMA: se lanzan rayos hacia abajo sobre cada collider y se busca una superficie que sube
/// en escalones regulares (10–25 cm) a lo largo de un eje.
///
/// 1. Diagnosticar (solo lectura): lista escaleras detectadas, paredes del tutorial que las
///    tapan y ajustes del CharacterController. Escribe el informe en la consola.
/// 2. Crear rampas en las escaleras: un BoxCollider invisible inclinado sobre las narices de
///    los escalones, para que el CharacterController suba y baje sin trabarse.
/// 3. Desactivar paredes del tutorial que bloquean escaleras (Paredes_Tutorial, "Cube (1)").
/// PlayerController agrega solo RescateCaida (vuelve al último punto seguro si cae por un hueco).
/// Todo con Undo. Después hay que guardar la escena y probar en Play.
/// </summary>
public static class EdificioRecorrido
{
    private const string MENU = "Tools/Escenario/Edificio/";
    private const string PREFIJO_RAMPA = "RampaEscalera_";
    private const string RAIZ_RAMPAS = "RampasEscaleras";

    private const float ESCALON_MIN = 0.10f;
    private const float ESCALON_MAX = 0.25f;
    private const int MUESTRAS = 28;

    private class Escalera
    {
        public Collider collider;
        public Vector3 inicio;     // borde bajo (sobre la nariz del primer escalón)
        public Vector3 fin;        // borde alto
        public float ancho;
        public float escalon;
        public int escalones;
        public Vector3 ejeTransversal;
        public Bounds bounds;
        public float Pendiente => Mathf.Atan2(fin.y - inicio.y, Vector3.Distance(new Vector3(inicio.x, 0, inicio.z), new Vector3(fin.x, 0, fin.z))) * Mathf.Rad2Deg;
    }

    // ------------------------------------------------------------------
    [MenuItem(MENU + "1. Diagnosticar recorrido (solo lectura)", priority = 1)]
    public static void Diagnosticar()
    {
        Scene escena = SceneManager.GetActiveScene();
        List<Escalera> escaleras = DetectarEscaleras(escena);
        var sb = new StringBuilder();
        sb.AppendLine($"[EdificioRecorrido] Diagnóstico de {escena.name}");
        sb.AppendLine($"Escaleras detectadas: {escaleras.Count}");
        foreach (Escalera e in escaleras)
            sb.AppendLine($"  • {Ruta(e.collider.transform)} — {e.escalones} escalones de ~{e.escalon * 100f:0} cm, " +
                          $"sube {e.fin.y - e.inicio.y + e.escalon:0.00} m, pendiente {e.Pendiente:0}°, ancho {e.ancho:0.00} m");

        List<GameObject> bloqueos = ParedesQueBloquean(escena, escaleras);
        sb.AppendLine($"Paredes del tutorial que tapan una escalera: {bloqueos.Count}");
        foreach (GameObject g in bloqueos) sb.AppendLine($"  • {Ruta(g.transform)}");

        PlayerController jugador = BuscarJugador(escena);
        if (jugador != null)
        {
            var cc = jugador.GetComponent<CharacterController>();
            if (cc != null)
                sb.AppendLine($"CharacterController: altura {cc.height:0.00} m, stepOffset {cc.stepOffset:0.00} m, slopeLimit {cc.slopeLimit:0}°");
            else
                sb.AppendLine("El jugador aún no tiene CharacterController en la escena (lo crea PlayerController al iniciar).");
            sb.AppendLine("RescateCaida: PlayerController lo agrega al iniciar.");
        }

        int sinCollider = ContarRenderersSinCollider(escena);
        sb.AppendLine($"Mallas visibles del edificio sin collider: {sinCollider} (si es > 0 el jugador puede atravesarlas)");
        Debug.Log(sb.ToString());
        EditorUtility.DisplayDialog("Diagnóstico del recorrido",
            $"Escaleras detectadas: {escaleras.Count}\nParedes del tutorial que las tapan: {bloqueos.Count}\n" +
            $"Mallas sin collider: {sinCollider}\n\nEl detalle está en la consola.", "OK");
    }

    [MenuItem(MENU + "2. Crear rampas en las escaleras", priority = 2)]
    public static void CrearRampas()
    {
        Scene escena = SceneManager.GetActiveScene();
        List<Escalera> escaleras = DetectarEscaleras(escena);
        if (escaleras.Count == 0)
        {
            EditorUtility.DisplayDialog("Rampas", "No se detectaron escaleras en la escena abierta.", "OK");
            return;
        }

        Undo.SetCurrentGroupName("Crear rampas en escaleras");
        int grupo = Undo.GetCurrentGroup();

        GameObject raiz = BuscarRaiz(escena, RAIZ_RAMPAS);
        if (raiz == null)
        {
            raiz = new GameObject(RAIZ_RAMPAS);
            Undo.RegisterCreatedObjectUndo(raiz, "Crear rampas");
            SceneManager.MoveGameObjectToScene(raiz, escena);
        }
        // Rehacer desde cero
        for (int i = raiz.transform.childCount - 1; i >= 0; i--)
            Undo.DestroyObjectImmediate(raiz.transform.GetChild(i).gameObject);

        foreach (Escalera e in escaleras)
        {
            var go = new GameObject(PREFIJO_RAMPA + e.collider.name);
            Undo.RegisterCreatedObjectUndo(go, "Crear rampa");
            go.transform.SetParent(raiz.transform, false);
            go.layer = e.collider.gameObject.layer;

            Vector3 dir = (e.fin - e.inicio);
            float largo = dir.magnitude + 0.3f; // un poco más largo para que empalme con los pisos
            const float grosor = 0.08f;
            // Adelante = subida de la escalera; arriba = normal de la rampa (Unity la ortogonaliza)
            Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            go.transform.SetPositionAndRotation((e.inicio + e.fin) * 0.5f - (rot * Vector3.up) * (grosor * 0.5f), rot);

            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(e.ancho, grosor, largo);
        }

        Undo.CollapseUndoOperations(grupo);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorUtility.DisplayDialog("Rampas", $"Se crearon {escaleras.Count} rampa(s) bajo \"{RAIZ_RAMPAS}\".\n" +
            "Revisa en la vista de escena que cada rampa quede sobre su escalera y prueba en Play.", "OK");
    }

    [MenuItem(MENU + "3. Desactivar paredes del tutorial que bloquean escaleras", priority = 3)]
    public static void DesactivarParedes()
    {
        Scene escena = SceneManager.GetActiveScene();
        List<GameObject> bloqueos = ParedesQueBloquean(escena, DetectarEscaleras(escena));
        foreach (GameObject g in bloqueos)
        {
            Undo.RecordObject(g, "Desactivar pared del tutorial");
            g.SetActive(false);
            Debug.Log($"[EdificioRecorrido] Desactivada: {Ruta(g.transform)}");
        }
        if (bloqueos.Count > 0) EditorSceneManager.MarkSceneDirty(escena);
        EditorUtility.DisplayDialog("Paredes del tutorial", $"Paredes desactivadas: {bloqueos.Count}.", "OK");
    }

    // ------------------------------------------------------------------
    //  Detección de escaleras por forma
    // ------------------------------------------------------------------
    private static List<Escalera> DetectarEscaleras(Scene escena)
    {
        Physics.SyncTransforms();
        var lista = new List<Escalera>();
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (MeshCollider mc in raiz.GetComponentsInChildren<MeshCollider>(true))
            {
                if (!mc.enabled || !mc.gameObject.activeInHierarchy || mc.isTrigger || mc.sharedMesh == null) continue;
                if (mc.GetComponentInParent<PlayerController>() != null) continue;
                Escalera e = Analizar(mc);
                if (e != null) lista.Add(e);
            }
        }
        return lista;
    }

    private static Escalera Analizar(Collider col)
    {
        Bounds b = col.bounds;
        if (b.size.y < 0.45f || b.size.y > 6f) return null;
        if (Mathf.Max(b.size.x, b.size.z) < 0.8f || Mathf.Min(b.size.x, b.size.z) < 0.5f) return null;

        Escalera mejor = null;
        float mejorR = 0f;
        foreach (Vector3 eje in new[] { Vector3.right, Vector3.forward })
        {
            Vector3 trans = eje == Vector3.right ? Vector3.forward : Vector3.right;
            float largoEje = Vector3.Dot(b.size, eje);
            float anchoTrans = Vector3.Dot(b.size, trans);
            var pos = new List<float>();
            var alt = new List<float>();

            for (int i = 0; i < MUESTRAS; i++)
            {
                float t = (i + 0.5f) / MUESTRAS;
                Vector3 p = b.min + eje * (largoEje * t) + trans * (anchoTrans * 0.5f);
                p.y = b.max.y + 0.5f;
                if (col.Raycast(new Ray(p, Vector3.down), out RaycastHit hit, b.size.y + 1f))
                {
                    pos.Add(largoEje * t);
                    alt.Add(hit.point.y);
                }
            }
            if (pos.Count < MUESTRAS * 0.7f) continue;

            float r = Correlacion(pos, alt);
            if (Mathf.Abs(r) < 0.9f) continue;

            var niveles = alt.Select(a => Mathf.Round(a / 0.03f) * 0.03f).Distinct().OrderBy(a => a).ToList();
            if (niveles.Count < 4) continue;
            var saltos = new List<float>();
            for (int i = 1; i < niveles.Count; i++) saltos.Add(niveles[i] - niveles[i - 1]);
            saltos.Sort();
            float escalon = saltos[saltos.Count / 2];
            if (escalon < ESCALON_MIN || escalon > ESCALON_MAX) continue;
            if (Mathf.Abs(r) <= mejorR) continue;

            // Extremos: del lado bajo al alto
            bool sube = r > 0f;
            float pBajo = sube ? pos.First() : pos.Last();
            float pAlto = sube ? pos.Last() : pos.First();
            float hBajo = alt.Min();
            float hAlto = alt.Max();
            Vector3 baseTrans = b.min + trans * (anchoTrans * 0.5f);

            mejorR = Mathf.Abs(r);
            mejor = new Escalera
            {
                collider = col,
                inicio = new Vector3(0, hBajo + escalon, 0) + Plano(baseTrans + eje * pBajo),
                fin = new Vector3(0, hAlto, 0) + Plano(baseTrans + eje * pAlto),
                ancho = anchoTrans * 0.9f,
                escalon = escalon,
                escalones = niveles.Count,
                ejeTransversal = trans,
                bounds = b
            };
        }
        return mejor;
    }

    private static Vector3 Plano(Vector3 v) => new Vector3(v.x, 0f, v.z);

    private static float Correlacion(List<float> x, List<float> y)
    {
        float mx = x.Average(), my = y.Average();
        float sxy = 0, sxx = 0, syy = 0;
        for (int i = 0; i < x.Count; i++)
        {
            sxy += (x[i] - mx) * (y[i] - my);
            sxx += (x[i] - mx) * (x[i] - mx);
            syy += (y[i] - my) * (y[i] - my);
        }
        return sxx <= 0 || syy <= 0 ? 0 : sxy / Mathf.Sqrt(sxx * syy);
    }

    // ------------------------------------------------------------------
    private static List<GameObject> ParedesQueBloquean(Scene escena, List<Escalera> escaleras)
    {
        var resultado = new List<GameObject>();
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            {
                bool esTutorial = t.name == "Cube (1)" || (t.parent != null && t.parent.name == "Paredes_Tutorial");
                if (!esTutorial || !t.gameObject.activeInHierarchy) continue;
                Collider c = t.GetComponent<Collider>();
                if (c == null || c.isTrigger) continue;
                foreach (Escalera e in escaleras)
                {
                    Bounds zona = e.bounds;
                    zona.Expand(new Vector3(1.5f, 0.5f, 1.5f));
                    if (zona.Intersects(c.bounds)) { resultado.Add(t.gameObject); break; }
                }
            }
        }
        return resultado;
    }

    private static int ContarRenderersSinCollider(Scene escena)
    {
        int n = 0;
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            if (!raiz.name.StartsWith("LabPsicologia")) continue;
            foreach (MeshRenderer r in raiz.GetComponentsInChildren<MeshRenderer>(true))
                if (r.GetComponent<Collider>() == null && r.bounds.size.y > 0.3f) n++;
        }
        return n;
    }

    private static PlayerController BuscarJugador(Scene escena)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            var pc = raiz.GetComponentInChildren<PlayerController>(true);
            if (pc != null) return pc;
        }
        return null;
    }

    private static GameObject BuscarRaiz(Scene escena, string nombre) =>
        escena.GetRootGameObjects().FirstOrDefault(g => g.name == nombre);

    private static string Ruta(Transform t) => t.parent == null ? t.name : Ruta(t.parent) + "/" + t.name;
}
