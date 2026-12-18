using UnityEngine;

/// <summary>
/// Bloquea una puerta al llegar a la Fase 4 (Epílogo), impidiendo que se abra
/// y mostrando el subtítulo "Está cerrada." al pulsar E.
/// </summary>
public class BloqueoEnEpilogo : MonoBehaviour
{
    [Header("Configuración")]
    [Tooltip("Fase en la que esta puerta se bloquea (4 = Epílogo)")]
    public int faseBloqueo = GestorBucle.FaseEpilogo;

    [Tooltip("Aviso al intentar abrirla en el epílogo")]
    public string mensajeCerrada = "Está cerrada.";
    public float duracionMensaje = 2f;

    [Tooltip("Opcional: sonido de picaporte al intentar abrirla")]
    public AudioClip sonidoCerrada;

    public float distanciaInteraccion = 3f;

    public bool BloqueadaAhora =>
        GestorBucle.Instancia != null && GestorBucle.Instancia.FaseActual == faseBloqueo;

    PruebaPuerta[] puertas;
    bool suscrito;

    void Awake()
    {
        puertas = GetComponentsInChildren<PruebaPuerta>(true);
    }

    void Start()
    {
        if (GestorBucle.Instancia != null)
        {
            GestorBucle.Instancia.AlEmpezarFase += AplicarFase;
            suscrito = true;
            AplicarFase(GestorBucle.Instancia.FaseActual);
        }
    }

    void OnDestroy()
    {
        if (suscrito && GestorBucle.Instancia != null)
            GestorBucle.Instancia.AlEmpezarFase -= AplicarFase;
    }

    void AplicarFase(int fase)
    {
        bool bloquear = fase == faseBloqueo;
        foreach (PruebaPuerta puerta in puertas)
        {
            if (puerta != null)
                puerta.enabled = !bloquear;
        }
    }

    void Update()
    {
        if (!BloqueadaAhora) return;

        if (UtilBucle.PulsadoE(transform, distanciaInteraccion))
        {
            UtilBucle.Subtitulo(mensajeCerrada, duracionMensaje);
            if (sonidoCerrada != null)
                AudioSource.PlayClipAtPoint(sonidoCerrada, transform.position);
        }
    }
}
