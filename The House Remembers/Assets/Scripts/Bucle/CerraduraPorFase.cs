using UnityEngine;


/// Mantiene una puerta cerrada con llave hasta cierta fase.
/// Va en el objeto de la puerta (por ejemplo, la del dormitorio de los padres, que se abre a partir de la fase 2).
/// El script PruebaPuerta puede estar en el mismo objeto o en una pieza de dentro: se busca solo.
/// Mientras está cerrada, al pulsar E sale un aviso.

public class CerraduraPorFase : MonoBehaviour
{
    [Tooltip("Fase a partir de la cual se puede abrir la puerta")]
    [Range(0, 5)] public int faseDesbloqueo = 2;

    [Tooltip("Si está marcada, la puerta volverá a cerrarse con llave durante la Fase 4 (Epílogo)")]
    public bool cerrarEnEpilogo = false;

    [Tooltip("Aviso al intentar abrirla mientras está cerrada")]
    public string mensajeCerrada = "Está cerrada.";
    public float duracionMensaje = 2f;

    [Tooltip("Opcional: sonido de picaporte al intentar abrirla")]
    public AudioClip sonidoCerrada;

    public float distanciaInteraccion = 3f;

    /// True mientras la puerta no se puede abrir.
    public bool Cerrada
    {
        get
        {
            if (GestorBucle.Instancia == null) return false;
            int fase = GestorBucle.Instancia.FaseActual;
            if (fase < faseDesbloqueo) return true;
            if (cerrarEnEpilogo && fase == GestorBucle.FaseEpilogo) return true;
            return false;
        }
    }

    PruebaPuerta[] puertas;
    BloqueoEnEpilogo bloqueoEpilogo;
    bool suscrito;

    void Awake()
    {
        puertas = GetComponentsInChildren<PruebaPuerta>(true);

        if (puertas.Length == 0)
            Debug.LogWarning("CerraduraPorFase: '" + name + "' no tiene ningún script PruebaPuerta (ni en sus hijos).");
        else if (puertas.Length > 1)
            Debug.LogWarning("CerraduraPorFase: '" + name + "' tiene " + puertas.Length + " scripts PruebaPuerta. Deja solo uno, o la puerta hará cosas raras.");
    }

    void Start()
    {
        if (GestorBucle.Instancia != null)
        {
            GestorBucle.Instancia.AlEmpezarFase += AplicarFase;
            suscrito = true;
            AplicarFase(GestorBucle.Instancia.FaseActual);
        }
        else { AplicarFase(0); }
        
    }

    void OnDestroy()
    {
        if (suscrito && GestorBucle.Instancia != null) GestorBucle.Instancia.AlEmpezarFase -= AplicarFase;
    }

    // Solo se cambia al empezar cada vuelta (no en cada frame) para no pelearse con el menú de pausa,
    // que también desactiva las puertas mientras está abierto
    void AplicarFase(int fase)
    {
        // Con el script de la puerta desactivado, la E no la abre
        foreach (PruebaPuerta puerta in puertas)
        {
            if (puerta != null) puerta.enabled = !Cerrada;
        }
    }

    void Update()
    {
        if (!Cerrada) return;

        if (UtilBucle.PulsadoE(transform, distanciaInteraccion))
        {
            UtilBucle.Subtitulo(mensajeCerrada, duracionMensaje);
            if (sonidoCerrada != null) AudioSource.PlayClipAtPoint(sonidoCerrada, transform.position);
        }
    }
}
