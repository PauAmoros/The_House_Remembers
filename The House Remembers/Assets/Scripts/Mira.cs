using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Dibuja una mira en el centro de la pantalla.
/// - Si apuntas a algo interactuable (luz, interruptor, puerta, cajón) muestra el icono de la MANO.
/// - Si apuntas a algo con el componente Observable muestra el icono del OJO.
/// Si no se asignan iconos, se usa la cruz de siempre con el texto.
/// Ponlo en el objeto Jugador (o en la cámara).
/// </summary>
[DefaultExecutionOrder(-50)]
public class Mira : MonoBehaviour
{
    private enum Tipo { Nada, Interactuable, Observable }

    [Header("Apariencia")]
    public float tamano = 6f;
    public float grosor = 2f;
    public Color colorNormal = new Color(1f, 1f, 1f, 0.6f);                // blanco como antes
    public Color colorInteractuable = new Color(0.85f, 0.83f, 0.8f, 0.9f); // mismo tono, más visible
    public int tamanoTexto = 18;

    [Header("Iconos")]
    [Tooltip("Icono para objetos interactuables (mano). Textura con fondo transparente")]
    public Texture2D iconoMano;
    [Tooltip("Icono para objetos observables (ojo). Textura con fondo transparente")]
    public Texture2D iconoOjo;
    public float tamanoIcono = 32f;

    [Header("Detección")]
    public float distanciaInteraccion = 3f;
    [Tooltip("Hasta qué profundidad (metros) detrás del collider de un cajón se buscan notas u objetos dentro")]
    public float distanciaDentroCajon = 0.6f;

    [Header("Observar")]
    [Tooltip("Tecla para abrir/cerrar el visor de notas y fotos")]
    public Key teclaObservar = Key.G;

    [Header("Depuración")]
    [Tooltip("Muestra arriba a la izquierda todo lo que atraviesa el rayo de la mira (para buscar problemas)")]
    public bool mostrarDepuracion = false;
    private string textoDepuracion = "";

    private Tipo tipo = Tipo.Nada;
    private string textoInteraccion = null;
    private GUIStyle estiloTexto;
    private Texture2D texturaPunto;

    public bool contorno = true;
    private Transform objetivo;
    private MeshFilter[] mallas;
    private Material borde;
    private MaterialPropertyBlock propiedades;

    void Resaltar(Transform raiz)
    {
        if (!contorno || !raiz || VisorObservable.Abierto) return;
        if (!borde)
        {
            var shader = Resources.Load<Shader>("THR/ContornoTHR");
            if (!shader || !shader.isSupported) { contorno = false; return; }
            borde = new Material(shader);
            propiedades = new MaterialPropertyBlock();
        }
        if (objetivo != raiz)
        {
            objetivo = raiz;
            mallas = raiz.GetComponentsInChildren<MeshFilter>(true);
        }
        Camera cam = Camera.main;
        if (!cam || mallas == null) return;
        var parametros = new RenderParams(borde)
        {
            camera = cam, matProps = propiedades,
            shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
            receiveShadows = false
        };
        foreach (var filtro in mallas)
        {
            if (!filtro || !filtro.sharedMesh || !filtro.gameObject.activeInHierarchy) continue;
            var r = filtro.GetComponent<MeshRenderer>();
            if (!r || !r.enabled) continue;
            var m = filtro.sharedMesh;
            propiedades.SetVector("_Centro", m.bounds.center);
            parametros.worldBounds = r.bounds;
            for (int i = 0; i < m.subMeshCount; ++i)
                Graphics.RenderMesh(parametros, m, i, filtro.transform.localToWorldMatrix);
        }
    }

    void OnDestroy()
    {
        if (borde) Destroy(borde);
        if (texturaPunto) Destroy(texturaPunto);
    }

    void Update()
    {
        tipo = Tipo.Nada;
        textoInteraccion = null;

        // Mientras se lee una nota o se ve una foto, la mira no hace nada
        if (AudioRecuerdos.Terminando || VisorObservable.Abierto || VisorObservable.CambioEsteFrame ||
            (GestorBucle.Instancia && GestorBucle.Instancia.EnTransicion)) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit[] hits = Physics.RaycastAll(ray, distanciaInteraccion);
        // Ordena por distancia para quedarse con el objeto más cercano
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        if (mostrarDepuracion && Debug.isDebugBuild)
        {
            var sb = new System.Text.StringBuilder("Rayo de la mira:\n");
            foreach (RaycastHit h in hits)
            {
                string extra = "";
                if (h.transform.GetComponentInParent<Observable>() != null) extra += " [Observable]";
                if (h.transform.GetComponentInParent<Interactuable>() != null) extra += " [Interactuable]";
                Cajon c = h.transform.GetComponentInParent<Cajon>();
                if (c != null) extra += c.EstaAbierto ? " [Cajon abierto]" : " [Cajon cerrado]";
                sb.AppendLine($"{h.distance:0.00} m  {h.collider.name}{extra}");
            }
            if (hits.Length == 0) sb.AppendLine("(nada)");
            textoDepuracion = sb.ToString();
        }

        for (int i = 0; i < hits.Length; i++)
        {
            Transform t = hits[i].transform;

            // Primero los objetos concretos (notas, fotos, peluche...): así ganan aunque estén
            // dentro de un cajón o sean hijos de él
            if (MarcarObjeto(t)) return;

            if (t.GetComponentInParent<Luces>() != null || t.GetComponentInParent<InterruptorLuz>() != null)
            {
                Resaltar(t);
                Marcar(Tipo.Interactuable, "[E] Luz");
                return;
            }
            if (t.GetComponentInParent<PruebaPuerta>() != null)
            {
                Resaltar(t.GetComponentInParent<PruebaPuerta>().transform);
                Marcar(Tipo.Interactuable, "[E] Puerta");
                return;
            }
            Cajon cajon = t.GetComponentInParent<Cajon>();
            if (cajon != null)
            {
                // Si el cajón está abierto y su collider tapa algo que está dentro (una nota), se prioriza lo de dentro
                if (cajon.EstaAbierto)
                {
                    for (int j = i + 1; j < hits.Length; j++)
                    {
                        if (hits[j].distance - hits[i].distance > distanciaDentroCajon) break;
                        if (MarcarObjeto(hits[j].transform)) return;
                    }
                }

                Resaltar(cajon.transform);
                Marcar(Tipo.Interactuable, cajon.EstaAbierto ? "[E] Cerrar cajón" : "[E] Abrir cajón");
                return;
            }
        }
    }

