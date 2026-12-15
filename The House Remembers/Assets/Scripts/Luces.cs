using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem; // Requerido para el New Input System

/// <summary>
/// Va en el SWITCH (necesita un Collider). Al mirar el switch y presionar E,
/// prende/apaga las luces asignadas con un efecto de luz vieja que parpadea.
///
/// Se conecta solo al GestorBucle: en cada fase el switch puede comportarse distinto
/// (Normal, Inestable, Rota o Apagada). Se configura en "Estado Por Fase".
/// </summary>
public class Luces : MonoBehaviour
{
    public enum EstadoLuz
    {
        [InspectorName("Normal")] Normal,
        [InspectorName("Inestable (parpadea mucho)")] Inestable,
        [InspectorName("Rota (intenta prender y muere)")] Rota,
        [InspectorName("Apagada (no hay corriente)")] Apagada,
        [InspectorName("Encendida estable (epílogo)")] EncendidaEstable
    }

    [Header("Luces que controla este switch")]
    [Tooltip("Arrastra aquí las luces (componente Light) que prende este switch")]
    public Light[] luces;

    [Tooltip("Opcional: renderers de los focos/lámparas para que su material brille (Emission)")]
    public Renderer[] focos;

    [Tooltip("Si está marcado, usa el color de Emission que ya tiene el material. Si no, usa 'Color Emision'")]
    public bool usarColorDelMaterial = true;

    [Tooltip("Color de emisión del foco cuando está prendido (solo si 'Usar Color Del Material' está desmarcado)")]
    [ColorUsage(false, true)]
    public Color colorEmision = new Color(1f, 0.75f, 0.45f) * 2f;

    [Header("Estado según la fase (GestorBucle)")]
    [Tooltip("Cómo se comporta este switch en cada fase.\n" +
             "Element 0 = F0 Prólogo, 1 = F1 Radio, 2 = F2 Fotografía, 3 = F3 Peluche, 4 = F4 Epílogo")]
    public EstadoLuz[] estadoPorFase =
    {
        EstadoLuz.Normal,           // F0 Prólogo
        EstadoLuz.Normal,           // F1 Radio
        EstadoLuz.Rota,             // F2 Fotografía
        EstadoLuz.Apagada,          // F3 Peluche
        EstadoLuz.EncendidaEstable  // F4 Epílogo
    };

    [Header("Interacción")]
    public float distanciaInteraccion = 3f;
    [Tooltip("Si está marcado, las luces empiezan prendidas en cada vuelta (si el estado de la fase lo permite)")]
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

    [Header("Estado Inestable")]
    [Tooltip("Multiplica el tiempo entre fallos (0.3 = fallos 3 veces más seguidos)")]
    [Range(0.05f, 1f)] public float multiplicadorTiempoInestable = 0.3f;
    [Tooltip("Parpadeos extra en cada fallo")]
    public int parpadeosExtraInestable = 3;

    [Header("Sonido (opcional)")]
    public AudioSource audioSource;
    public AudioClip sonidoSwitch;
    [Tooltip("Sonido de chispazo/zumbido en cada parpadeo")]
    public AudioClip sonidoParpadeo;

    /// <summary>Estado actual del switch (según la fase).</summary>
    public EstadoLuz Estado { get; private set; } = EstadoLuz.Normal;

    /// <summary>True si las luces están prendidas ahora.</summary>
    public bool Prendida => prendida;

    private bool prendida;
    private bool palancaArriba;     // posición de la palanca (puede estar arriba aunque no haya luz)
    private bool enFallo;           // true mientras la luz está haciendo un parpadeo fuerte
    private float[] intensidadesOriginales;
    private float semillaRuido;
    private Coroutine rutina;
    private Quaternion rotacionPalancaInicial;
    private bool suscrito;

    // Materiales de los focos que brillan, con su color de emisión "prendido"
    private readonly List<Material> materialesEmision = new List<Material>();
    private readonly List<Color> coloresEmision = new List<Color>();

    void Start()
    {
        // Si el switch no tiene collider, se le agrega uno automáticamente (y un poco más grueso para que sea fácil apuntarle)
        if (GetComponentInChildren<Collider>() == null)
        {
            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            box.size += Vector3.one * 0.05f;
        }

        // Si hay sonidos pero no hay AudioSource, se busca o se crea uno en el switch
        if (audioSource == null && (sonidoSwitch != null || sonidoParpadeo != null))
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;   // sonido 3D: se oye desde el switch
            audioSource.minDistance = 1f;
            audioSource.maxDistance = 15f;
        }

        if (luces.Length == 0) Debug.LogWarning($"[Luces] {name}: no tiene luces asignadas en el campo 'Luces'");

        intensidadesOriginales = new float[luces.Length];
        for (int i = 0; i < luces.Length; i++)
            if (luces[i] != null) intensidadesOriginales[i] = luces[i].intensity;

        PrepararFocos();

