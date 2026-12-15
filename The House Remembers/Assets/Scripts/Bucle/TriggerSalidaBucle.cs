using UnityEngine;

/// <summary>
/// Caja invisible que va justo detrás de la puerta del fondo del pasillo.
/// Cuando el jugador entra en ella, avisa al GestorBucle para que reinicie el bucle.
/// En la vista de escena se dibuja como una caja roja semitransparente.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class TriggerSalidaBucle : MonoBehaviour
{
    void Reset()
    {
        // Al añadir el componente, el BoxCollider se marca como trigger automáticamente
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;

        // Capa "Ignore Raycast": así la caja invisible no tapa el rayo con el que se interactúa (puertas, cajones...)
        gameObject.layer = 2;
    }

    void OnTriggerEnter(Collider other)
    {
        // Solo reacciona al jugador, no a objetos que caigan o a la propia puerta
        if (other.GetComponentInParent<FirstPersonController>() == null) return;

        if (GestorBucle.Instancia == null)
        {
            Debug.LogWarning("TriggerSalidaBucle: el jugador ha cruzado la puerta, pero no hay ningún GestorBucle en la escena.");
            return;
        }

        GestorBucle.Instancia.CruzarPuertaFinal();
    }

    void OnDrawGizmos()
    {
        BoxCollider caja = GetComponent<BoxCollider>();
        if (caja == null) return;

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.25f);
        Gizmos.DrawCube(caja.center, caja.size);
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.9f);
        Gizmos.DrawWireCube(caja.center, caja.size);
    }
}
