using UnityEngine;

/// <summary>
/// Muestra el subtítulo "Encuentra la salida" de forma fija durante la Fase 4 (Epílogo)
/// hasta que el jugador cruza la puerta de salida.
/// Ponlo en el mismo objeto que GestorBucle o en un objeto vacío de la escena.
/// </summary>
public class SubtituloEpilogo : MonoBehaviour
{
    [Header("Configuración")]
    public string mensaje = "Encuentra la salida";
    public int tamanoTexto = 24;
    public Color colorTexto = Color.white;
    public Color colorFondo = new Color(0f, 0f, 0f, 0.55f);

    [Tooltip("Distancia desde la parte inferior de la pantalla (en píxeles)")]
    public float margenInferior = 60f;

    [Header("Estado")]
    [Tooltip("Se activa solo al entrar en el epílogo. Llámase Ocultar() al salir por la puerta.")]
    public bool mostrarAhora = false;

    private GUIStyle estiloTexto;
    private bool suscrito = false;

    void Start()
    {
        if (GestorBucle.Instancia != null)
        {
            GestorBucle.Instancia.AlEmpezarFase += AlEmpezarFase;
            suscrito = true;
            AlEmpezarFase(GestorBucle.Instancia.FaseActual);
        }
    }

    void OnDestroy()
    {
        if (suscrito && GestorBucle.Instancia != null)
            GestorBucle.Instancia.AlEmpezarFase -= AlEmpezarFase;
    }

    void AlEmpezarFase(int fase)
    {
        // Solo se muestra mientras estemos en la Fase 4 (Epílogo)
        mostrarAhora = (fase == GestorBucle.FaseEpilogo);
    }

    /// <summary>
    /// Llama a este método cuando el jugador salga por la puerta de entrada (o desde un UnityEvent / trigger).
    /// </summary>
    public void Ocultar()
    {
        mostrarAhora = false;
    }

    void OnGUI()
    {
        if (!mostrarAhora) return;

        // No mostrar si estamos en transición a negro o si se está leyendo una nota
        if (GestorBucle.Instancia != null && GestorBucle.Instancia.EnTransicion) return;
        if (VisorObservable.Abierto || AudioRecuerdos.Terminando) return;

        if (estiloTexto == null)
        {
            estiloTexto = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = tamanoTexto,
                fontStyle = FontStyle.Normal
            };
        }

        float ancho = 360f;
        float alto = 44f;
        float x = (Screen.width - ancho) / 2f;
        float y = Screen.height - margenInferior - alto;
        Rect rect = new Rect(x, y, ancho, alto);

        // Fondo semitransparente para asegurar buena legibilidad
        Color anterior = GUI.color;
        GUI.color = colorFondo;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = anterior;

        // Texto con ligera sombra
        estiloTexto.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
        GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), mensaje, estiloTexto);

        estiloTexto.normal.textColor = colorTexto;
        GUI.Label(rect, mensaje, estiloTexto);
    }
}
