using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Funciones comunes que usan los puzles del bucle (no va en ningún objeto).
/// </summary>
public static class UtilBucle
{
    static AudioSource fuenteVoces;

    /// <summary>
    /// True si en este frame el jugador ha pulsado E mirando a 'objetivo' (o a uno de sus hijos).
    /// No reacciona con el juego en pausa ni con el visor de notas abierto.
    /// </summary>
    public static bool PulsadoE(Transform objetivo, float distancia)
    {
        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return false;
        if (Time.timeScale <= 0f || VisorObservable.Abierto || VisorObservable.CambioEsteFrame) return false;
        return Apunta(objetivo, distancia);
    }

    /// <summary>True si el centro de la pantalla apunta a 'objetivo' (o a uno de sus hijos) a menos de 'distancia'.</summary>
    public static bool Apunta(Transform objetivo, float distancia)
    {
        Camera camara = Camera.main;
        if (camara == null || objetivo == null) return false;

        // RaycastAll, como en Luces: detecta el objeto aunque otro collider lo tape un poco.
        // Se ignoran los triggers (zonas invisibles) para que no bloqueen el rayo.
        Ray rayo = camara.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] impactos = Physics.RaycastAll(rayo, distancia, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit impacto in impactos)
        {
            if (impacto.transform == objetivo || impacto.transform.IsChildOf(objetivo)) return true;
        }
        return false;
    }

    /// <summary>
    /// Pone o quita el componente Interactuable (el icono de la mano de la mira).
    /// Así un objeto solo se ve interactuable cuando de verdad se puede usar.
    /// </summary>
    public static void PonerInteractuable(GameObject objeto, bool interactuable, string texto)
    {
        if (objeto == null) return;
        Interactuable componente = objeto.GetComponent<Interactuable>();

        if (interactuable)
        {
            if (componente == null) componente = objeto.AddComponent<Interactuable>();
            componente.texto = texto;
        }
        else if (componente != null)
        {
            Object.Destroy(componente);
        }
    }

    /// <summary>Devuelve el AlObservar de un Observable, y lo añade si no lo tiene.</summary>
    public static AlObservar Observador(Observable observable)
    {
        if (observable == null) return null;
        AlObservar observador = observable.GetComponent<AlObservar>();
        if (observador == null) observador = observable.gameObject.AddComponent<AlObservar>();
        return observador;
    }

    /// <summary>Reproduce un sonido sin posición (voces, frases de recuerdo). No hace nada si el clip es null.</summary>
    public static void Reproducir(AudioClip clip, float volumen = 1f)
    {
        if (clip == null) return;
        if (fuenteVoces == null)
        {
            GameObject objeto = new GameObject("Voces del bucle");
            fuenteVoces = objeto.AddComponent<AudioSource>();
            fuenteVoces.playOnAwake = false;
            fuenteVoces.spatialBlend = 0f;
        }
        fuenteVoces.PlayOneShot(clip, volumen);
    }

    /// <summary>Muestra un subtítulo con el GestorBucle (si existe y el texto no está vacío).</summary>
    public static void Subtitulo(string texto, float segundos)
    {
        if (GestorBucle.Instancia != null) GestorBucle.Instancia.MostrarMensaje(texto, segundos);
    }
}
