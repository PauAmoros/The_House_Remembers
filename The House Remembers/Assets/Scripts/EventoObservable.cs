using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Observable))]
public class EventoObservable : MonoBehaviour
{
    [Header("Interacción")]
    [Tooltip("Debe coincidir con la distancia de interacción de Mira.cs")]
    public float distanciaInteraccion = 3f;

    [Header("Puerta asociada (Aviso mientras esté bloqueada)")]
    [Tooltip("Opcional: puerta que se mantiene bloqueada hasta leer esta nota")]
    public PruebaPuerta puertaBloqueada;

    [Tooltip("Aviso al intentar abrir la puerta mientras sigue bloqueada")]
    public string mensajePuertaCerrada = "Está cerrada.";
    public float duracionMensaje = 2f;

    [Tooltip("Opcional: sonido de picaporte al intentar abrirla bloqueada")]
    public AudioClip sonidoPuertaCerrada;

    [Header("Eventos de esta nota")]
    [Tooltip("Se dispara justo al abrir esta nota en el visor")]
    public UnityEvent alAbrir;

    [Tooltip("Se dispara cuando el jugador cierra el visor tras leer esta nota")]
    public UnityEvent alCerrar;

    private bool estaSiendoLeido = false;

    void Update()
    {
        // 1. Si estaba leyendo ESTA nota y el visor ya se ha cerrado, lanza alCerrar
        if (estaSiendoLeido && !VisorObservable.Abierto)
        {
            estaSiendoLeido = false;
            alCerrar?.Invoke();
            return;
        }

        // 2. Si hay una puerta asignada y sigue bloqueada, mostrar subtítulo al intentar abrirla con E
        if (!VisorObservable.Abierto && puertaBloqueada != null && puertaBloqueada.EstaBloqueada)
        {
            if (UtilBucle.PulsadoE(puertaBloqueada.transform, distanciaInteraccion))
            {
                UtilBucle.Subtitulo(mensajePuertaCerrada, duracionMensaje);
                if (sonidoPuertaCerrada != null)
                    AudioSource.PlayClipAtPoint(sonidoPuertaCerrada, puertaBloqueada.transform.position);
            }
        }

        // 3. Detecta la pulsación de E mirando a ESTA nota
        if (!estaSiendoLeido && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            Camera camara = Camera.main;
            if (camara == null) return;

            Ray rayo = camara.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            foreach (RaycastHit impacto in Physics.RaycastAll(rayo, distanciaInteraccion))
            {
                if (impacto.transform == transform || impacto.transform.IsChildOf(transform))
                {
                    estaSiendoLeido = true;
                    alAbrir?.Invoke();
                    break;
                }
            }
        }
    }
}