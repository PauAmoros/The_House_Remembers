using System;
using UnityEngine;
using UnityEngine.Events;


/// Avisa cuando el jugador abre y cierra en el visor una nota o foto concreta (un Observable).
/// Los puzles lo añaden solos a sus notas y fotos. También se puede poner a mano en cualquier
/// Observable para enganchar sonidos o luces con los eventos del Inspector.

public class AlObservar : MonoBehaviour
{
    [Tooltip("Al abrir esta nota o foto en el visor")]
    public UnityEvent alAbrir;

    [Tooltip("Al cerrar el visor después de mirarla")]
    public UnityEvent alCerrar;

    /// Para scripts: se lanza al abrir esta nota o foto.
    public event Action<AlObservar> AlAbrirse;

    /// Para scripts: se lanza al cerrar el visor después de mirarla.
    public event Action<AlObservar> AlCerrarse;

    /// True mientras esta nota o foto está abierta en el visor.
    public bool Abierto { get; private set; }

    /// Lo máximo que se ha girado el objeto (grados, 0 a 180) en la inspección 3D actual.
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

    // La referencia exacta evita confundir una foto con otra detrás del mismo cajón.
    bool EsElQueSeHaAbierto() => observable && VisorObservable.Actual == observable;

    /// Ángulo que lleva girado el objeto en la inspección 3D del visor (0 si no es 3D).
    static float GiroActual()
    {
        Camera camara = Camera.main;
        if (camara == null) return 0f;

        // El visor crea "CamaraInspeccion/PivoteInspeccion" colgando de la cámara principal y gira el pivote al arrastrar
        Transform pivote = camara.transform.Find("CamaraInspeccion/PivoteInspeccion");
        return pivote != null ? Quaternion.Angle(Quaternion.identity, pivote.localRotation) : 0f;
    }
}
