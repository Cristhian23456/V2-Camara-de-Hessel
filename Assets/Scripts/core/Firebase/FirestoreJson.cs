using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>
/// Lee y escribe el JSON de la API REST de Firestore, donde cada valor viene con su tipo
/// ({"orden":{"integerValue":"3"}}). JsonUtility no sirve aquí: tiene un límite de anidamiento
/// y no distingue un campo ausente de uno vacío.
/// Un documento leído queda como Dictionary: string, long, double, bool, null, List o Dictionary.
/// </summary>
public static class FirestoreJson
{
    public class Documento
    {
        public string Id;
        public Dictionary<string, object> Campos;
    }

    // =====================================================================
    //  Lectura
    // =====================================================================
    /// <summary>Lee una página de una colección. Lanza FormatException si el texto no es válido.</summary>
    public static List<Documento> LeerPagina(string json, out string siguientePagina)
    {
        var raiz = Parsear(json) as Dictionary<string, object>;
        if (raiz == null) throw new FormatException("se esperaba un objeto JSON");

        object token;
        siguientePagina = raiz.TryGetValue("nextPageToken", out token) ? token as string : null;

        var lista = new List<Documento>();
        object documentos;
        if (!raiz.TryGetValue("documents", out documentos)) return lista; // colección vacía

        foreach (object o in (List<object>)documentos)
        {
            var doc = (Dictionary<string, object>)o;
            string nombre = (string)doc["name"];
            object campos;
            lista.Add(new Documento
            {
                Id = nombre.Substring(nombre.LastIndexOf('/') + 1),
                Campos = doc.TryGetValue("fields", out campos) ? Mapa(campos) : new Dictionary<string, object>()
            });
        }
        return lista;
    }

    /// <summary>Campos "fields" de un documento suelto, ya convertidos.</summary>
    public static Dictionary<string, object> LeerCampos(object campos)
    {
        return Mapa(campos);
    }

    private static Dictionary<string, object> Mapa(object campos)
    {
        var salida = new Dictionary<string, object>();
        foreach (KeyValuePair<string, object> par in (Dictionary<string, object>)campos)
            salida[par.Key] = Valor((Dictionary<string, object>)par.Value);
        return salida;
    }

