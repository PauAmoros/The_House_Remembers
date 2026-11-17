using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class SonidosPasos : MonoBehaviour
{
    [Header("Audio")]
    public AudioSource fuenteAudio;
    public AudioClip[] sonidosPasos;

    [Range(0f, 1f)]
    public float volumen = 0.6f;

    [Header("Ritmo")]
    [Min(0.1f)]
    public float intervaloEntrePasos = 0.45f;

    private CharacterController controlador;
    private Vector3 posicionAnterior;
    private float temporizador;
    private int ultimoSonido = -1;

    private void Awake()
    {
        controlador = GetComponent<CharacterController>();
    }

    private void OnEnable()
    {
        posicionAnterior = transform.position;
        temporizador = 0f;
    }

    private void LateUpdate()
    {
        // Medimos el desplazamiento después de mover al personaje.
        Vector3 desplazamiento = transform.position - posicionAnterior;
        posicionAnterior = transform.position;

        // Ignoramos el movimiento vertical.
        desplazamiento.y = 0f;

        if (Time.deltaTime <= 0f)
            return;

        float velocidad = desplazamiento.magnitude / Time.deltaTime;

        // Comprobamos si se está pulsando alguna tecla de movimiento.
        bool pulsandoMovimiento = Keyboard.current != null
            && (Keyboard.current.wKey.isPressed
                || Keyboard.current.aKey.isPressed
                || Keyboard.current.sKey.isPressed
                || Keyboard.current.dKey.isPressed);

        // Solo hay pasos si pulsa WASD, se desplaza y está en el suelo.
        bool caminando = controlador.enabled
            && controlador.isGrounded
            && pulsandoMovimiento
            && velocidad > 0.1f;

        if (!caminando)
        {
            temporizador = 0f;
            return;
        }

        temporizador -= Time.deltaTime;

        if (temporizador <= 0f)
        {
            ReproducirPaso();
            temporizador = intervaloEntrePasos;
        }
    }

    private void ReproducirPaso()
    {
        if (fuenteAudio == null
            || sonidosPasos == null
            || sonidosPasos.Length == 0)
            return;

        int indice = Random.Range(0, sonidosPasos.Length);

        // Evita repetir el mismo sonido dos veces seguidas.
        if (sonidosPasos.Length > 1 && indice == ultimoSonido)
        {
            indice = (indice + Random.Range(1, sonidosPasos.Length))
                % sonidosPasos.Length;
        }

        ultimoSonido = indice;

        if (sonidosPasos[indice] != null)
            fuenteAudio.PlayOneShot(sonidosPasos[indice], volumen);
    }
}