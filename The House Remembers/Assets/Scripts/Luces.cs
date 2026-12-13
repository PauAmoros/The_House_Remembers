using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem; // Requerido para el New Input System

/// <summary>
/// Va en el SWITCH (necesita un Collider). Al mirar el switch y presionar E,
/// prende/apaga las luces asignadas con un efecto de luz vieja que parpadea.
/// </summary>
public class Luces : MonoBehaviour
{
    [Header("Luces que controla este switch")]
    [Tooltip("Arrastra aquí las luces (componente Light) que prende este switch")]
    public Light[] luces;

    [Tooltip("Opcional: renderers de los focos/lámparas para que su material brille (Emission)")]
    public Renderer[] focos;

    [Tooltip("Color de emisión del foco cuando está prendido")]
    [ColorUsage(false, true)]
    public Color colorEmision = new Color(1f, 0.75f, 0.45f) * 2f;

    [Header("Interacción")]
    public float distanciaInteraccion = 3f;
    public bool empiezaPrendida = false;

    [Header("Palanca del switch (opcional)")]
    [Tooltip("La parte del switch que se mueve. Si está vacío no se anima nada")]
    public Transform palanca;
    public float anguloPalanca = 30f;

    [Header("Encendido (arranque con parpadeo)")]
    [Tooltip("Cuántos parpadeos hace al prender antes de quedarse estable")]
    public int parpadeosAlPrender = 6;
    public float duracionMinParpadeo = 0.03f;
    public float duracionMaxParpadeo = 0.18f;

    [Header("Parpadeo constante (luz vieja)")]
    [Tooltip("Variación suave de intensidad (zumbido / luz inestable)")]
    [Range(0f, 0.5f)] public float variacionIntensidad = 0.12f;
    public float velocidadVariacion = 8f;

    [Tooltip("Cada cuánto (segundos) puede ocurrir un apagón corto aleatorio")]
    public Vector2 tiempoEntreFallos = new Vector2(2f, 7f);
    [Tooltip("Cuántos parpadeos tiene cada fallo")]
    public Vector2Int parpadeosPorFallo = new Vector2Int(1, 4);

    [Header("Sonido (opcional)")]
    public AudioSource audioSource;
    public AudioClip sonidoSwitch;
    [Tooltip("Sonido de chispazo/zumbido en cada parpadeo")]
    public AudioClip sonidoParpadeo;

    private bool prendida;
    private bool enFallo;           // true mientras la luz está haciendo un parpadeo fuerte
    private float[] intensidadesOriginales;
    private float semillaRuido;
    private Coroutine rutina;
    private Quaternion rotacionPalancaInicial;

    void Start()
    {
        // Si el switch no tiene collider, se le agrega uno automáticamente (y un poco más grueso para que sea fácil apuntarle)
        if (GetComponentInChildren<Collider>() == null)
        {
            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            box.size += Vector3.one * 0.05f;
        }

        if (luces.Length == 0) Debug.LogWarning($"[Luces] {name}: no tiene luces asignadas en el campo 'Luces'");

        intensidadesOriginales = new float[luces.Length];
        for (int i = 0; i < luces.Length; i++)
            if (luces[i] != null) intensidadesOriginales[i] = luces[i].intensity;

        foreach (Renderer r in focos)
            if (r != null) r.material.EnableKeyword("_EMISSION");

        if (palanca != null) rotacionPalancaInicial = palanca.localRotation;

        semillaRuido = Random.Range(0f, 100f);

        prendida = empiezaPrendida;
        AplicarEstado(prendida, 1f);
        if (prendida) rutina = StartCoroutine(ParpadeoConstante());
    }

    void Update()
    {
        DetectarInteraccionJugador();

        // Variación suave tipo luz vieja (solo cuando está prendida y no está en un fallo)
        if (prendida && !enFallo)
        {
            float ruido = Mathf.PerlinNoise(semillaRuido, Time.time * velocidadVariacion);
            float factor = 1f - variacionIntensidad + ruido * variacionIntensidad;
            SetIntensidad(factor);
        }

        // Animación de la palanca
        if (palanca != null)
        {
            Quaternion objetivo = rotacionPalancaInicial * Quaternion.Euler(prendida ? -anguloPalanca : 0f, 0f, 0f);
            palanca.localRotation = Quaternion.Slerp(palanca.localRotation, objetivo, Time.deltaTime * 15f);
        }
    }

