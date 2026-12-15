using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Avisa cuando el jugador abre y cierra en el visor una nota o foto concreta (un Observable).
/// Los puzles lo añaden solos a sus notas y fotos. También se puede poner a mano en cualquier
/// Observable para enganchar sonidos o luces con los eventos del Inspector.
/// </summary>
public class AlObservar : MonoBehaviour
{
    [Tooltip("Al abrir esta nota o foto en el visor")]
    public UnityEvent alAbrir;

    [Tooltip("Al cerrar el visor después de mirarla")]
    public UnityEvent alCerrar;

    /// <summary>Para scripts: se lanza al abrir esta nota o foto.</summary>
    public event Action<AlObservar> AlAbrirse;

    /// <summary>Para scripts: se lanza al cerrar el visor después de mirarla.</summary>
    public event Action<AlObservar> AlCerrarse;

    /// <summary>True mientras esta nota o foto está abierta en el visor.</summary>
    public bool Abierto { get; private set; }

    /// <summary>Lo máximo que se ha girado el objeto (grados, 0 a 180) en la inspección 3D actual.</summary>
    public float GiroMaximo { get; private set; }

    Observable observable;
    bool visorAbiertoAntes;

    void Awake()
    {
        observable = GetComponentInParent<Observable>();
        if (observable == null) Debug.LogWarning("AlObservar: '" + name + "' no tiene ningún componente Observable.");
    }

    void OnDisable()
    {
        Abierto = false;
        visorAbiertoAntes = false;
    }

    // En LateUpdate: la mira abre el visor en su Update, así que aquí ya se sabe si se ha abierto este frame
    void LateUpdate()
    {
        bool visorAbierto = VisorObservable.Abierto;

        if (visorAbierto && !visorAbiertoAntes && EsElQueSeHaAbierto())
        {
            Abierto = true;
            GiroMaximo = 0f;
            alAbrir?.Invoke();
            AlAbrirse?.Invoke(this);
        }

        if (Abierto && visorAbierto)
        {
            GiroMaximo = Mathf.Max(GiroMaximo, GiroActual());
        }

        if (Abierto && !visorAbierto)
        {
            Abierto = false;
            alCerrar?.Invoke();
            AlCerrarse?.Invoke(this);
        }

        visorAbiertoAntes = visorAbierto;
    }

    /// <summary>
    /// El visor no dice qué objeto ha abierto, así que se repite el rayo de la mira:
    /// el primer Observable que atraviesa es el que se ha abierto.
    /// </summary>
    bool EsElQueSeHaAbierto()
    {
        Camera camara = Camera.main;
        if (camara == null || observable == null) return false;

        Ray rayo = camara.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] impactos = Physics.RaycastAll(rayo, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Array.Sort(impactos, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit impacto in impactos)
        {
            Observable tocado = impacto.transform.GetComponentInParent<Observable>();
            if (tocado != null) return tocado == observable;
        }
        return false;
    }

    /// <summary>Ángulo que lleva girado el objeto en la inspección 3D del visor (0 si no es 3D).</summary>
    static float GiroActual()
    {
        Camera camara = Camera.main;
        if (camara == null) return 0f;

        // El visor crea "CamaraInspeccion/PivoteInspeccion" colgando de la cámara principal y gira el pivote al arrastrar
        Transform pivote = camara.transform.Find("CamaraInspeccion/PivoteInspeccion");
        return pivote != null ? Quaternion.Angle(Quaternion.identity, pivote.localRotation) : 0f;
    }
}
