using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Recuerdo I (fase 1): el padre y la radio. Va en la radio del salón (Old Radio), que necesita un Collider.
///
/// Secuencia:
///  1. La nota del padre está oculta en la sombra (RevelarConLinterna) y aparece al iluminarla con la linterna.
///  2. Al leer la nota, la radio se vuelve interactuable (sale la mano en la mira).
///  3. Con E se apaga: suena la frase del padre con subtítulo y el recuerdo queda resuelto.
///
/// El sonido de la radio lo pone AudioRecuerdos y se para solo al resolverse el recuerdo.
/// </summary>
public class PuzleRadio : MonoBehaviour
{
    [Tooltip("Fase en la que está este puzle")]
    [Range(1, 3)] public int fase = 1;

    [Header("Requisito")]
    [Tooltip("Nota que hay que leer antes de poder apagar la radio. Vacío = se puede apagar desde el principio de la fase")]
    public Observable notaRequerida;

    [Header("Interacción")]
    public string textoInteraccion = "[E] Apagar la radio";
    public float distanciaInteraccion = 3f;

    [Header("Al apagarla")]
    [TextArea] public string frasePadre = "\"La separación no fue culpa vuestra.\"";
    public float duracionFrase = 5f;

    [Tooltip("Opcional: voz del padre (por ejemplo Resources/THR/RecuerdoPadre)")]
    public AudioClip vozPadre;

    [Header("Eventos (para luces y sonidos)")]
    [Tooltip("Al leer la nota, cuando la radio pasa a ser interactuable (subir la discusión, halo de la radio...)")]
    public UnityEvent alActivarse;

    [Tooltip("Al apagar la radio (devolver la luz al salón...)")]
    public UnityEvent alApagar;

    /// <summary>True si en esta vuelta la radio ya se puede apagar.</summary>
    public bool Activa { get; private set; }

    /// <summary>True si en esta vuelta ya se ha apagado.</summary>
    public bool Apagada { get; private set; }

    AlObservar observadorNota;
    bool suscrito;

    bool EnSuFase => GestorBucle.Instancia != null && GestorBucle.Instancia.FaseActual == fase;

    void Start()
    {
        if (notaRequerida != null)
        {
            observadorNota = UtilBucle.Observador(notaRequerida);
            observadorNota.AlCerrarse += AlLeerNota;
        }

        if (GestorBucle.Instancia != null)
        {
            GestorBucle.Instancia.AlEmpezarFase += Reiniciar;
            suscrito = true;
            Reiniciar(GestorBucle.Instancia.FaseActual);
        }
    }

    void OnDestroy()
    {
        if (suscrito && GestorBucle.Instancia != null) GestorBucle.Instancia.AlEmpezarFase -= Reiniciar;
        if (observadorNota != null) observadorNota.AlCerrarse -= AlLeerNota;
    }

    void Reiniciar(int faseActual)
    {
        Activa = false;
        Apagada = false;
        UtilBucle.PonerInteractuable(gameObject, false, null);

        // Sin nota de requisito, la radio se puede apagar desde que empieza la fase
        if (faseActual == fase && notaRequerida == null) Activar();
    }

    void AlLeerNota(AlObservar nota)
    {
        if (EnSuFase && !Activa && !Apagada) Activar();
    }

    void Activar()
    {
        Activa = true;
        UtilBucle.PonerInteractuable(gameObject, true, textoInteraccion);
        alActivarse?.Invoke();
    }

    void Update()
    {
        if (!Activa || Apagada || !EnSuFase) return;

        if (UtilBucle.PulsadoE(transform, distanciaInteraccion)) Apagar();
    }

    void Apagar()
    {
        Apagada = true;
        UtilBucle.PonerInteractuable(gameObject, false, null);

        if (AudioRecuerdos.Actual) AudioRecuerdos.Actual.Narrar(1);
        else UtilBucle.Reproducir(vozPadre);
        UtilBucle.Subtitulo(frasePadre, duracionFrase);
        GestorBucle.Instancia.MarcarRecuerdoResuelto();
        alApagar?.Invoke();
    }
}