        if (palanca != null) rotacionPalancaInicial = palanca.localRotation;

        semillaRuido = Random.Range(0f, 100f);

        // Conexión con el sistema de fases (si existe en la escena)
        if (GestorBucle.Instancia != null)
        {
            GestorBucle.Instancia.AlEmpezarFase += AplicarFase;
            suscrito = true;
            AplicarFase(GestorBucle.Instancia.FaseActual);
        }
        else
        {
            ReiniciarLuces();
        }
    }

    void OnDestroy()
    {
        if (suscrito && GestorBucle.Instancia != null)
            GestorBucle.Instancia.AlEmpezarFase -= AplicarFase;
    }

    void Update()
    {
        if (!VisorObservable.Abierto && !VisorObservable.CambioEsteFrame && !AudioRecuerdos.Terminando)
            DetectarInteraccionJugador();

        // Variación suave tipo luz vieja (solo cuando está prendida y no está en un fallo; en el epílogo la luz es estable)
        if (prendida && !enFallo && Estado != EstadoLuz.EncendidaEstable)
        {
            float variacion = Estado == EstadoLuz.Inestable ? variacionIntensidad * 2f : variacionIntensidad;
            float ruido = Mathf.PerlinNoise(semillaRuido, Time.time * velocidadVariacion);
            float factor = 1f - variacion + ruido * variacion;
            SetIntensidad(factor);
        }

        // Animación de la palanca
        if (palanca != null)
        {
            Quaternion objetivo = rotacionPalancaInicial * Quaternion.Euler(palancaArriba ? -anguloPalanca : 0f, 0f, 0f);
            palanca.localRotation = Quaternion.Slerp(palanca.localRotation, objetivo, Time.deltaTime * 15f);
        }
    }

    // ------------------------------------------------------------------
    //  Fases
    // ------------------------------------------------------------------

    /// <summary>Lo llama el GestorBucle al empezar cada vuelta (también si se repite la fase).</summary>
    public void AplicarFase(int fase)
    {
        Estado = (estadoPorFase != null && fase >= 0 && fase < estadoPorFase.Length)
            ? estadoPorFase[fase]
            : EstadoLuz.Normal;

        ReiniciarLuces();
    }

    /// <summary>Cambia el estado a mano desde otro script (por ejemplo, un evento de la historia).</summary>
    public void CambiarEstado(EstadoLuz nuevoEstado)
    {
        Estado = nuevoEstado;
        if (Estado == EstadoLuz.Rota || Estado == EstadoLuz.Apagada)
        {
            DetenerRutina();
            AplicarEstado(false, 0f);
            prendida = false;
        }
    }

    /// <summary>
    /// Apagón dramático: las luces parpadean fuerte y se mueren.
    /// Quedan sin corriente hasta la siguiente vuelta. Se puede llamar desde un trigger o evento.
    /// </summary>
    public void ProvocarApagon()
    {
        DetenerRutina();
        Estado = EstadoLuz.Apagada;
        rutina = StartCoroutine(SecuenciaApagon());
    }

    public void EstabilizarRecuerdo()
    {
        Estado = EstadoLuz.EncendidaEstable;
        ReiniciarLuces();
    }

    public void ParpadearRecuerdo()
    {
        DetenerRutina();
        enFallo = false;
        Estado = EstadoLuz.Inestable;
        palancaArriba = prendida = true;
        rutina = StartCoroutine(SecuenciaEncendido());
    }

    private void ReiniciarLuces()
    {
        DetenerRutina();
        enFallo = false;

        bool hayCorriente = Estado == EstadoLuz.Normal || Estado == EstadoLuz.Inestable;

        // En el epílogo todas las luces aparecen prendidas, aunque estuvieran apagadas
        prendida = Estado == EstadoLuz.EncendidaEstable || (empiezaPrendida && hayCorriente);
        palancaArriba = prendida;

        AplicarEstado(prendida, 1f);
        if (prendida && Estado != EstadoLuz.EncendidaEstable) rutina = StartCoroutine(ParpadeoConstante());
    }

    // ------------------------------------------------------------------
    //  Interacción
    // ------------------------------------------------------------------

    private void DetectarInteraccionJugador()
    {
        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        // RaycastAll: detecta el switch aunque el collider de la pared lo tape un poco
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit[] hits = Physics.RaycastAll(ray, distanciaInteraccion);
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
        palancaArriba = !palancaArriba;

        if (audioSource != null && sonidoSwitch != null)
            audioSource.PlayOneShot(sonidoSwitch);

        DetenerRutina();
        enFallo = false;

        switch (Estado)
        {
            case EstadoLuz.Apagada:
                // Suena el clic, pero no pasa nada
                prendida = false;
                AplicarEstado(false, 0f);
                return;

            case EstadoLuz.Rota:
                // Intenta prender, parpadea un poco y se muere
                prendida = false;
                if (palancaArriba) rutina = StartCoroutine(IntentoFallido());
                else AplicarEstado(false, 0f);
                return;

            case EstadoLuz.EncendidaEstable:
                // Epílogo: prende y apaga al instante, sin parpadeos
                prendida = palancaArriba;
                if (prendida) SonidoTecho();
                AplicarEstado(prendida, 1f);
                return;

            default:
                prendida = palancaArriba;
                if (prendida) SonidoTecho();
                if (prendida) rutina = StartCoroutine(SecuenciaEncendido());
                else AplicarEstado(false, 0f);
                return;
        }
    }

    // ------------------------------------------------------------------
    //  Efectos
    // ------------------------------------------------------------------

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
            bool inestable = Estado == EstadoLuz.Inestable;
            float m = inestable ? multiplicadorTiempoInestable : 1f;
            yield return new WaitForSeconds(Random.Range(tiempoEntreFallos.x, tiempoEntreFallos.y) * m);

            enFallo = true;
            int extra = inestable ? parpadeosExtraInestable : 0;
            int veces = Random.Range(parpadeosPorFallo.x, parpadeosPorFallo.y + 1) + extra;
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

    /// <summary>Estado Rota: el foco intenta prender, da unos destellos débiles y se apaga.</summary>
    private IEnumerator IntentoFallido()
    {
        int veces = Random.Range(2, 5);
        for (int i = 0; i < veces; i++)
        {
            AplicarEstado(true, Random.Range(0.15f, 0.6f));
            SonidoParpadeo();
            yield return new WaitForSeconds(Random.Range(0.04f, 0.15f));
            AplicarEstado(false, 0f);
            yield return new WaitForSeconds(Random.Range(0.08f, 0.4f));
        }
        AplicarEstado(false, 0f);
    }

    /// <summary>Apagón: parpadeo violento y muerte de la luz.</summary>
    private IEnumerator SecuenciaApagon()
    {
        enFallo = true;
        for (int i = 0; i < 8; i++)
        {
            AplicarEstado(true, Random.Range(0.5f, 1.3f));
            SonidoParpadeo();
            yield return new WaitForSeconds(Random.Range(0.02f, 0.08f));
            AplicarEstado(false, 0f);
            yield return new WaitForSeconds(Random.Range(0.03f, 0.12f) * (1f + i * 0.4f));
        }
        prendida = false;
        enFallo = false;
        AplicarEstado(false, 0f);
    }

    private void DetenerRutina()
    {
        if (rutina != null) StopCoroutine(rutina);
        rutina = null;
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

        for (int i = 0; i < materialesEmision.Count; i++)
            materialesEmision[i].SetColor("_EmissionColor", coloresEmision[i] * factor);
    }

    /// <summary>
    /// Busca en cada foco los materiales que tienen Emission activada (todos, no solo el primero)
    /// y guarda su color para usarlo como "prendido". Al apagar se ponen en negro.
    /// </summary>
    private void PrepararFocos()
    {
        foreach (Renderer r in focos)
        {
            if (r == null) continue;

            Material[] mats = r.materials; // copias propias de este foco
            int antes = materialesEmision.Count;
            bool alguno = false;
            foreach (Material m in mats)
            {
                if (!m.HasProperty("_EmissionColor") || !m.IsKeywordEnabled("_EMISSION")) continue;
                AgregarMaterialEmision(m);
                alguno = true;
            }

            // Ningún material tenía Emission activada: se activa en el primero
            if (!alguno && mats.Length > 0 && mats[0].HasProperty("_EmissionColor"))
            {
                mats[0].EnableKeyword("_EMISSION");
                AgregarMaterialEmision(mats[0]);
            }

            if (materialesEmision.Count == antes)
                Debug.LogWarning($"[Luces] {name}: el foco '{r.name}' no tiene un material con Emission");
        }
    }

    private void AgregarMaterialEmision(Material m)
    {
        Color c = m.GetColor("_EmissionColor");
        bool sinColor = c.maxColorComponent < 0.01f;
        materialesEmision.Add(m);
        coloresEmision.Add(usarColorDelMaterial && !sinColor ? c : colorEmision);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; // que el brillo responda al instante
    }

    /// <summary>Sonido de la lámpara del techo al encender (Resources/THR/Techo), en la posición del primer foco.</summary>
    private void SonidoTecho()
    {
        var sonido = Resources.Load<AudioClip>("THR/Techo");
        if (sonido == null) return;
        foreach (var foco in luces)
        {
            if (!foco) continue;
            AudioSource.PlayClipAtPoint(sonido, foco.transform.position, 0.85f);
            break;
        }
    }

    private void SonidoParpadeo()
    {
        if (audioSource != null && sonidoParpadeo != null)
            audioSource.PlayOneShot(sonidoParpadeo, Random.Range(0.3f, 0.8f));
        else if (AudioRecuerdos.Actual)
            AudioRecuerdos.Actual.Parpadeo(this);
    }
}