    private void DetectarInteraccionJugador()
    {
        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        // RaycastAll: detecta el switch aunque el collider de la pared lo tape un poco
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit[] hits = Physics.RaycastAll(ray, distanciaInteraccion);
        if (hits.Length == 0) Debug.Log($"[Luces] {name}: E presionada, pero el rayo no tocó nada a menos de {distanciaInteraccion} m");
        foreach (RaycastHit h in hits) Debug.Log($"[Luces] {name}: E presionada, el rayo tocó: {h.transform.name}");
        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
            {
                AlternarLuces();
                return;
            }
        }
    }

    public void AlternarLuces()
    {
        prendida = !prendida;
        if (prendida)
        {
            var sonido = Resources.Load<AudioClip>("THR/Techo");
            foreach (var foco in luces)
            {
                if (!foco || !sonido) continue;
                AudioSource.PlayClipAtPoint(sonido, foco.transform.position, 0.85f);
                break;
            }
        }
        Debug.Log($"[Luces] {name}: luces {(prendida ? "PRENDIDAS" : "APAGADAS")} ({luces.Length} luces asignadas)");

        if (audioSource != null && sonidoSwitch != null)
            audioSource.PlayOneShot(sonidoSwitch);

        if (rutina != null) StopCoroutine(rutina);
        enFallo = false;

        if (prendida)
            rutina = StartCoroutine(SecuenciaEncendido());
        else
            AplicarEstado(false, 0f);
    }

    /// <summary>Al prender: parpadea varias veces como un foco viejo que no quiere arrancar.</summary>
    private IEnumerator SecuenciaEncendido()
    {
        enFallo = true;
        for (int i = 0; i < parpadeosAlPrender; i++)
        {
            bool on = i % 2 == 0;
            AplicarEstado(on, on ? Random.Range(0.3f, 1f) : 0f);
            if (on) SonidoParpadeo();
            yield return new WaitForSeconds(Random.Range(duracionMinParpadeo, duracionMaxParpadeo));
        }
        AplicarEstado(true, 1f);
        enFallo = false;

        rutina = StartCoroutine(ParpadeoConstante());
    }

    /// <summary>Mientras está prendida, cada tanto se "corta" unos instantes.</summary>
    private IEnumerator ParpadeoConstante()
    {
        while (prendida)
        {
            yield return new WaitForSeconds(Random.Range(tiempoEntreFallos.x, tiempoEntreFallos.y));

            enFallo = true;
            int veces = Random.Range(parpadeosPorFallo.x, parpadeosPorFallo.y + 1);
            for (int i = 0; i < veces; i++)
            {
                AplicarEstado(true, Random.Range(0f, 0.25f));   // casi apagada
                yield return new WaitForSeconds(Random.Range(0.03f, 0.12f));
                AplicarEstado(true, Random.Range(0.7f, 1f));    // vuelve
                SonidoParpadeo();
                yield return new WaitForSeconds(Random.Range(0.03f, 0.15f));
            }
            enFallo = false;
        }
    }

    private void AplicarEstado(bool encendida, float factor)
    {
        foreach (Light l in luces)
            if (l != null) l.enabled = encendida;
        SetIntensidad(encendida ? factor : 0f);
    }

    private void SetIntensidad(float factor)
    {
        for (int i = 0; i < luces.Length; i++)
            if (luces[i] != null) luces[i].intensity = intensidadesOriginales[i] * factor;

        foreach (Renderer r in focos)
            if (r != null) r.material.SetColor("_EmissionColor", colorEmision * factor);
    }

    private void SonidoParpadeo()
    {
        if (audioSource != null && sonidoParpadeo != null)
            audioSource.PlayOneShot(sonidoParpadeo, Random.Range(0.3f, 0.8f));
    }
}
