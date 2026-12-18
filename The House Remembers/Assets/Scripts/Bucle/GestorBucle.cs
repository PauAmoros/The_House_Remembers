using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Controla el bucle de la casa: en qué fase está el jugador, si ha resuelto el recuerdo de esa fase
/// y qué pasa al cruzar la puerta del fondo del pasillo (fundido a negro, vuelta al recibidor y cambio de fase).
///
/// Fases (GDD, apartado 7):
///   0 = Prólogo     -> al cruzar la puerta del fondo se pasa siempre a la fase 1
///   1 = Radio       -> hay que apagar la radio
///   2 = Fotografía  -> hay que girar la fotografía
///   3 = Peluche     -> hay que orientar el peluche hacia la puerta
///   4 = Epílogo     -> aparece la puerta de salida en el recibidor
///
/// Si el jugador cruza la puerta sin haber resuelto el recuerdo, repite la misma fase.
/// Los puzles solo tienen que llamar a GestorBucle.Instancia.MarcarRecuerdoResuelto() cuando se resuelvan.
/// </summary>
[DefaultExecutionOrder(-100)]
public class GestorBucle : MonoBehaviour
{
    public const int FasePrologo = 0;
    public const int FaseEpilogo = 4;
    const string ClaveCheckpoint = "TheHouseRemembers_Checkpoint";

    /// <summary>El GestorBucle de la escena, para llamarlo desde cualquier script.</summary>
    public static GestorBucle Instancia { get; private set; }

    [Header("Referencias")]
    [Tooltip("El jugador. Si se deja vacío, se busca solo en la escena.")]
    public FirstPersonController jugador;

    [Tooltip("Dónde reaparece el jugador en cada vuelta. Si se deja vacío, reaparece donde empieza la partida (recomendado).")]
    public Transform puntoAparicion;

    [Header("Fases")]
    [Tooltip("Fase con la que empieza la partida. Útil para probar directamente una fase concreta.")]
    [Range(0, 4)] public int faseInicial = 0;

    [Tooltip("Cerrar todas las puertas de la casa cada vez que el jugador vuelve al recibidor.")]
    public bool cerrarPuertasEnCadaVuelta = true;

    [Tooltip("Cerrar todos los cajones de la casa cada vez que el jugador vuelve al recibidor.")]
    public bool cerrarCajonesEnCadaVuelta = true;

    [Header("Transición")]
    [Tooltip("Segundos que tarda la pantalla en fundirse a negro (y en volver).")]
    public float duracionFundido = 0.35f;

    [Tooltip("Segundos que la pantalla se queda completamente en negro.")]
    public float tiempoEnNegro = 0.25f;

    [Header("Mensajes")]
    [TextArea] public string mensajeFallo = "Todavía hay algo que no has visto";
    [TextArea] public string mensajeRecuerdoResuelto = "Algo ha cambiado en la casa";
    public float duracionMensaje = 3f;

    [Tooltip("Fuente de los mensajes. Si se deja vacía, se usa la de Unity por defecto.")]
    public Font fuente;

    [Header("Guardado (checkpoints)")]
    [Tooltip("Si está marcado, al empezar se carga la última fase guardada en vez de 'Fase Inicial'.")]
    public bool cargarCheckpointAlEmpezar = false;

    [Header("Pruebas")]
    [Tooltip("Muestra arriba a la izquierda en qué fase estás. Desmárcalo en la versión final.")]
    public bool modoPruebas = true;

    /// <summary>Fase actual (0 a 4).</summary>
    public int FaseActual { get; private set; }
    public bool PruebaDeAudio { get; private set; }

    /// <summary>True si ya se ha resuelto el recuerdo de la fase actual.</summary>
    public bool RecuerdoResuelto { get; private set; }

    /// <summary>True mientras la pantalla está fundiéndose o en negro.</summary>
    public bool EnTransicion { get; private set; }

    /// <summary>
    /// Se lanza al empezar cada vuelta, también cuando se repite la misma fase.
    /// Sirve para devolver un puzle a su estado inicial (por ejemplo, volver a encender la radio).
    /// </summary>
    public event Action<int> AlEmpezarFase;

    /// <summary>Se lanza cuando se resuelve el recuerdo de la fase actual.</summary>
    public event Action<int> AlResolverRecuerdo;

    /// <summary>True si hay una fase guardada (para el botón "Continuar" del menú principal).</summary>
    public static bool HayCheckpoint => PlayerPrefs.GetInt(ClaveCheckpoint, -1) >= 2
        && PlayerPrefs.GetInt(ClaveCheckpoint, -1) <= FaseEpilogo;