    /// <summary>
    /// Si el transform pertenece a un Observable o un Interactuable, lo marca (y abre el visor si toca) y devuelve true.
    /// </summary>
    private bool MarcarObjeto(Transform t)
    {
        Observable obs = t.GetComponentInParent<Observable>();
        if (obs != null)
        {
            Resaltar(obs.transform);
            Marcar(Tipo.Observable, $"[E] {QuitarTecla(obs.texto)}");
            if (Keyboard.current != null &&
                (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current[teclaObservar].wasPressedThisFrame))
                VisorObservable.Abrir(obs, teclaObservar);
            return true;
        }

        Interactuable inter = t.GetComponentInParent<Interactuable>();
        if (inter != null)
        {
            Resaltar(inter.transform);
            Marcar(Tipo.Interactuable, inter.texto);
            return true;
        }

        return false;
    }

    // Genera una textura de círculo blanco con bordes suaves para dibujar el punto
    private static Texture2D CrearCirculo(int res)
    {
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float radio = res / 2f;
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radio, radio));
                float alfa = Mathf.Clamp01(radio - dist); // 1 dentro, se difumina en el borde
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alfa));
            }
        }
        tex.Apply();
        return tex;
    }

    // Quita un "[X] " del principio por si el texto del Observable ya traía una tecla escrita
    private static string QuitarTecla(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return "Observar";
        texto = texto.Trim();
        if (texto.StartsWith("["))
        {
            int cierre = texto.IndexOf(']');
            if (cierre >= 0) texto = texto.Substring(cierre + 1).Trim();
        }
        return string.IsNullOrEmpty(texto) ? "Observar" : texto;
    }

    private void Marcar(Tipo nuevoTipo, string texto)
    {
        tipo = nuevoTipo;
        textoInteraccion = texto;
    }

    void OnGUI()
    {
        if (VisorObservable.Abierto || AudioRecuerdos.Terminando) return;

        if (estiloTexto == null)
        {
            estiloTexto = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = tamanoTexto,
                fontStyle = FontStyle.Bold
            };
        }

        if (mostrarDepuracion && Debug.isDebugBuild)
            GUI.Label(new Rect(10, 10, 600, 300), textoDepuracion);

        bool resaltado = tipo != Tipo.Nada;
        float cx = Screen.width / 2f;
        float cy = Screen.height / 2f;

        Color anterior = GUI.color;

        Texture2D icono = tipo == Tipo.Interactuable ? iconoMano
                        : tipo == Tipo.Observable ? iconoOjo
                        : null;

        float alturaElemento;
        if (icono != null)
        {
            // Icono de mano u ojo en lugar de la cruz
            GUI.color = colorInteractuable;
            GUI.DrawTexture(new Rect(cx - tamanoIcono / 2f, cy - tamanoIcono / 2f, tamanoIcono, tamanoIcono),
                            icono, ScaleMode.ScaleToFit, true);
            alturaElemento = tamanoIcono / 2f;
        }
        else
        {
            // Punto
            if (texturaPunto == null) texturaPunto = CrearCirculo(64);
            float d = resaltado ? tamano * 1.6f : tamano;
            GUI.color = resaltado ? colorInteractuable : colorNormal;
            GUI.DrawTexture(new Rect(cx - d / 2f, cy - d / 2f, d, d), texturaPunto, ScaleMode.ScaleToFit, true);
            alturaElemento = d / 2f;
        }
        GUI.color = anterior;

        if (resaltado && !string.IsNullOrEmpty(textoInteraccion))
        {
            Rect r = new Rect(cx - 190f, cy + alturaElemento + 6f, 380f, 30f);

            // Sombra suave para que se lea sobre paredes claras
            estiloTexto.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), textoInteraccion, estiloTexto);

            estiloTexto.normal.textColor = colorInteractuable;
            GUI.Label(r, textoInteraccion, estiloTexto);
        }
    }
}