    private static object Valor(Dictionary<string, object> tipado)
    {
        foreach (KeyValuePair<string, object> par in tipado)
        {
            switch (par.Key)
            {
                case "integerValue":
                    return long.Parse(Convert.ToString(par.Value, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
                case "doubleValue":
                    return Convert.ToDouble(par.Value, CultureInfo.InvariantCulture);
                case "nullValue":
                    return null;
                case "mapValue":
                {
                    object campos;
                    return ((Dictionary<string, object>)par.Value).TryGetValue("fields", out campos)
                        ? Mapa(campos) : new Dictionary<string, object>();
                }
                case "arrayValue":
                {
                    var lista = new List<object>();
                    object valores;
                    if (((Dictionary<string, object>)par.Value).TryGetValue("values", out valores))
                        foreach (object v in (List<object>)valores) lista.Add(Valor((Dictionary<string, object>)v));
                    return lista;
                }
                default:
                    return par.Value; // stringValue, booleanValue, timestampValue…
            }
        }
        return null;
    }

    public static string Texto(Dictionary<string, object> campos, string clave)
    {
        object v;
        return campos.TryGetValue(clave, out v) && v is string ? (string)v : "";
    }

    public static int Entero(Dictionary<string, object> campos, string clave)
    {
        object v;
        if (!campos.TryGetValue(clave, out v)) return 0;
        if (v is long) return (int)(long)v;
        if (v is double) return (int)Math.Round((double)v);
        return 0;
    }

    public static bool Logico(Dictionary<string, object> campos, string clave)
    {
        object v;
        return campos.TryGetValue(clave, out v) && v is bool && (bool)v;
    }

    // =====================================================================
    //  Analizador JSON mínimo
    // =====================================================================
    public static object Parsear(string json)
    {
        int i = 0;
        object valor = LeerValor(json ?? "", ref i);
        Espacios(json, ref i);
        if (i != json.Length) throw new FormatException("sobra texto en la posición " + i);
        return valor;
    }

    private static void Espacios(string s, ref int i)
    {
        while (i < s.Length && (s[i] == ' ' || s[i] == '\n' || s[i] == '\r' || s[i] == '\t')) i++;
    }

    private static void Esperar(string s, ref int i, char c)
    {
        Espacios(s, ref i);
        if (i >= s.Length || s[i] != c) throw new FormatException("se esperaba '" + c + "' en la posición " + i);
        i++;
    }

    private static bool Sigue(string s, ref int i, char c)
    {
        Espacios(s, ref i);
        if (i >= s.Length || s[i] != c) return false;
        i++;
        return true;
    }

    private static object LeerValor(string s, ref int i)
    {
        Espacios(s, ref i);
        if (i >= s.Length) throw new FormatException("JSON incompleto");

        char c = s[i];
        if (c == '{')
        {
            i++;
            var mapa = new Dictionary<string, object>();
            if (Sigue(s, ref i, '}')) return mapa;
            do
            {
                Espacios(s, ref i);
                string clave = LeerCadena(s, ref i);
                Esperar(s, ref i, ':');
                mapa[clave] = LeerValor(s, ref i);
            } while (Sigue(s, ref i, ','));
            Esperar(s, ref i, '}');
            return mapa;
        }
        if (c == '[')
        {
            i++;
            var lista = new List<object>();
            if (Sigue(s, ref i, ']')) return lista;
            do lista.Add(LeerValor(s, ref i)); while (Sigue(s, ref i, ','));
            Esperar(s, ref i, ']');
            return lista;
        }
        if (c == '"') return LeerCadena(s, ref i);
        if (Literal(s, ref i, "true")) return true;
        if (Literal(s, ref i, "false")) return false;
        if (Literal(s, ref i, "null")) return null;

        int inicio = i;
        while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
        double numero;
        if (i == inicio || !double.TryParse(s.Substring(inicio, i - inicio), NumberStyles.Float, CultureInfo.InvariantCulture, out numero))
            throw new FormatException("valor no válido en la posición " + inicio);
        return numero;
    }

    private static bool Literal(string s, ref int i, string palabra)
    {
        if (string.CompareOrdinal(s, i, palabra, 0, palabra.Length) != 0) return false;
        i += palabra.Length;
        return true;
    }

    private static string LeerCadena(string s, ref int i)
    {
        Esperar(s, ref i, '"');
        var sb = new StringBuilder();
        while (i < s.Length)
        {
            char c = s[i++];
            if (c == '"') return sb.ToString();
            if (c != '\\') { sb.Append(c); continue; }
            if (i >= s.Length) break;
            c = s[i++];
            switch (c)
            {
                case 'n': sb.Append('\n'); break;
                case 'r': sb.Append('\r'); break;
                case 't': sb.Append('\t'); break;
                case 'b': sb.Append('\b'); break;
                case 'f': sb.Append('\f'); break;
                case 'u':
                    if (i + 4 > s.Length) throw new FormatException("escape \\u incompleto");
                    sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                    i += 4;
                    break;
                default: sb.Append(c); break; // \" \\ \/
            }
        }
        throw new FormatException("cadena sin cerrar");
    }

    // =====================================================================
    //  Escritura
    // =====================================================================
    /// <summary>Documento listo para enviar: {"fields":{…}}.</summary>
    public static string Escribir(Dictionary<string, object> campos)
    {
        var sb = new StringBuilder(1024);
        EscribirMapa(sb, campos);
        return sb.ToString();
    }

    private static void EscribirMapa(StringBuilder sb, Dictionary<string, object> campos)
    {
        sb.Append("{\"fields\":{");
        bool primero = true;
        foreach (KeyValuePair<string, object> par in campos)
        {
            if (!primero) sb.Append(',');
            primero = false;
            EscribirCadena(sb, par.Key);
            sb.Append(':');
            EscribirValor(sb, par.Value);
        }
        sb.Append("}}");
    }

    private static void EscribirValor(StringBuilder sb, object v)
    {
        // Cultura invariante: en Windows en español el decimal saldría con coma y el JSON sería inválido.
        if (v == null) sb.Append("{\"nullValue\":null}");
        else if (v is string)
        {
            sb.Append("{\"stringValue\":");
            EscribirCadena(sb, (string)v);
            sb.Append('}');
        }
        else if (v is bool) sb.Append("{\"booleanValue\":").Append((bool)v ? "true" : "false").Append('}');
        else if (v is int || v is long)
            sb.Append("{\"integerValue\":\"").Append(Convert.ToString(v, CultureInfo.InvariantCulture)).Append("\"}");
        else if (v is double)
        {
            double d = (double)v;
            if (double.IsNaN(d) || double.IsInfinity(d)) d = 0;
            sb.Append("{\"doubleValue\":").Append(d.ToString("0.######", CultureInfo.InvariantCulture)).Append('}');
        }
        else if (v is DateTime)
            sb.Append("{\"timestampValue\":\"")
              .Append(((DateTime)v).ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture))
              .Append("\"}");
        else if (v is Dictionary<string, object>)
        {
            sb.Append("{\"mapValue\":");
            EscribirMapa(sb, (Dictionary<string, object>)v);
            sb.Append('}');
        }
        else if (v is List<object>)
        {
            sb.Append("{\"arrayValue\":{\"values\":[");
            var lista = (List<object>)v;
            for (int i = 0; i < lista.Count; i++)
            {
                if (i > 0) sb.Append(',');
                EscribirValor(sb, lista[i]);
            }
            sb.Append("]}}");
        }
        else throw new ArgumentException("Tipo no admitido en Firestore: " + v.GetType());
    }

    private static void EscribirCadena(StringBuilder sb, string texto)
    {
        sb.Append('"');
        foreach (char c in texto)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                    else sb.Append(c);
                    break;
            }
        }
        sb.Append('"');
    }
}