    // Se consume en Awake. Al abrir el escenario directamente se respeta el Inspector.
    public static bool? ContinuarDesdeMenu { get; set; }

    Vector3 posicionAparicion;
    Quaternion rotacionAparicion;
    readonly List<ObjetoDeFase> objetosDeFase = new List<ObjetoDeFase>();
    readonly List<PruebaPuerta> puertas = new List<PruebaPuerta>();
    readonly List<Cajon> cajones = new List<Cajon>();
    PantallaBucle pantalla;

    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Debug.LogWarning("GestorBucle: hay más de un GestorBucle en la escena. Se ignora el de '" + name + "'.");
            enabled = false;
            return;
        }
        Instancia = this;

        pantalla = PantallaBucle.Crear(fuente);

        bool cargar = ContinuarDesdeMenu ?? cargarCheckpointAlEmpezar;
        int inicio = ContinuarDesdeMenu.HasValue ? FasePrologo : faseInicial;
        ContinuarDesdeMenu = null;
        int fase = cargar && HayCheckpoint ? PlayerPrefs.GetInt(ClaveCheckpoint) : inicio;
#if UNITY_EDITOR
        const string clavePrueba = "THR.PruebaAudio.Fase";
        int prueba = UnityEditor.SessionState.GetInt(clavePrueba, -1);
        UnityEditor.SessionState.EraseInt(clavePrueba);
        if (prueba >= 1 && prueba <= FaseEpilogo)
        {
            PruebaDeAudio = true;
            fase = prueba;
            Debug.Log("[THR] Prueba de audio en fase " + fase + ". Checkpoint protegido en esta escena.");
        }
