using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Prueba rápida de las rúbricas (B11 · #47) sin jugar: calcula la nota de un intento
/// aprobado y uno reprobado por cada caso y muestra el desglose en la consola.
/// </summary>
public static class RubricasMenu
{
    [MenuItem("Tools/Datos/Probar rúbricas (aprobado y reprobado)", priority = 40)]
    private static void Probar()
    {
        foreach (int caso in new[] { 1, 4 })
        {
            var r = Resources.Load<RubricaCaso>($"{RubricaCaso.CARPETA_RESOURCES}/RubricaCaso{caso}");
            if (r == null) { Debug.LogError($"[Rúbricas] Falta Resources/Rubricas/RubricaCaso{caso}.asset"); continue; }

            // Todo correcto a la primera (5 preguntas de 1 punto, ficha, Beck y categoría).
            Mostrar(r, "aprobado", new List<(string, double, double)>
            {
                (RubricaCaso.PREGUNTAS_INICIAL, 4, 4), (RubricaCaso.FICHA_DSM, 1, 1),
                (RubricaCaso.INVENTARIO_BECK, 1, 1), (RubricaCaso.CATEGORIA_BECK, 1, 1),
                (RubricaCaso.PREGUNTAS_FINAL, 1, 1),
            });
            // Varios errores con penalización (cada error resta 1/n de la pregunta).
            Mostrar(r, "reprobado", new List<(string, double, double)>
            {
                (RubricaCaso.PREGUNTAS_INICIAL, 4 - 2.75, 4), (RubricaCaso.FICHA_DSM, 1 - 2, 1),
                (RubricaCaso.INVENTARIO_BECK, 1 - 1, 1), (RubricaCaso.CATEGORIA_BECK, 1 - 1, 1),
                (RubricaCaso.PREGUNTAS_FINAL, 1 - 0.67, 1),
            });
        }
    }

    private static void Mostrar(RubricaCaso r, string etiqueta, List<(string, double, double)> puntajes)
    {
        var res = r.Calcular(puntajes);
        var sb = new StringBuilder();
        sb.AppendLine($"[Rúbricas] Caso {r.caso} · intento {etiqueta}: nota {res.nota:0.##}/{r.notaMaxima} → {(res.aprobado ? "APRUEBA" : "NO APRUEBA")} " +
                      $"(mínimo {r.notaAprobacion}, {(r.UsaPesos ? "con pesos" : "fórmula histórica")})");
        foreach (var c in res.criterios)
            sb.AppendLine($"   • {c.nombre}: {c.obtenido:0.##}/{c.posible:0.##} pts, aporta {c.nota:0.##}. {c.retroalimentacion}");
        Debug.Log(sb.ToString());
    }
}
