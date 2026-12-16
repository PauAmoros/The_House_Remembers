using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Zona invisible que lanza un evento cuando el jugador entra en ella, solo en las fases que elijas.
/// Sirve para los "eventos desencadenados" de cada recuerdo, por ejemplo:
///  - F1: al cruzar el umbral del salón, la luz cae (enganchar las luces en "Al Entrar").
///  - F2: al entrar en el dormitorio de los padres, la puerta se cierra detrás (campo "Puerta Que Se Cierra").
///  - F3: seguir los golpes de habitación en habitación (encadenar zonas con "Requiere Zona").
/// En la vista Scene se dibuja como una caja azul.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class ZonaEvento : MonoBehaviour
{
    [Header("Cuándo funciona")]
    [Tooltip("Fases en las que la zona está activa")]
    public ObjetoDeFase.Fases activaEnFases = ObjetoDeFase.TodasLasFases;

    [Tooltip("Si está marcado, solo se activa la primera vez que se entra en cada vuelta")]
    public bool unaVezPorVuelta = true;

    [Tooltip("Opcional: otra zona por la que hay que haber pasado antes en esta vuelta (para encadenar zonas)")]
    public ZonaEvento requiereZona;

    [Header("Qué hace")]
    [Tooltip("Opcional: puerta que se cierra al entrar (sin bloquearse). Arrastra el objeto de la puerta; " +
             "su script PruebaPuerta se busca solo, aunque esté en una pieza de dentro")]
    public GameObject puertaQueSeCierra;

    [Tooltip("Si está marcado, la puerta quedará bloqueada tras cerrarse hasta que otro evento llame a DesbloquearPuerta()")]
    public bool bloquearPuertaAlCerrar = true;

    [Tooltip("Objetos que están ocultos en estas fases y aparecen al entrar (juguetes, fotos...)")]
    public GameObject[] mostrarAlEntrar;

    [Tooltip("Para enganchar luces, sonidos, etc.")]
    public UnityEvent alEntrar;

    /// <summary>True si el jugador ya ha entrado en esta zona durante la vuelta actual.</summary>
    public bool Activada { get; private set; }

    bool suscrito;
    PruebaPuerta puerta;

    void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
        gameObject.layer = 2; // Ignore Raycast: la zona no tapa el rayo de la mira
    }

    void Start()
    {
        if (puertaQueSeCierra != null)
        {
            puerta = puertaQueSeCierra.GetComponentInChildren<PruebaPuerta>(true);
            if (puerta == null) Debug.LogWarning("ZonaEvento: '" + puertaQueSeCierra.name + "' no tiene ningún script PruebaPuerta.");
        }

        if (GestorBucle.Instancia != null)
        {
            GestorBucle.Instancia.AlEmpezarFase += Reiniciar;
            suscrito = true;
            Reiniciar(GestorBucle.Instancia.FaseActual);
        }
    }

    void OnDestroy()
    {
        if (suscrito && GestorBucle.Instancia != null) GestorBucle.Instancia.AlEmpezarFase -= Reiniciar;
    }

    bool ActivaAhora => GestorBucle.Instancia != null && ObjetoDeFase.Contiene(activaEnFases, GestorBucle.Instancia.FaseActual);

    void Reiniciar(int fase)
    {
        Activada = false;

        if (puerta != null) puerta.DesbloquearPuerta();

        // En las fases de la zona, los objetos esperan ocultos a que entre el jugador
        bool ocultar = ObjetoDeFase.Contiene(activaEnFases, fase);
        foreach (GameObject objeto in mostrarAlEntrar)
        {
            if (objeto != null) objeto.SetActive(!ocultar);
        }
    }

    void OnTriggerEnter(Collider otro)
    {
        if (otro.GetComponentInParent<FirstPersonController>() == null) return;
        if (!ActivaAhora) return;
        if (unaVezPorVuelta && Activada) return;
        if (requiereZona != null && !requiereZona.Activada) return;

        Activada = true;

        if (puerta != null)
        {
            if (puerta.EstaAbierta) puerta.AlternarEstadoPuerta();
            if (bloquearPuertaAlCerrar) puerta.BloquearPuerta();
        }

        foreach (GameObject objeto in mostrarAlEntrar)
        {
            if (objeto != null) objeto.SetActive(true);
        }

        alEntrar?.Invoke();
    }

    void OnDrawGizmos()
    {
        BoxCollider caja = GetComponent<BoxCollider>();
        if (caja == null) return;

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.2f);
        Gizmos.DrawCube(caja.center, caja.size);
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.9f);
        Gizmos.DrawWireCube(caja.center, caja.size);
    }
}
