using UnityEngine;

/// <summary>
/// Dibuja una mira en el centro de la pantalla.
/// Cuando apuntas a algo con lo que se puede interactuar (switch o puerta),
/// la mira cambia de color y aparece el texto "[E]".
/// Ponlo en el objeto Jugador (o en la cámara).
/// </summary>
public class Mira : MonoBehaviour
{
    [Header("Apariencia")]
    public float tamano = 6f;
    public float grosor = 2f;
    public Color colorNormal = new Color(1f, 1f, 1f, 0.6f);                // blanco como antes
    public Color colorInteractuable = new Color(0.85f, 0.83f, 0.8f, 0.9f); // mismo tono, más visible
    public int tamanoTexto = 18;

    [Header("Detección")]
    public float distanciaInteraccion = 3f;

    private string textoInteraccion = null;
    private GUIStyle estiloTexto;

    void Update()
    {
        textoInteraccion = null;

        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        foreach (RaycastHit hit in Physics.RaycastAll(ray, distanciaInteraccion))
        {
            if (hit.transform.GetComponentInParent<Luces>() != null)
            {
                textoInteraccion = "[E] Luz";
                return;
            }
            if (hit.transform.GetComponentInParent<PruebaPuerta>() != null)
            {
                textoInteraccion = "[E] Puerta";
                return;
            }
            if (hit.transform.GetComponentInParent<Cajon>() != null)
            {
                textoInteraccion = "[E] abrir cajón";
                return;
            }
        }
    }

    void OnGUI()
    {
        if (estiloTexto == null)
        {
            estiloTexto = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = tamanoTexto,
                fontStyle = FontStyle.Bold
            };
        }

        bool interactuable = textoInteraccion != null;
        float t = interactuable ? tamano * 1.6f : tamano;
        float cx = Screen.width / 2f;
        float cy = Screen.height / 2f;

        Color anterior = GUI.color;

        // Cruz
        GUI.color = interactuable ? colorInteractuable : colorNormal;
        GUI.DrawTexture(new Rect(cx - t, cy - grosor / 2f, t * 2f, grosor), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(cx - grosor / 2f, cy - t, grosor, t * 2f), Texture2D.whiteTexture);
        GUI.color = anterior;

        if (interactuable)
        {
            Rect r = new Rect(cx - 100f, cy + 20f, 200f, 30f);

            // Sombra suave para que se lea sobre paredes claras
            estiloTexto.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), textoInteraccion, estiloTexto);

            estiloTexto.normal.textColor = colorInteractuable;
            GUI.Label(r, textoInteraccion, estiloTexto);
        }
    }
}
