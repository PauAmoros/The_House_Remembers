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
            menu = FindFirstObjectByType<MenuPrincipal>();
            foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if (b.gameObject.scene != gameObject.scene) continue;
                if (b.transform.parent == menu.panelMenu.transform)
                {
                    b.gameObject.SetActive(false);
                    continue;
                }
                var texto = b.GetComponentInChildren<TMP_Text>(true);
                if (!texto) continue;
                texto.enabled = false;
                Estilo(b, texto.text);
            }
            CrearPrincipal();
            foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if (t.gameObject.scene != gameObject.scene) continue;
                if (t.name == "Indicación")
                {
                    t.enabled = false;
                    Rotulo(t.transform, t.text, 48).color = new Color(1f, .94f, .81f);
                    continue;
                }
                if (t.name == "Desarrolladores" && gotica)
                {
                    Rotulo(t.transform, t.text, 54, true);
                    t.enabled = false;
                    continue;
                }
                if (t.name != "Título") continue;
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
            Opcion("Opciones",.28f,AbrirOpciones);
            Opcion("Volver al menú",.16f,()=>{ Pausar(false); MenuPrincipal.volviendo = true; SceneManager.LoadScene("MenuPrincipal"); });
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
        AplicarAjustes();
        CrearVentanas(canvas.transform);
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
        if (ocupado) return;
        bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        if (opciones.activeSelf || confirmacion.activeSelf)
        {
            if (escape) Cambiar(CerrarVentana);
            return;
        }
        if (menu)
        {
            if (escape && menu.panelCreditos.activeSelf) menu.MostrarMenu();
            return;
        }
        if (!bucle || bucle.EnTransicion || VisorObservable.Abierto || VisorObservable.CambioEsteFrame) return;
        if (escape)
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

    Sprite circulo;
    void OnDestroy()
    {
        if (circulo)
        {
            Destroy(circulo.texture);
            Destroy(circulo);
        }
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

    MenuPrincipal menu;
    GameObject opciones, confirmacion;

    Button CrearBoton(Transform padre, string nombre, float x, float y, float ancho, System.Action accion, bool fundir = true)
    {
        var caja = Caja(padre, nombre, x, y, ancho, .078f);
        caja.gameObject.AddComponent<Image>();
        var boton = caja.gameObject.AddComponent<Button>();
        Estilo(boton, nombre);
        if (fundir) boton.onClick.AddListener(() => Cambiar(accion));
        else boton.onClick.AddListener(() => accion());
        return boton;
    }

    void CrearPrincipal()
    {
        var panel = menu.panelMenu.transform;
        CrearBoton(panel,"NUEVA PARTIDA",.065f,.414f,.41f, () =>
        {
            if (GestorBucle.HayCheckpoint) MostrarVentana(confirmacion);
            else Iniciar(false);
        });
        var continuar = CrearBoton(panel,"CONTINUAR",.065f,.326f,.41f, () => Iniciar(true));
        continuar.interactable = GestorBucle.HayCheckpoint;
        CrearBoton(panel,"OPCIONES",.065f,.238f,.41f,AbrirOpciones);
        // Créditos y Salir ya tienen fundido y sonido en MenuPrincipal.
        CrearBoton(panel,"CRÉDITOS",.065f,.15f,.41f,menu.MostrarCreditos,false);
        CrearBoton(panel,"SALIR",.065f,.062f,.41f,menu.Salir,false);
    }

    void Iniciar(bool continuar)
    {
        if (continuar && !GestorBucle.HayCheckpoint) return;
        if (!Application.CanStreamedLevelBeLoaded("escenario"))
        {
            Debug.LogError("Añade escenario a la lista de escenas del perfil activo.");
            return;
        }
        if (!continuar)
        {
            GestorBucle.BorrarCheckpoint();
            PlayerPrefs.Save();
        }
        GestorBucle.ContinuarDesdeMenu = continuar;
        SceneManager.LoadScene("escenario");
    }

    GameObject Ventana(Transform padre, string nombre)
    {
        var panel = Caja(padre,nombre,0,0,1,1).gameObject;
        panel.AddComponent<Image>().color = new Color(.025f,.042f,.052f,.98f);
        Rotulo(Caja(panel.transform,"Cabecera",.1f,.72f,.8f,.17f),nombre,88);
        panel.SetActive(false);
        return panel;
    }

    void CrearVentanas(Transform padre)
    {
        opciones = Ventana(padre,"Opciones");
        Fila("Volumen general","Volumen",.595f,100,0,100," %");
        Fila("FOV de la cámara","FOV",.48f,60,45,100,"°");
        Fila("Sensibilidad del ratón","Raton",.365f,20,5,60,"");
        Fila("Tamaño de los subtítulos","Texto",.25f,40,24,52,"");
        CrearBoton(opciones.transform,"Volver",.35f,.09f,.30f,CerrarVentana);
        confirmacion = Ventana(padre,"Nueva partida");
        Rotulo(Caja(confirmacion.transform,"Aviso",.08f,.45f,.84f,.22f),
            "Se borrará la fase guardada. ¿Quieres empezar de nuevo?",46);
        CrearBoton(confirmacion.transform,"Cancelar",.14f,.27f,.32f,CerrarVentana);
        CrearBoton(confirmacion.transform,"Empezar",.54f,.27f,.32f,()=>Iniciar(false));
    }

    void MostrarVentana(GameObject panel)
    {
        if (menu) menu.panelMenu.SetActive(false);
        else pausa.SetActive(false);
        panel.SetActive(true);
    }

    void AbrirOpciones() => MostrarVentana(opciones);

    void CerrarVentana()
    {
        opciones.SetActive(false);
        confirmacion.SetActive(false);
        if (menu) menu.panelMenu.SetActive(true);
        else pausa.SetActive(true);
        PlayerPrefs.Save();
    }

    // Un único sprite compartido por los cuatro controles, sin recursos externos.
    Sprite CirculoBarra()
    {
        if (circulo) return circulo;
        const int lado = 64;
        var textura = new Texture2D(lado, lado, TextureFormat.RGBA32, false);
        textura.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < lado; y++)
        for (int x = 0; x < lado; x++)
        {
            float distancia = new Vector2(x - 31.5f, y - 31.5f).magnitude;
            textura.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(31.5f - distancia)));
        }
        textura.Apply();
        circulo = Sprite.Create(textura, new Rect(0, 0, lado, lado), Vector2.one * .5f,
                                100f, 0, SpriteMeshType.FullRect);
        return circulo;
    }

    void Fila(string etiqueta, string clave, float y, int inicial, int minimo, int maximo, string unidad)
    {
        var panel = opciones.transform;
        Rotulo(Caja(panel, etiqueta, .095f, y, .395f, .078f), etiqueta, 44, true);
        var valor = Rotulo(Caja(panel, "Valor " + clave, .84f, y, .12f, .078f), "", 36);
        valor.color = new Color(1f, .94f, .81f);

        // Toda la altura de la fila admite clic y arrastre.
        var area = Caja(panel, "Barra " + clave, .51f, y, .31f, .078f);
        area.gameObject.AddComponent<Image>().color = Color.clear;
        var pista = Caja(area, "Pista", 0, .435f, 1, .13f);
        var fondo = pista.gameObject.AddComponent<Image>();
        fondo.color = new Color(.3f, .35f, .37f);
        fondo.raycastTarget = false;
        var relleno = Caja(pista, "Nivel", 0, 0, 1, 1).gameObject.AddComponent<Image>();
        relleno.color = new Color(.93f, .87f, .73f);
        relleno.raycastTarget = false;

        var control = Caja(area, "Indicador", 0, .5f, 0, 0);
        control.sizeDelta = new Vector2(30, 30);
        var punto = control.gameObject.AddComponent<Image>();
        punto.sprite = CirculoBarra();
        var barra = area.gameObject.AddComponent<Slider>();
        barra.targetGraphic = punto;
        barra.fillRect = relleno.rectTransform;
        barra.handleRect = control;
        barra.direction = Slider.Direction.LeftToRight;
        barra.wholeNumbers = true;
        barra.maxValue = maximo;
        barra.minValue = minimo;
        var colores = barra.colors;
        colores.normalColor = new Color(1f, .96f, .86f);
        colores.highlightedColor = Color.white;
        colores.pressedColor = new Color(1f, .75f, .44f);
        colores.selectedColor = new Color(1f, .84f, .56f);
        barra.colors = colores;

        string pref = "THR_" + clave;
        void Mostrar(int n)
        {
            valor.text = clave == "Raton" ? (n / 10f).ToString("0.0") : n + unidad;
        }
        barra.SetValueWithoutNotify(PlayerPrefs.GetInt(pref, inicial));
        Mostrar(Mathf.RoundToInt(barra.value));
        barra.onValueChanged.AddListener(v =>
        {
            int n = Mathf.RoundToInt(v);
            PlayerPrefs.SetInt(pref, n);
            Mostrar(n);
            AplicarAjustes();
        });
    }

    void AplicarAjustes()
    {
        AudioListener.volume = PlayerPrefs.GetInt("THR_Volumen",100) / 100f;
        if (!bucle) return;
        if (Camera.main) Camera.main.fieldOfView = PlayerPrefs.GetInt("THR_FOV",60);
        var jugador = FindFirstObjectByType<FirstPersonController>();
        if (jugador) jugador.mouseSensitivity = PlayerPrefs.GetInt("THR_Raton",20) / 10f;
        var pantalla = FindFirstObjectByType<PantallaBucle>();
        if (!pantalla) return;
        var mensaje = pantalla.transform.Find("Mensaje/Texto");
        if (mensaje) mensaje.GetComponent<UnityEngine.UI.Text>().fontSize = PlayerPrefs.GetInt("THR_Texto",40);
    }
}
