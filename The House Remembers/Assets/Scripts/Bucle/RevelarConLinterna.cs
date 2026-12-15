using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Hace que un objeto (por ejemplo, la nota del padre en la fase 1) esté oculto en la sombra
/// y solo aparezca cuando el jugador lo ilumina con la linterna.
/// Mientras está oculto no se ve ni se puede apuntar (se desactivan sus renderers y colliders).
/// </summary>
public class RevelarConLinterna : MonoBehaviour
{
    [Tooltip("Fases en las que el objeto empieza oculto. En las demás se ve normal")]
    public ObjetoDeFase.Fases ocultoEnFases = ObjetoDeFase.Fases.Radio;

    [Tooltip("Qué parte del cono de la linterna cuenta (1 = el cono entero, 0.5 = solo el centro)")]
    [Range(0.1f, 1f)] public float parteDelCono = 0.8f;

    [Tooltip("Segundos que hay que mantenerlo iluminado para que aparezca")]
    public float tiempoNecesario = 0.3f;

    [Tooltip("Al aparecer (por ejemplo, cambiar la frecuencia de la estática de la radio)")]
    public UnityEvent alRevelarse;

    /// <summary>True mientras el objeto está oculto esperando a la linterna.</summary>
    public bool Oculto { get; private set; }

    Renderer[] renderers;
    Collider[] colliders;
    Vector3 centroLocal;
    float tiempoIluminado;
    Linterna linterna;
    bool suscrito;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        colliders = GetComponentsInChildren<Collider>(true);

        // Centro del objeto, guardado ahora que se ve, para saber a dónde tiene que apuntar la linterna
        Bounds limites = new Bounds(transform.position, Vector3.zero);
        bool primero = true;
        foreach (Renderer r in renderers)
        {
            if (primero) { limites = r.bounds; primero = false; }
            else limites.Encapsulate(r.bounds);
        }
        centroLocal = transform.InverseTransformPoint(limites.center);
    }

    void Start()
    {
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

    void Reiniciar(int fase)
    {
        tiempoIluminado = 0f;
        Ocultar(ObjetoDeFase.Contiene(ocultoEnFases, fase));
    }

    void Update()
    {
        if (!Oculto) return;

        if (Iluminado()) tiempoIluminado += Time.deltaTime;
        else tiempoIluminado = 0f;

        if (tiempoIluminado >= tiempoNecesario)
        {
            Ocultar(false);
            alRevelarse?.Invoke();
        }
    }

    bool Iluminado()
    {
        if (linterna == null) linterna = FindFirstObjectByType<Linterna>();
        if (linterna == null || linterna.luz == null) return false;

        Light luz = linterna.luz;
        if (!luz.enabled) return false;

        Vector3 centro = transform.TransformPoint(centroLocal);
        Vector3 haciaObjeto = centro - luz.transform.position;
        float distancia = haciaObjeto.magnitude;
        if (distancia > luz.range || distancia < 0.01f) return false;

        float angulo = Vector3.Angle(luz.transform.forward, haciaObjeto);
        if (angulo > luz.spotAngle * 0.5f * parteDelCono) return false;

        // Que no haya una pared entre la linterna y el objeto. Se deja un margen al final del rayo
        // para que no cuente el mueble sobre el que está apoyado (los colliders del objeto están desactivados)
        const float margen = 0.4f;
        if (distancia <= margen) return true;
        return !Physics.Raycast(luz.transform.position, haciaObjeto / distancia, distancia - margen,
                                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    void Ocultar(bool ocultar)
    {
        Oculto = ocultar;
        foreach (Renderer r in renderers) if (r != null) r.enabled = !ocultar;
        foreach (Collider c in colliders) if (c != null) c.enabled = !ocultar;
    }
}
