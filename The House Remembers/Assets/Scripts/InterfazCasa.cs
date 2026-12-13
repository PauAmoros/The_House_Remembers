using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public class InterfazCasa : MonoBehaviour
{
    AudioSource musica, click;
    Image negro;
    Font gotica;
    GameObject pausa;
    GestorBucle bucle;
    bool ocupado, pausado;
    CursorLockMode bloqueo;
    bool cursorVisible;
    float escala;
    AudioSource radio, golpes;
    int faseAnterior;
    float siguienteGolpe;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= Preparar;
        SceneManager.sceneLoaded += Preparar;
    }

    static void Preparar(Scene escena, LoadSceneMode modo)
    {
        if (escena.name != "escenario" && escena.name != "MenuPrincipal") return;
        var objeto = new GameObject("Interfaz y sonido");
        SceneManager.MoveGameObjectToScene(objeto, escena);
        objeto.AddComponent<InterfazCasa>();
    }

    static AudioSource Fuente(GameObject destino, string nombre, float volumen, bool repetir = false)
    {
        var audio = destino.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.clip = Resources.Load<AudioClip>("THR/" + nombre);
        audio.volume = volumen;
        audio.loop = repetir;
        return audio;
    }

    static RectTransform Caja(Transform padre, string nombre, float x, float y, float ancho, float alto)
    {
        var rect = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(padre, false);
        rect.anchorMin = new Vector2(x,y);
        rect.anchorMax = new Vector2(x+ancho,y+alto);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    UnityEngine.UI.Text Rotulo(Transform padre, string texto, int tam, bool titulo = false)
    {
        var t = Caja(padre,"Rótulo",0,0,1,1).gameObject.AddComponent<UnityEngine.UI.Text>();
        t.font = gotica;
        t.text = texto;
        t.alignment = titulo ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 10;
        t.resizeTextMaxSize = tam;
        t.fontSize = tam;
        t.color = titulo ? new Color(1,.94f,.81f) : Color.white;
        t.raycastTarget = false;
        return t;
    }

    void Estilo(Button boton, string nombre)
    {
        var fondo = boton.GetComponent<Image>();
        fondo.color = Color.clear;
        fondo.raycastTarget = true;
        var texto = Rotulo(boton.transform,nombre,54);
        boton.targetGraphic = texto;
        var colores = boton.colors;
        colores.normalColor = new Color(.8f,.77f,.7f);
        colores.highlightedColor = new Color(1,.96f,.82f);
        colores.selectedColor = colores.highlightedColor;
        colores.pressedColor = new Color(.66f,.39f,.23f);
        boton.colors = colores;
    }

    void Start()
    {
        gotica = Resources.Load<Font>("THR/Gotica");
        if (!gotica) gotica = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        musica = Fuente(gameObject,"Menu",.42f,true);
        click = Fuente(gameObject,"Click",.65f);
        musica.ignoreListenerPause = click.ignoreListenerPause = true;
        var canvas = new GameObject("Capa de interfaz",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.transform.SetParent(transform,false);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        scaler.matchWidthOrHeight = .5f;
        if (gameObject.scene.name == "MenuPrincipal")
        {
            musica.Play();
            foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if (b.gameObject.scene != gameObject.scene) continue;
                var texto = b.GetComponentInChildren<TMP_Text>(true);
                if (!texto) continue;
                texto.enabled = false;
                Estilo(b, texto.text);
            }
            foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if (t.name != "Título" || t.gameObject.scene != gameObject.scene) continue;
                t.enabled = false;
                var titulo = Rotulo(t.transform,t.text,128,true);
                if (t.transform.parent.name == "PanelSplash") titulo.alignment = TextAnchor.MiddleCenter;
            }
        }
        else
        {
            if (!FindAnyObjectByType<EventSystem>())
            {
                var eventos = new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
                eventos.transform.SetParent(transform,false);
            }
            pausa = Caja(canvas.transform,"Pausa",0,0,1,1).gameObject;
            pausa.AddComponent<Image>().color = new Color(.02f,.04f,.05f,.91f);
            Rotulo(Caja(pausa.transform,"Título",.12f,.64f,.65f,.2f),"Pausa",120,true);
            Opcion("Reanudar",.52f,()=>Pausar(false));
            Opcion("Reiniciar fase",.40f,()=>{ Pausar(false); bucle.ReiniciarFase(); });
            Opcion("Volver al menú",.28f,()=>{ Pausar(false); MenuPrincipal.volviendo = true; SceneManager.LoadScene("MenuPrincipal"); });
            pausa.SetActive(false);
            bucle = GestorBucle.Instancia;
            if (bucle)
            {
                faseAnterior = bucle.FaseActual;
                bucle.AlEmpezarFase += Fase;
                bucle.AlResolverRecuerdo += Silenciar;
                Fase(faseAnterior);
            }
        }
        negro = Caja(canvas.transform,"Fundido",0,0,1,1).gameObject.AddComponent<Image>();
        negro.color = Color.clear;
        negro.raycastTarget = false;
    }

    void Opcion(string nombre,float y,System.Action accion)
    {
        var caja = Caja(pausa.transform,nombre,.09f,y,.39f,.095f);
        caja.gameObject.AddComponent<Image>();
        var boton = caja.gameObject.AddComponent<Button>();
        Estilo(boton,nombre);
        boton.onClick.AddListener(()=>Cambiar(accion));
    }

    public void Cambiar(System.Action accion, bool conClick = true)
    {
        if (!ocupado) StartCoroutine(Transicion(accion,conClick));
    }

    IEnumerator Transicion(System.Action accion,bool conClick)
    {
        ocupado = true;
        negro.raycastTarget = true;
        if (conClick) click.Play();
        yield return Fundir(0,1);
        accion();
        yield return Fundir(1,0);
        negro.raycastTarget = false;
        ocupado = false;
    }

    IEnumerator Fundir(float inicio,float fin)
    {
        for(float t=0;t<.28f;t+=Time.unscaledDeltaTime)
        {
            negro.color = new Color(0,0,0,Mathf.SmoothStep(inicio,fin,t/.28f));
            yield return null;
        }
        negro.color = new Color(0,0,0,fin);
    }

    readonly System.Collections.Generic.List<MonoBehaviour> suspendidos = new();

    void Pausar(bool valor)
    {
        if (valor)
        {
            foreach (var script in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (!script.enabled || script.gameObject.scene != gameObject.scene) continue;
                if (script is FirstPersonController || script is Cajon || script is Luces ||
                    script is Linterna || script is PruebaPuerta || script is InterruptorLuz ||
                    script is GestorBucle || script is Mira || script is SonidosPasos)
                {
                    suspendidos.Add(script);
                    script.enabled = false;
                }
            }
            escala = Time.timeScale;
            bloqueo = Cursor.lockState;
            cursorVisible = Cursor.visible;
            musica.Play();
        }
        else
        {
            foreach (var script in suspendidos)
                if (script) script.enabled = true;
            suspendidos.Clear();
            musica.Stop();
        }
        pausado = valor;
        pausa.SetActive(valor);
        Time.timeScale = valor ? 0 : escala;
        AudioListener.pause = valor;
        Cursor.lockState = valor ? CursorLockMode.None : bloqueo;
        Cursor.visible = valor || cursorVisible;
    }

    void Update()
    {
        if (!bucle || ocupado || bucle.EnTransicion) return;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (pausado) Cambiar(()=>Pausar(false),false);
            else if (Time.timeScale > 0) Pausar(true);
        }
        if (!pausado && golpes && golpes.isActiveAndEnabled && bucle.FaseActual == 3 &&
            !bucle.RecuerdoResuelto && Time.time >= siguienteGolpe)
        {
            golpes.Play();
            siguienteGolpe = Time.time + 12;
        }
    }

    AudioSource Espacial(string objeto,string clip)
    {
        var destino = GameObject.Find(objeto);
        if (!destino)
        {
            Debug.LogWarning("No se encuentra el objeto activo " + objeto);
            return null;
        }
        var a = Fuente(destino,clip,.52f,clip=="Radio");
        a.spatialBlend = 1;
        a.rolloffMode = AudioRolloffMode.Linear;
        a.maxDistance = 11;
        a.dopplerLevel = 0;
        return a;
    }

    void Silenciar(int fase)
    {
        if (radio) radio.Stop();
        if (golpes) golpes.Stop();
    }

    void Fase(int fase)
    {
        Silenciar(fase);
        if (fase > faseAnterior) click.PlayOneShot(Resources.Load<AudioClip>("THR/Bucle"));
        faseAnterior = fase;
        if (fase == 1)
        {
            if (!radio) radio = Espacial("Old Radio","Radio");
            if (radio && radio.isActiveAndEnabled) radio.Play();
        }
        if (fase == 3)
        {
            if (!golpes) golpes = Espacial("teddy_bear","Peluche");
            siguienteGolpe = Time.time + 2;
        }
    }

    void OnDestroy()
    {
        if (bucle)
        {
            bucle.AlEmpezarFase -= Fase;
            bucle.AlResolverRecuerdo -= Silenciar;
        }
        if (pausado)
        {
            Time.timeScale = escala;
            AudioListener.pause = false;
            Cursor.lockState = bloqueo;
            Cursor.visible = cursorVisible;
        }
    }
}
