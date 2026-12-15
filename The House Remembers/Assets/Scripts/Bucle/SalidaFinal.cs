using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Final del juego (fase 4). Va en MarcoPuerta_pasillo, el marco con la puerta de salida que aparece
/// detrás del jugador en el epílogo (con ObjetoDeFase marcado solo en F4).
///
/// Cuando el jugador abre la puerta con E: detrás aparece una luz blanca "celestial", la pantalla se funde
/// a blanco, se muestra la frase final y se vuelve al menú principal enseñando los créditos.
/// </summary>
public class SalidaFinal : MonoBehaviour
{
    [Tooltip("Puerta de salida. Vacío = se busca la PruebaPuerta de los hijos")]
    public PruebaPuerta puerta;

    [Header("Luz celestial detrás de la puerta")]
    public Color colorLuz = new Color(1f, 0.96f, 0.88f);
    public float intensidadLuz = 40f;
    public float alcanceLuz = 35f;

    [Tooltip("Metros detrás de la puerta a los que se pone el fondo blanco")]
    public float distanciaFondo = 2f;
    public Vector2 tamanoFondo = new Vector2(12f, 10f);

    [Tooltip("Opcional. Vacío = se usa Resources/Bucle/FondoCelestial")]
    public Material materialFondo;

    [Header("Secuencia")]
    [Tooltip("Segundos con la puerta abierta y la luz creciendo antes de fundir a blanco")]
    public float segundosAntesDelBlanco = 1.5f;
    public float duracionFundidoBlanco = 2.5f;

    [TextArea] public string fraseFinal = "La salida siempre estuvo al principio";
    public float duracionFrase = 4f;

    [Tooltip("Fuente de la frase. Vacío = Resources/THR/Gotica")]
    public Font fuente;

    [Tooltip("Opcional: sonido o música al abrir la puerta (por ejemplo Resources/THR/Final)")]
    public AudioClip sonidoFinal;

    [Header("Después")]
    public string escenaMenu = "MenuPrincipal";
    public bool mostrarCreditos = true;

    [Tooltip("Borra la fase guardada al terminar el juego (el botón Continuar se desactiva)")]
    public bool borrarCheckpoint = true;

    [Tooltip("Al abrir la puerta (para sonidos o luces extra)")]
    public UnityEvent alAbrirse;

    bool iniciado;
    Vector3 centroPuerta;

    void Start()
    {
        if (puerta == null) puerta = GetComponentInChildren<PruebaPuerta>(true);
        if (puerta == null)
        {
            Debug.LogError("SalidaFinal: no hay ninguna puerta (PruebaPuerta) asignada ni en los hijos.");
            enabled = false;
            return;
        }

        // Centro de la puerta cerrada, para saber dónde poner la luz
        centroPuerta = puerta.transform.position;
        bool primero = true;
        Bounds limites = new Bounds();
        foreach (Renderer r in puerta.GetComponentsInChildren<Renderer>())
        {
            if (primero) { limites = r.bounds; primero = false; }
            else limites.Encapsulate(r.bounds);
        }
        if (!primero) centroPuerta = limites.center;
    }

    void Update()
    {
        if (iniciado || GestorBucle.Instancia == null) return;
        if (GestorBucle.Instancia.FaseActual != GestorBucle.FaseEpilogo) return;

        // La puerta se abre con su propio script (PruebaPuerta); aquí solo se espera a que esté abierta
        if (puerta.EstaAbierta) StartCoroutine(Final());
    }

    IEnumerator Final()
    {
        iniciado = true;

        FirstPersonController jugador = GestorBucle.Instancia.jugador;
        if (jugador != null) jugador.ControlBloqueado = true;

        // Dirección "hacia fuera": desde el jugador hacia la puerta, en horizontal
        Vector3 fuera = jugador != null ? centroPuerta - jugador.transform.position : -transform.forward;
        fuera.y = 0f;
        fuera = fuera.sqrMagnitude > 0.001f ? fuera.normalized : Vector3.forward;

        CrearFondoBlanco(fuera);
        Light luz = CrearLuz(fuera);

        if (AudioRecuerdos.Actual) AudioRecuerdos.Actual.Salida(sonidoFinal);
        else UtilBucle.Reproducir(sonidoFinal);
        alAbrirse?.Invoke();

        // La luz crece mientras la puerta se abre
        for (float t = 0f; t < segundosAntesDelBlanco; t += Time.deltaTime)
        {
            luz.intensity = Mathf.Lerp(0f, intensidadLuz, t / segundosAntesDelBlanco);
            yield return null;
        }
        luz.intensity = intensidadLuz;

        // A partir de aquí sigue PantallaFinal, que sobrevive al cambio de escena
        PantallaFinal.Empezar(new PantallaFinal.Datos
        {
            duracionFundido = duracionFundidoBlanco,
            frase = fraseFinal,
            duracionFrase = duracionFrase,
            fuente = fuente,
            escenaMenu = escenaMenu,
            mostrarCreditos = mostrarCreditos,
            borrarCheckpoint = borrarCheckpoint && !GestorBucle.Instancia.PruebaDeAudio
        });
    }

    void CrearFondoBlanco(Vector3 fuera)
    {
        GameObject fondo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        fondo.name = "Fondo celestial";
        Destroy(fondo.GetComponent<Collider>());

        fondo.transform.position = centroPuerta + fuera * distanciaFondo;
        fondo.transform.rotation = Quaternion.LookRotation(fuera); // el Quad se ve desde detrás de su eje Z
        fondo.transform.localScale = new Vector3(tamanoFondo.x, tamanoFondo.y, 1f);

        Material material = materialFondo != null ? materialFondo : Resources.Load<Material>("Bucle/FondoCelestial");
        Renderer render = fondo.GetComponent<Renderer>();
        if (material != null) render.sharedMaterial = material;
        render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        render.receiveShadows = false;
    }

    Light CrearLuz(Vector3 fuera)
    {
        GameObject objeto = new GameObject("Luz celestial");
        objeto.transform.position = centroPuerta + fuera * 0.8f;

        Light luz = objeto.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = colorLuz;
        luz.range = alcanceLuz;
        luz.intensity = 0f;
        luz.shadows = LightShadows.Soft;
        return luz;
    }
}