#endif
        FaseActual = Mathf.Clamp(fase, FasePrologo, FaseEpilogo);
    }

    void Start()
    {
        // La búsqueda se hace en Start y no en Awake: en Awake la escena todavía no ha terminado de cargarse
        if (jugador == null)
        {
            var encontrados = new List<FirstPersonController>();
            BuscarEnEscena(encontrados);
            if (encontrados.Count > 0) jugador = encontrados[0];
        }
        if (jugador == null) jugador = FindAnyObjectByType<FirstPersonController>();
        if (jugador == null)
        {
            Debug.LogError("GestorBucle: no hay ningún jugador (FirstPersonController) en la escena.");
            enabled = false;
            return;
        }

        // Punto de reaparición: el que se indique o, si no, donde empieza el jugador
        Transform origen = puntoAparicion != null ? puntoAparicion : jugador.transform;
        posicionAparicion = origen.position;
        rotacionAparicion = Quaternion.Euler(0f, origen.eulerAngles.y, 0f);

        // Objetos que cambian según la fase y puertas que se cierran en cada vuelta
        BuscarEnEscena(objetosDeFase);
        BuscarEnEscena(puertas);
        BuscarEnEscena(cajones);
        foreach (ObjetoDeFase objeto in objetosDeFase) objeto.GuardarEstadoInicial();

        EmpezarFase();
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    // ------------------------------------------------------------------
    //  Métodos para llamar desde otros scripts
    // ------------------------------------------------------------------

    /// <summary>
    /// Lo llama el TriggerSalidaBucle cuando el jugador cruza la puerta del fondo del pasillo.
    /// </summary>
    public void CruzarPuertaFinal()
    {
        if (!enabled || EnTransicion || AudioRecuerdos.Terminando) return;

        bool avanza = FaseActual == FasePrologo || (RecuerdoResuelto && FaseActual < FaseEpilogo);
        bool avisarFallo = !avanza && FaseActual > FasePrologo && FaseActual < FaseEpilogo;

        StartCoroutine(Transicion(avanza, avisarFallo ? mensajeFallo : null));
    }

    /// <summary>
    /// Da por resuelto el recuerdo de la fase actual. Lo llama cada puzle al resolverse
    /// (apagar la radio, girar la fotografía, orientar el peluche).
    /// </summary>
    public void MarcarRecuerdoResuelto()
    {
        if (!enabled || RecuerdoResuelto) return;
        if (FaseActual == FasePrologo || FaseActual == FaseEpilogo) return;

        RecuerdoResuelto = true;
        Debug.Log("GestorBucle: recuerdo de la fase " + FaseActual + " resuelto.");

        // Se pone a la cola para no tapar el subtítulo que haya mostrado el puzle (la frase del padre, por ejemplo)
        EncolarMensaje(mensajeRecuerdoResuelto, duracionMensaje);

        AlResolverRecuerdo?.Invoke(FaseActual);
        ActualizarTextoPruebas();
    }

    /// <summary>
    /// Muestra un texto (subtítulo o aviso) en la parte baja de la pantalla, sustituyendo al que hubiera.
    /// </summary>
    public void MostrarMensaje(string texto, float segundos)
    {
        if (pantalla != null && !string.IsNullOrEmpty(texto)) pantalla.MostrarMensaje(texto, segundos);
    }

    /// <summary>
    /// Igual que MostrarMensaje, pero si ya hay un mensaje en pantalla espera a que termine.
    /// </summary>
    public void EncolarMensaje(string texto, float segundos)
    {
        if (pantalla != null && !string.IsNullOrEmpty(texto)) pantalla.EncolarMensaje(texto, segundos);
    }

    /// <summary>
    /// Vuelve al recibidor y repite la fase actual desde el principio (para "Reiniciar fase" del menú de pausa).
    /// </summary>
    public void ReiniciarFase()
    {
        if (!enabled || EnTransicion) return;
        StartCoroutine(Transicion(false, null));
    }

    /// <summary>Borra la fase guardada (para "Nueva partida").</summary>
    public static void BorrarCheckpoint()
    {
        PlayerPrefs.DeleteKey(ClaveCheckpoint);
    }

    // ------------------------------------------------------------------
    //  Funcionamiento interno
    // ------------------------------------------------------------------

    IEnumerator Transicion(bool avanza, string mensaje)
    {
        EnTransicion = true;
        jugador.ControlBloqueado = true;

        // 1. Fundido a negro: a partir de aquí el jugador no ve nada
        yield return pantalla.Fundir(1f, duracionFundido);

        // 2. Cambio de fase y guardado del checkpoint (F2, F3 y F4 según el GDD)
        if (avanza)
        {
            FaseActual++;
            if (FaseActual >= 2 && !PruebaDeAudio)
            {
                PlayerPrefs.SetInt(ClaveCheckpoint, FaseActual);
                PlayerPrefs.Save();
            }
            Debug.Log("GestorBucle: el jugador pasa a la fase " + FaseActual + ".");
        }
        else
        {
            Debug.Log("GestorBucle: el jugador repite la fase " + FaseActual + ".");
        }
        RecuerdoResuelto = false;

        // 3. Vuelta al recibidor y preparación de la casa para la nueva vuelta
        jugador.Teletransportar(posicionAparicion, rotacionAparicion);
        EmpezarFase();

        yield return new WaitForSecondsRealtime(tiempoEnNegro);

        // 4. Se devuelve el control y la pantalla vuelve a verse
        jugador.ControlBloqueado = false;
        yield return pantalla.Fundir(0f, duracionFundido);

        if (!string.IsNullOrEmpty(mensaje))
        {
            pantalla.MostrarMensaje(mensaje, duracionMensaje);
        }

        EnTransicion = false;
    }

    void EmpezarFase()
    {
        foreach (ObjetoDeFase objeto in objetosDeFase)
        {
            if (objeto != null) objeto.AplicarFase(FaseActual);
        }

        if (cerrarPuertasEnCadaVuelta)
        {
            foreach (PruebaPuerta puerta in puertas)
            {
                if (puerta != null) puerta.CerrarAlInstante();
            }
        }

        if (cerrarCajonesEnCadaVuelta)
        {
            foreach (Cajon cajon in cajones)
            {
                if (cajon != null) cajon.CerrarAlInstante();
            }
        }

        AlEmpezarFase?.Invoke(FaseActual);
        ActualizarTextoPruebas();
    }

    // Al marcar/desmarcar "Modo Pruebas" durante el Play, el texto se actualiza al instante
    void OnValidate()
    {
        if (Application.isPlaying) ActualizarTextoPruebas();
    }

    void ActualizarTextoPruebas()
    {
        if (pantalla == null) return;

        if (!modoPruebas || !Debug.isDebugBuild)
        {
            pantalla.TextoPruebas(null);
            return;
        }

        pantalla.TextoPruebas("Fase " + FaseActual + " · " + NombreFase(FaseActual));
    }

    public static string NombreFase(int fase)
    {
        switch (fase)
        {
            case 0: return "Prólogo";
            case 1: return "Recuerdo I";
            case 2: return "Recuerdo II";
            case 3: return "Recuerdo III";
            case 4: return "Epílogo";
            default: return "?";
        }
    }

    /// <summary>Busca componentes en las escenas cargadas, incluidos los de objetos desactivados.</summary>
    static void BuscarEnEscena<T>(List<T> resultado) where T : Component
    {
        resultado.Clear();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene escena = SceneManager.GetSceneAt(i);
            if (!escena.IsValid() || !escena.isLoaded) continue;

            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                resultado.AddRange(raiz.GetComponentsInChildren<T>(true));
            }
        }
    }
}
