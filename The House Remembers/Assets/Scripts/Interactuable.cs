using UnityEngine;

/// <summary>
/// Marca un objeto como "interactuable": al apuntarle, la mira muestra el icono de la mano.
/// Úsalo en objetos que no tienen ya un script de interacción propio (Luces, PruebaPuerta, Cajon...).
/// El objeto (o alguno de sus hijos) necesita un Collider.
/// </summary>
public class Interactuable : MonoBehaviour
{
    [Tooltip("Texto que aparece bajo la mira al apuntar a este objeto")]
    public string texto = "[E] Interactuar";
}
