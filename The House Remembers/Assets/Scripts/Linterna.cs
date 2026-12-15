using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem; // Requerido para el New Input System

/// <summary>
/// Linterna del jugador (sin batería). Se prende/apaga con F.
/// Ponlo en el objeto Jugador. Si no asignas una luz, crea una Spot Light automáticamente.
/// La luz sigue a la cámara con un pequeño retraso (como si la llevaras en la mano)
/// y de vez en cuando parpadea como si fallara el contacto.
/// </summary>
public class Linterna : MonoBehaviour
{
    [Header("Luz")]
    [Tooltip("Opcional: tu propia Spot Light. Si está vacío se crea una automáticamente")]
    public Light luz;
    public float intensidad = 8f;
    public float alcance = 15f;
    [Range(10f, 120f)] public float anguloCono = 50f;
    [Tooltip("Qué tan marcado es el borde del haz. Bajo = borde difuso, alto = círculo de luz bien definido")]
    [Range(0.1f, 0.95f)] public float bordeDefinido = 0.4f;
    public Color color = new Color(1f, 0.93f, 0.8f);
    public bool empiezaPrendida = false;

    [Header("Disponibilidad según la fase (GestorBucle)")]
    [Tooltip("Desde qué fase se puede usar la linterna. 0 = desde el inicio.\n" +
             "0 Prólogo, 1 Radio, 2 Fotografía, 3 Peluche, 4 Epílogo")]
    [Range(0, 4)] public int faseDisponible = 0;
    [Tooltip("Muestra un aviso en pantalla la primera vez que la linterna se puede usar")]
    public bool mostrarAviso = true;
    public string textoAviso = "[F] Linterna";
    public float duracionAviso = 4f;

    [Header("Movimiento (sensación de llevarla en la mano)")]
    [Tooltip("Posición respecto a la cámara (derecha, arriba, adelante)")]
    public Vector3 offset = new Vector3(0.25f, -0.2f, 0.2f);
    [Tooltip("Menor = más retraso al girar la cámara")]
    public float suavizadoRotacion = 12f;

    [Header("Parpadeo ocasional")]
    public bool parpadea = true;
    public Vector2 tiempoEntreFallos = new Vector2(8f, 20f);
    public Vector2Int parpadeosPorFallo = new Vector2Int(2, 5);

    [Header("Sonido (opcional)")]
    public AudioSource audioSource;
    public AudioClip sonidoClick;

    private Transform cam;
    private bool prendida;
    private Coroutine rutinaParpadeo;
    private bool suscrito;
    private bool avisoMostrado;
    private float finAviso;
    private GUIStyle estiloAviso;

    /// <summary>True si en la fase actual se puede usar la linterna.</summary>
    public bool Disponible =>
        GestorBucle.Instancia == null || GestorBucle.Instancia.FaseActual >= faseDisponible;

    void Start()
    {
        Camera camara = GetComponentInChildren<Camera>();
        if (camara == null) camara = Camera.main;
        if (camara == null)
        {
            Debug.LogError("[Linterna] No se encontró ninguna cámara.");
            enabled = false;
            return;
        }
        cam = camara.transform;

        if (luz == null)
        {
            GameObject go = new GameObject("Luz Linterna");
            luz = go.AddComponent<Light>();
            luz.type = LightType.Spot;
            luz.shadows = LightShadows.Soft;
        }

        // La luz no es hija de la cámara para poder seguirla con retraso
        luz.transform.SetParent(null);
        AplicarConfiguracion();
        luz.transform.SetPositionAndRotation(cam.TransformPoint(offset), cam.rotation);

        prendida = empiezaPrendida && Disponible;
        luz.enabled = prendida;
        if (prendida && parpadea) rutinaParpadeo = StartCoroutine(Parpadeo());

        // Conexión con el sistema de fases (si existe en la escena)
        if (GestorBucle.Instancia != null)
        {
            GestorBucle.Instancia.AlEmpezarFase += AlEmpezarFase;
            suscrito = true;
        }
        RevisarAviso();
    }

    /// <summary>Copia los valores del Inspector a la luz.</summary>
    private void AplicarConfiguracion()
    {
        if (luz == null) return;
        luz.range = alcance;
        luz.spotAngle = anguloCono;
        luz.innerSpotAngle = anguloCono * bordeDefinido;
        luz.color = color;
        luz.intensity = intensidad;
    }

    // Permite ajustar la linterna en el Inspector mientras se juega y ver el cambio al instante
    void OnValidate()
    {
        if (Application.isPlaying) AplicarConfiguracion();
    }

    void Update()
    {
        if (!Disponible || AudioRecuerdos.Terminando || VisorObservable.Abierto) return;
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            Alternar();
    }

    /// <summary>En cada vuelta: si en esta fase no está disponible se apaga; si recién se desbloquea, se avisa.</summary>
    private void AlEmpezarFase(int fase)
    {
        if (!Disponible && prendida) Alternar();
        RevisarAviso();
    }

    private void RevisarAviso()
    {
        if (!mostrarAviso || avisoMostrado || !Disponible) return;
        avisoMostrado = true;
        finAviso = Time.time + duracionAviso;
    }

    void OnGUI()
    {
        if (Time.time > finAviso) return;

        if (estiloAviso == null)
        {
            estiloAviso = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };
        }

        // Se desvanece en el último segundo
        float alpha = Mathf.Clamp01(finAviso - Time.time);
        Rect r = new Rect(Screen.width / 2f - 150f, Screen.height * 0.78f, 300f, 30f);

        estiloAviso.normal.textColor = new Color(0f, 0f, 0f, 0.7f * alpha);
        GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), textoAviso, estiloAviso);
        estiloAviso.normal.textColor = new Color(0.85f, 0.83f, 0.8f, alpha);
        GUI.Label(r, textoAviso, estiloAviso);
    }

    void LateUpdate()
    {
        if (cam == null) return;

        // Posición pegada a la cámara, rotación con retraso
        luz.transform.position = cam.TransformPoint(offset);
        luz.transform.rotation = Quaternion.Slerp(luz.transform.rotation, cam.rotation, Time.deltaTime * suavizadoRotacion);
    }

    public void Alternar()
    {
        prendida = !prendida;

        if (audioSource != null && sonidoClick != null)
            audioSource.PlayOneShot(sonidoClick);
        else if (AudioRecuerdos.Actual)
            AudioRecuerdos.Actual.Breve(prendida ? "Linterna" : "LinternaOff", .28f);

        if (rutinaParpadeo != null) StopCoroutine(rutinaParpadeo);
        luz.intensity = intensidad;
        luz.enabled = prendida;

        if (prendida && parpadea) rutinaParpadeo = StartCoroutine(Parpadeo());
    }

    private IEnumerator Parpadeo()
    {
        while (prendida)
        {
            yield return new WaitForSeconds(Random.Range(tiempoEntreFallos.x, tiempoEntreFallos.y));

            int veces = Random.Range(parpadeosPorFallo.x, parpadeosPorFallo.y + 1);
            for (int i = 0; i < veces; i++)
            {
                luz.intensity = intensidad * Random.Range(0f, 0.3f);
                yield return new WaitForSeconds(Random.Range(0.03f, 0.1f));
                luz.intensity = intensidad * Random.Range(0.7f, 1f);
                yield return new WaitForSeconds(Random.Range(0.04f, 0.15f));
            }
            luz.intensity = intensidad;
        }
    }

    void OnDestroy()
    {
        if (suscrito && GestorBucle.Instancia != null)
            GestorBucle.Instancia.AlEmpezarFase -= AlEmpezarFase;

        if (luz != null) Destroy(luz.gameObject);
    }
}
