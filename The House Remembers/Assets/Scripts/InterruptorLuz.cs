using UnityEngine;
using UnityEngine.InputSystem;

public class InterruptorLuz : MonoBehaviour
{
    [Header("Luz")]
    public Light luzControlada;

    [Header("Interacción")]
    public float distanciaInteraccion = 3f;

    [Header("Sonido")]
    public AudioSource fuenteAudio;
    public AudioClip sonidoSwitch;

    [Range(0f, 1f)]
    public float volumen = 0.8f;

    private void Update()
    {
        if (Keyboard.current == null
            || !Keyboard.current.eKey.wasPressedThisFrame)
            return;

        Camera camara = Camera.main;

        if (camara == null)
            return;

        // Detecta el objeto al que apunta el centro de la pantalla.
        Ray rayo = camara.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        if (Physics.Raycast(
            rayo,
            out RaycastHit impacto,
            distanciaInteraccion))
        {
            // Acepta el interruptor o cualquiera de sus hijos.
            if (impacto.transform == transform
                || impacto.transform.IsChildOf(transform))
            {
                AlternarLuz();
            }
        }
    }

    public void AlternarLuz()
    {
        if (luzControlada == null)
            return;

        // Cambia el estado actual de la luz.
        luzControlada.enabled = !luzControlada.enabled;

        // Reproduce el clic al encender o apagar.
        if (fuenteAudio != null && sonidoSwitch != null)
        {
            fuenteAudio.Stop();
            fuenteAudio.PlayOneShot(sonidoSwitch, volumen);
        }
    }
}