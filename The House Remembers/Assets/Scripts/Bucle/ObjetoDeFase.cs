using System;
using UnityEngine;

/// <summary>
/// Hace que un objeto solo aparezca en las fases que elijas y, si quieres, que vuelva a su posición inicial en cada vuelta.
/// Ejemplos: la Pared_Inicial está en las fases 0 a 3 y el marco con la puerta de salida solo en la 4;
/// la radio encendida solo en la fase 1.
/// El GestorBucle encuentra estos objetos solo, aunque empiecen desactivados.
/// </summary>
public class ObjetoDeFase : MonoBehaviour
{
    [Flags]
    public enum Fases
    {
        [InspectorName("F0 · Prólogo")] Prologo = 1 << 0,
        [InspectorName("F1 · Radio")] Radio = 1 << 1,
        [InspectorName("F2 · Fotografía")] Fotografia = 1 << 2,
        [InspectorName("F3 · Peluche")] Peluche = 1 << 3,
        [InspectorName("F4 · Epílogo")] Epilogo = 1 << 4,
    }

    [Tooltip("En qué fases está activo este objeto. En las demás se desactiva.")]
    public Fases activoEnFases = Fases.Prologo | Fases.Radio | Fases.Fotografia | Fases.Peluche | Fases.Epilogo;

    [Tooltip("Si está marcado, en cada vuelta el objeto vuelve a la posición y rotación que tenía al empezar la partida.")]
    public bool restablecerPosicion = true;

    Vector3 posicionInicial;
    Quaternion rotacionInicial;
    bool estadoGuardado;

    /// <summary>Todas las fases marcadas (valor por defecto de los campos de tipo Fases).</summary>
    public const Fases TodasLasFases = Fases.Prologo | Fases.Radio | Fases.Fotografia | Fases.Peluche | Fases.Epilogo;

    /// <summary>True si en 'fases' está marcada la fase indicada (0 a 4).</summary>
    public static bool Contiene(Fases fases, int fase)
    {
        return fase >= 0 && ((int)fases & (1 << fase)) != 0;
    }

    /// <summary>True si el objeto debe estar activo en esa fase.</summary>
    public bool EstaActivoEn(int fase)
    {
        return Contiene(activoEnFases, fase);
    }

    /// <summary>Lo llama el GestorBucle al empezar la partida.</summary>
    public void GuardarEstadoInicial()
    {
        posicionInicial = transform.localPosition;
        rotacionInicial = transform.localRotation;
        estadoGuardado = true;
    }

    /// <summary>Lo llama el GestorBucle al empezar cada vuelta.</summary>
    public void AplicarFase(int fase)
    {
        if (!estadoGuardado) GuardarEstadoInicial();

        if (restablecerPosicion)
        {
            transform.localPosition = posicionInicial;
            transform.localRotation = rotacionInicial;

            Rigidbody cuerpo = GetComponent<Rigidbody>();
            if (cuerpo != null && !cuerpo.isKinematic)
            {
                cuerpo.linearVelocity = Vector3.zero;
                cuerpo.angularVelocity = Vector3.zero;
            }
        }

        bool activo = EstaActivoEn(fase);
        if (gameObject.activeSelf != activo) gameObject.SetActive(activo);
    }
}
