using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fundido a negro y mensajes en pantalla del bucle.
/// La crea el GestorBucle al darle a Play, así que no hace falta montar ningún Canvas en la escena.
/// Cuando esté la interfaz definitiva, se puede sustituir sin tocar el resto del bucle.
/// </summary>
public class PantallaBucle : MonoBehaviour
{
    CanvasGroup negro;
    CanvasGroup grupoMensaje;
    Text textoMensaje;
    Text textoPruebas;
    Coroutine rutinaMensaje;
    readonly Queue<KeyValuePair<string, float>> colaMensajes = new Queue<KeyValuePair<string, float>>();

    /// <summary>Crea el Canvas con el fundido y los textos.</summary>
    public static PantallaBucle Crear(Font fuente)
    {
        if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject raiz = new GameObject("PantallaBucle (se crea al jugar)");
        Canvas canvas = raiz.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler escalador = raiz.AddComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.matchWidthOrHeight = 0.5f;

        PantallaBucle pantalla = raiz.AddComponent<PantallaBucle>();

        // Mensaje: franja oscura en la parte baja con el texto encima (buen contraste, como pide el GDD)
        RectTransform zonaMensaje = CrearRect(raiz.transform, "Mensaje", new Vector2(0.2f, 0.1f), new Vector2(0.8f, 0.2f));
        pantalla.grupoMensaje = zonaMensaje.gameObject.AddComponent<CanvasGroup>();
        pantalla.grupoMensaje.alpha = 0f;
        pantalla.grupoMensaje.blocksRaycasts = false;
        Image fondoMensaje = zonaMensaje.gameObject.AddComponent<Image>();
        fondoMensaje.color = new Color(0f, 0f, 0f, 0.6f);
        fondoMensaje.raycastTarget = false;
        pantalla.textoMensaje = CrearTexto(CrearRect(zonaMensaje, "Texto", Vector2.zero, Vector2.one), fuente, 40, TextAnchor.MiddleCenter);

        // Negro: ocupa toda la pantalla y tapa todo lo anterior
        RectTransform zonaNegro = CrearRect(raiz.transform, "Negro", Vector2.zero, Vector2.one);
        pantalla.negro = zonaNegro.gameObject.AddComponent<CanvasGroup>();
        pantalla.negro.alpha = 0f;
        pantalla.negro.blocksRaycasts = false;
        Image imagenNegra = zonaNegro.gameObject.AddComponent<Image>();
        imagenNegra.color = Color.black;
        imagenNegra.raycastTarget = false;

        // Texto de pruebas: esquina superior izquierda, por encima del negro
        pantalla.textoPruebas = CrearTexto(CrearRect(raiz.transform, "Pruebas", new Vector2(0.01f, 0.9f), new Vector2(0.7f, 0.99f)), fuente, 24, TextAnchor.UpperLeft);
        pantalla.textoPruebas.color = new Color(1f, 1f, 1f, 0.85f);
        pantalla.textoPruebas.enabled = false;

        return pantalla;
    }

    /// <summary>Funde la pantalla hasta la opacidad indicada (1 = negro total, 0 = se ve todo).</summary>
    public IEnumerator Fundir(float opacidad, float duracion)
    {
        if (opacidad >= 1f)
        {
            if (rutinaMensaje != null) StopCoroutine(rutinaMensaje);
            rutinaMensaje = null;
            colaMensajes.Clear();
            grupoMensaje.alpha = 0f;
        }
        return Desvanecer(negro, opacidad, duracion);
    }

    /// <summary>Muestra un mensaje en la parte baja de la pantalla durante unos segundos.</summary>
    public void MostrarMensaje(string texto, float segundos)
    {
        colaMensajes.Clear();
        if (rutinaMensaje != null) StopCoroutine(rutinaMensaje);
        rutinaMensaje = StartCoroutine(RutinaMensaje(texto, segundos));
    }

    /// <summary>Muestra un mensaje cuando termine el que está en pantalla (o ya, si no hay ninguno).</summary>
    public void EncolarMensaje(string texto, float segundos)
    {
        if (rutinaMensaje == null) MostrarMensaje(texto, segundos);
        else colaMensajes.Enqueue(new KeyValuePair<string, float>(texto, segundos));
    }

    /// <summary>Muestra el texto de pruebas (fase actual). Con null o vacío se oculta.</summary>
    public void TextoPruebas(string texto)
    {
        textoPruebas.enabled = !string.IsNullOrEmpty(texto);
        textoPruebas.text = texto ?? "";
    }

    IEnumerator RutinaMensaje(string texto, float segundos)
    {
        textoMensaje.text = texto;
        yield return Desvanecer(grupoMensaje, 1f, 0.3f);
        yield return new WaitForSeconds(segundos);
        yield return Desvanecer(grupoMensaje, 0f, 0.6f);
        rutinaMensaje = null;

        if (colaMensajes.Count > 0)
        {
            KeyValuePair<string, float> siguiente = colaMensajes.Dequeue();
            rutinaMensaje = StartCoroutine(RutinaMensaje(siguiente.Key, siguiente.Value));
        }
    }

    IEnumerator Desvanecer(CanvasGroup grupo, float objetivo, float duracion)
    {
        float inicio = grupo.alpha;
        for (float t = 0f; t < duracion; t += grupo == grupoMensaje ? Time.deltaTime : Time.unscaledDeltaTime)
        {
            grupo.alpha = Mathf.Lerp(inicio, objetivo, t / duracion);
            yield return null;
        }
        grupo.alpha = objetivo;
    }

    static RectTransform CrearRect(Transform padre, string nombre, Vector2 anclaMin, Vector2 anclaMax)
    {
        GameObject objeto = new GameObject(nombre, typeof(RectTransform));
        RectTransform rect = (RectTransform)objeto.transform;
        rect.SetParent(padre, false);
        rect.anchorMin = anclaMin;
        rect.anchorMax = anclaMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    static Text CrearTexto(RectTransform rect, Font fuente, int tamano, TextAnchor alineacion)
    {
        Text texto = rect.gameObject.AddComponent<Text>();
        texto.font = fuente;
        texto.fontSize = tamano;
        texto.alignment = alineacion;
        texto.color = Color.white;
        texto.horizontalOverflow = HorizontalWrapMode.Wrap;
        texto.verticalOverflow = VerticalWrapMode.Overflow;
        texto.raycastTarget = false;

        Shadow sombra = rect.gameObject.AddComponent<Shadow>();
        sombra.effectColor = new Color(0f, 0f, 0f, 0.8f);
        sombra.effectDistance = new Vector2(2f, -2f);
        return texto;
    }
}
