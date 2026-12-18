using UnityEngine;
using UnityEngine.InputSystem;

public class Cajon : MonoBehaviour
{
    [Header("Movimiento en Eje Z")]
    [Tooltip("Distancia que se desplaza el cajón al abrirse (usa negativo si abre hacia -Z)")]
    public float desplazamientoZ = 0.4f;

    [Tooltip("Velocidad de apertura y cierre")]
    public float velocidadApertura = 5f;

    [Header("Interacción")]
    public float distanciaInteraccion = 3f;

    [Header("Sonido (Opcional)")]
    public AudioSource fuenteAudio;
    public AudioClip sonidoCajon;

    [Range(0f, 1f)]
    public float volumen = 0.8f;

    private bool estaAbierto = false;

    /// <summary>Indica si el cajón está abierto (o abriéndose).</summary>
    private bool inicializado = false;
    public bool EstaAbierto => estaAbierto;
    private Vector3 posicionCerrada;
    private Vector3 posicionAbierta;

    private void Start()
    {
        posicionCerrada = transform.localPosition;
        posicionAbierta = posicionCerrada + new Vector3(0f, 0f, desplazamientoZ);
        inicializado = true;
    }

    private void Update()
    {
        // Interpolación suave hacia la posición objetivo
        Vector3 objetivo = estaAbierto ? posicionAbierta : posicionCerrada;
        transform.localPosition = Vector3.Lerp(transform.localPosition, objetivo, Time.deltaTime * velocidadApertura);

        // Detección de la tecla E
        if (VisorObservable.Abierto || VisorObservable.CambioEsteFrame || AudioRecuerdos.Terminando) return;
        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
            return;

        Camera camara = Camera.main;
        if (camara == null)
            return;

        Ray rayo = camara.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(rayo, out RaycastHit impacto, distanciaInteraccion))
        {
            if (impacto.transform == transform || impacto.transform.IsChildOf(transform))
            {
                AlternarCajon();
            }
        }
    }

    public void AlternarCajon()
    {
        estaAbierto = !estaAbierto;

        if (fuenteAudio != null && sonidoCajon != null)
        {
            fuenteAudio.Stop();
            fuenteAudio.PlayOneShot(sonidoCajon, volumen);
        }
        else if (AudioRecuerdos.Actual)
            AudioRecuerdos.Actual.CajonEn(transform, estaAbierto, volumen);
    }

    ///<summary>
    /// Cierra el cajón sin animación (lo usa el GestorBucle al reiniciar el bucle o cambiar de fase).
    /// </summary>
    public void CerrarAlInstante()
    {
        estaAbierto = false;
        if (inicializado)
        {
            transform.localPosition = posicionCerrada;
        }
    }
}
