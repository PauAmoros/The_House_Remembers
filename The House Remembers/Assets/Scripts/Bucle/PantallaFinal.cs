using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Fundido a blanco del final, frase final y vuelta al menú con los créditos.
/// La crea SalidaFinal al abrir la puerta de salida; sobrevive al cambio de escena para que
/// el blanco no se corte al cargar el menú.
/// </summary>
public class PantallaFinal : MonoBehaviour
{
    public struct Datos
    {
        public float duracionFundido;
        public string frase;
        public float duracionFrase;
        public Font fuente;
        public string escenaMenu;
        public bool mostrarCreditos;
        public bool borrarCheckpoint;
    }

    Image blanco;
    Text texto;

    public static void Empezar(Datos datos)
    {
        GameObject raiz = new GameObject("PantallaFinal");
        DontDestroyOnLoad(raiz);

        Canvas canvas = raiz.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767; // por encima de todo (pausa, mensajes...)

        CanvasScaler escalador = raiz.AddComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.matchWidthOrHeight = 0.5f;

        PantallaFinal pantalla = raiz.AddComponent<PantallaFinal>();

        pantalla.blanco = CrearRect(raiz.transform, "Blanco").gameObject.AddComponent<Image>();
        pantalla.blanco.color = new Color(1f, 1f, 1f, 0f);
        pantalla.blanco.raycastTarget = true; // mientras dura, no se puede pulsar nada debajo

        Font fuente = datos.fuente;
        if (fuente == null) fuente = Resources.Load<Font>("THR/Gotica");
        if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        pantalla.texto = CrearRect(raiz.transform, "Frase").gameObject.AddComponent<Text>();
        pantalla.texto.font = fuente;
        pantalla.texto.fontSize = 72;
        pantalla.texto.alignment = TextAnchor.MiddleCenter;
        pantalla.texto.horizontalOverflow = HorizontalWrapMode.Wrap;
        pantalla.texto.color = new Color(0.25f, 0.22f, 0.2f, 0f);
        pantalla.texto.text = datos.frase;
        pantalla.texto.raycastTarget = false;

        pantalla.StartCoroutine(pantalla.Secuencia(datos));
    }

    IEnumerator Secuencia(Datos datos)
    {
        // 1. Fundido a blanco
        yield return Fundir(a => blanco.color = new Color(1f, 1f, 1f, a), 0f, 1f, datos.duracionFundido);

        // 2. Frase final sobre el blanco
        if (!string.IsNullOrEmpty(datos.frase))
        {
            if (AudioRecuerdos.Actual) AudioRecuerdos.Actual.Narrar(4);
            Color c = texto.color;
            yield return Fundir(a => texto.color = new Color(c.r, c.g, c.b, a), 0f, 1f, 1f);
            yield return new WaitForSecondsRealtime(datos.duracionFrase);
            yield return Fundir(a => texto.color = new Color(c.r, c.g, c.b, a), 1f, 0f, 1f);
        }

        if (AudioRecuerdos.Actual)
        {
            float cola = AudioRecuerdos.Actual.ColaFinal();
            if (cola > 0) yield return new WaitForSecondsRealtime(cola);
        }

        // 3. Partida terminada: se borra la fase guardada
        if (datos.borrarCheckpoint)
        {
            GestorBucle.BorrarCheckpoint();
            PlayerPrefs.Save();
        }

        // 4. Vuelta al menú principal
        Time.timeScale = 1f;
        AudioListener.pause = false;
        MenuPrincipal.volviendo = true;
        SceneManager.LoadScene(datos.escenaMenu);

        // Se espera a que el menú y su interfaz se hayan preparado
        yield return null;
        yield return null;
        yield return new WaitForSecondsRealtime(0.3f);

        if (datos.mostrarCreditos)
        {
            MenuPrincipal menu = FindFirstObjectByType<MenuPrincipal>();
            if (menu != null && menu.panelCreditos != null)
            {
                if (menu.panelSplash != null) menu.panelSplash.SetActive(false);
                if (menu.panelMenu != null) menu.panelMenu.SetActive(false);
                menu.panelCreditos.SetActive(true);
            }
        }

        // 5. El blanco se disuelve y quedan los créditos (o el menú)
        yield return Fundir(a => blanco.color = new Color(1f, 1f, 1f, a), 1f, 0f, 1.5f);
        Destroy(gameObject);
    }

    static IEnumerator Fundir(System.Action<float> aplicar, float desde, float hasta, float duracion)
    {
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            aplicar(Mathf.Lerp(desde, hasta, t / duracion));
            yield return null;
        }
        aplicar(hasta);
    }

    static RectTransform CrearRect(Transform padre, string nombre)
    {
        GameObject objeto = new GameObject(nombre, typeof(RectTransform));
        RectTransform rect = (RectTransform)objeto.transform;
        rect.SetParent(padre, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }
}
