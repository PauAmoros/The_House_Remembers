using UnityEngine;

/// <summary>
/// Marca un objeto como "observable": al apuntarle, la mira muestra el icono del ojo,
/// y al pulsar E se abre el visor para leer la nota o ver la foto.
/// Rellena la imagen, el texto o ambos.
/// El objeto (o alguno de sus hijos) necesita un Collider.
/// </summary>
public class Observable : MonoBehaviour
{
    [Tooltip("Texto que aparece bajo la mira al apuntar a este objeto. La tecla se añade sola delante (ej. '[G] Observar')")]
    public string texto = "Observar";

    [Header("Contenido del visor")]
    [Tooltip("Título opcional que aparece arriba (ej. 'Nota de papá')")]
    public string titulo;

    [Tooltip("Imagen de la foto o de la nota. Textura con Read/Write no necesario")]
    public Texture2D imagen;

    [Tooltip("Texto de la nota")]
    [TextArea(4, 15)]
    public string contenido;

    [Tooltip("Si está marcado, en el visor se puede girar la imagen arrastrando con el ratón (para fotos)")]
    public bool sePuedeGirar = false;

    [Header("Inspección 3D")]
    [Tooltip("Si está marcado, el visor muestra el objeto 3D entero delante de la cámara, iluminado, " +
             "y se gira en todas direcciones con el ratón (la imagen y el texto se ignoran)")]
    public bool inspeccion3D = false;

    [Tooltip("Opcional: modelo a mostrar en vez del propio objeto (ej. su prefab). Vacío = se usa este mismo objeto")]
    public GameObject modelo3D;

    [Tooltip("Tamaño del objeto en pantalla (proporción del alto de la pantalla)")]
    [Range(0.2f, 0.9f)]
    public float tamano3D = 0.6f;

    [Header("Estilo del texto")]
    [Tooltip("Si hay imagen, el texto se escribe encima de ella. Si no, va debajo en una hoja aparte")]
    public bool textoSobreImagen = true;

    [Tooltip("Fuente del texto (arrastra un archivo .ttf/.otf). Vacío = fuente por defecto")]
    public Font fuente;

    [Tooltip("Tamaño de letra en píxeles. 0 = automático según el tamaño de la nota")]
    public int tamanoFuente = 0;

    public Color colorTexto = new Color(0.15f, 0.12f, 0.1f, 1f);

    public TextAnchor alineacion = TextAnchor.UpperLeft;

    [Tooltip("Si el texto no cabe, se puede bajar con la rueda del ratón o las flechas (y aparece una flecha ▼). " +
             "Si no está marcado, la letra se reduce hasta que quepa")]
    public bool desplazable = false;

    [Tooltip("Margen interior del texto sobre la imagen (proporción: 0.1 = 10% de cada lado)")]
    [Range(0f, 0.4f)]
    public float margenTexto = 0.1f;
}
