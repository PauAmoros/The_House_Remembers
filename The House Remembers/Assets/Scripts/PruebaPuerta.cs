using UnityEngine;
using UnityEngine.InputSystem; // Requerido para el New Input System

public class PruebaPuerta : MonoBehaviour
{
    [Header("Configuración de Rotación")]
    [Tooltip("Ángulo de apertura (ej. 90 grados hacia dentro, -90 hacia fuera)")]
    public float anguloApertura = 90f;

    [Tooltip("Velocidad de movimiento de la puerta")]
    public float velocidadApertura = 3f;

    [Header("Estado")]
    [Tooltip("Si está marcada, el jugador no podrá abrir ni cerrar la puerta hasta que se desbloquee")]
    public bool bloqueada = false;

    [Header("Prueba manual en Editor")]
    [Tooltip("Distancia máxima a la que el jugador puede interactuar")]
    public float distanciaInteraccion = 3f;

    [Header("Sonidos")]
    public AudioSource fuenteAudio;
    public AudioClip sonidoAbrir;
    public AudioClip sonidoCerrar;

    [Range(0f, 1f)]
    public float volumenSonido = 0.8f;

    private bool estaAbierta = false;
    private Quaternion rotacionCerrada;
    private Quaternion rotacionAbierta;
    private bool inicializado = false;

    /// <summary>Indica si la puerta está abierta (o abriéndose).</summary>
    public bool EstaAbierta => estaAbierta;

    /// <summary>Indica si la puerta está bloqueada actualmente.</summary>
    public bool EstaBloqueada => bloqueada;

    void Start()
    {
        // Guarda la rotación inicial como posición cerrada
        rotacionCerrada = transform.localRotation;

        // Calcula la rotación objetivo en el eje Y
        rotacionAbierta = rotacionCerrada * Quaternion.Euler(0, anguloApertura, 0);
        inicializado = true;
    }

    void Update()
    {
        // 1. Detección de la tecla E usando la nueva API
        if (!VisorObservable.Abierto && !VisorObservable.CambioEsteFrame && !AudioRecuerdos.Terminando)
            DetectarInteraccionJugador();

        // 2. Transición suave de rotación
        Quaternion objetivo = estaAbierta ? rotacionAbierta : rotacionCerrada;
        transform.localRotation = Quaternion.Slerp(transform.localRotation, objetivo, Time.deltaTime * velocidadApertura);
    }

    private void DetectarInteraccionJugador()
    {
        // Uso de Keyboard.current del New Input System
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            Camera camaraPrincipal = Camera.main;
            if (camaraPrincipal != null)
            {
                // Lanza un Raycast desde el centro de la pantalla (0.5, 0.5)
                Ray ray = camaraPrincipal.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
                RaycastHit hit;

                if (Physics.Raycast(ray, out hit, distanciaInteraccion))
                {
                    // Comprueba si el impacto es la puerta o uno de sus objetos hijo
                    if (hit.transform == transform || hit.transform.IsChildOf(transform))
                    {
                        AlternarEstadoPuerta();
                    }
                }
            }
        }
    }

    public void AlternarEstadoPuerta()
    {
        if (bloqueada) return;

        estaAbierta = !estaAbierta;

        AudioClip sonido = estaAbierta ? sonidoAbrir : sonidoCerrar;

        if (fuenteAudio != null && sonido != null)
        {
            // Evita acumular sonidos si se pulsa E varias veces.
            fuenteAudio.Stop();
            fuenteAudio.PlayOneShot(sonido, volumenSonido);
        }
    }

    /// <summary>Bloquea la puerta para impedir que el jugador la abra.</summary>
    public void BloquearPuerta()
    {
        bloqueada = true;
    }

    /// <summary>Desbloquea la puerta para que vuelva a ser interactuable.</summary>
    public void DesbloquearPuerta()
    {
        bloqueada = false;
    }

    /// <summary>
    /// Cierra la puerta sin animación (lo usa el GestorBucle al reiniciar el bucle).
    /// </summary>
    public void CerrarAlInstante()
    {
        estaAbierta = false;
        if (inicializado) transform.localRotation = rotacionCerrada;
    }
}