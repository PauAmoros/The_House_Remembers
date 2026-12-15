using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Recuerdo II (fase 2): la madre y la fotografía. Va en un objeto que esté activo durante la fase 2
/// (por ejemplo, el grupo Fase_2), no en una de las fotos, porque las fotos se ocultan.
///
/// Secuencia:
///  1. La puerta del dormitorio de los padres ya se abre (CerraduraPorFase) y se cierra detrás al entrar (ZonaEvento).
///  2. Al leer la nota de la madre, aparecen las fotografías por la casa (cada una que se mira lanza "Al Encontrar Foto").
///  3. Cuando se han mirado todas, aparece la foto final (la del dormitorio): siempre es la última.
///  4. Al girarla en el visor 3D se revela el mensaje de la madre, y al cerrar el visor el recuerdo queda resuelto.
/// </summary>
public class PuzleFotografia : MonoBehaviour
{
    [Tooltip("Fase en la que está este puzle")]
    [Range(1, 3)] public int fase = 2;

    [Header("Requisito")]
    [Tooltip("Nota de la madre. Las fotos aparecen al leerla. Vacío = las fotos están desde el principio de la fase")]
    public Observable notaRequerida;

    [Header("Fotografías")]
    [Tooltip("Todas las fotos que hay que encontrar (se puede incluir también la final). Cada una necesita el componente Observable")]
    public GameObject[] fotosQueAparecen;

    [Tooltip("La foto que hay que girar en el visor 3D para leer el reverso. Siempre es la última")]
    public Observable fotoFinal;

    [Tooltip("Grados que hay que girar la foto final para que se vea el reverso")]
    [Range(60f, 180f)] public float giroNecesario = 120f;

    [Tooltip("Si está marcado, la foto final está oculta hasta haber mirado todas las demás. " +
             "Si no, se ve desde el principio pero solo cuenta cuando ya se han mirado las demás")]
    public bool fotoFinalApareceAlFinal = true;

    [Tooltip("Opcional: texto en pantalla cuando aparece la foto final")]
    public string mensajeFotoFinal = "";

    [Header("Mensaje de la madre")]
    [TextArea] public string mensajeMadre = "\"No tenías que arreglar lo que nos pasaba.\"";
    public float duracionMensaje = 6f;

    [Tooltip("Opcional: voz de la madre (por ejemplo Resources/THR/RecuerdoMadre)")]
    public AudioClip vozMadre;

    [Header("Eventos (para luces y sonidos)")]
    [Tooltip("Al leer la nota de la madre (sollozo...)")]
    public UnityEvent alLeerNota;

    [Tooltip("Cada vez que se mira una de las fotos por primera vez en la vuelta (llanto, sollozo...)")]
    public UnityEvent alEncontrarFoto;

    [Tooltip("Cuando, después de encontrar todas las demás, aparece la foto final")]
    public UnityEvent alAparecerFotoFinal;

    [Tooltip("Al resolver el recuerdo (estabilizar la luz del dormitorio...)")]
    public UnityEvent alResolver;

    /// <summary>True si en esta vuelta ya se ha leído la nota.</summary>
    public bool NotaLeida { get; private set; }

    /// <summary>True si ya se han mirado todas las fotos menos la final.</summary>
    public bool TodasLasDemasVistas
    {
        get
        {
            foreach (AlObservar observador in observadoresFotos)
            {
                if (observador != observadorFinal && !fotosVistas.Contains(observador)) return false;
            }
            return true;
        }
    }

    /// <summary>True si ya se ha girado la foto final y se ha mostrado el mensaje.</summary>
    public bool MensajeRevelado { get; private set; }

    public bool Resuelto { get; private set; }

    AlObservar observadorNota;
    AlObservar observadorFinal;
    readonly List<AlObservar> observadoresFotos = new List<AlObservar>();
    readonly HashSet<AlObservar> fotosVistas = new HashSet<AlObservar>();
    bool fotoFinalVisible;
    bool suscrito;

    bool EnSuFase => GestorBucle.Instancia != null && GestorBucle.Instancia.FaseActual == fase;

    void Start()
    {
        if (notaRequerida != null)
        {
            observadorNota = UtilBucle.Observador(notaRequerida);
            observadorNota.AlCerrarse += AlLeerNota;
        }

        if (fotoFinal != null)
        {
            observadorFinal = UtilBucle.Observador(fotoFinal);
            observadorFinal.AlCerrarse += AlCerrarFotoFinal;
        }
        else
        {
            Debug.LogWarning("PuzleFotografia: falta asignar la Foto Final.");
        }

        foreach (GameObject foto in fotosQueAparecen)
        {
            if (foto == null) continue;
            Observable observable = foto.GetComponentInChildren<Observable>(true);
            if (observable == null)
            {
                Debug.LogWarning("PuzleFotografia: la foto '" + foto.name + "' no tiene componente Observable, así que no se puede encontrar.");
                continue;
            }
            AlObservar observador = UtilBucle.Observador(observable);
            observador.AlAbrirse += AlAbrirFoto;
            observadoresFotos.Add(observador);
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
        if (observadorNota != null) observadorNota.AlCerrarse -= AlLeerNota;
        if (observadorFinal != null) observadorFinal.AlCerrarse -= AlCerrarFotoFinal;
        foreach (AlObservar observador in observadoresFotos)
        {
            if (observador != null) observador.AlAbrirse -= AlAbrirFoto;
        }
    }

    void Reiniciar(int faseActual)
    {
        MensajeRevelado = false;
        Resuelto = false;
        fotosVistas.Clear();

        // Sin nota de requisito, las fotos están desde el principio
        NotaLeida = notaRequerida == null;

        if (faseActual != fase) return;

        MostrarFotos(NotaLeida);
        MostrarFotoFinal(NotaLeida && (!fotoFinalApareceAlFinal || TodasLasDemasVistas));
    }

    /// <summary>Muestra u oculta las fotos de la lista, menos la final (que va aparte).</summary>
    void MostrarFotos(bool mostrar)
    {
        foreach (GameObject foto in fotosQueAparecen)
        {
            if (foto != null && !EsLaFotoFinal(foto)) foto.SetActive(mostrar);
        }
    }

    void MostrarFotoFinal(bool mostrar)
    {
        fotoFinalVisible = mostrar;
        if (fotoFinal != null) fotoFinal.gameObject.SetActive(mostrar);
    }

    bool EsLaFotoFinal(GameObject foto)
    {
        return fotoFinal != null && (fotoFinal.gameObject == foto || fotoFinal.transform.IsChildOf(foto.transform));
    }

    void AlLeerNota(AlObservar nota)
    {
        if (!EnSuFase || NotaLeida) return;

        NotaLeida = true;
        MostrarFotos(true);
        alLeerNota?.Invoke();

        // Si no hay más fotos que la final (o no tiene que esperar), aparece ya
        if (!fotoFinalApareceAlFinal || TodasLasDemasVistas) MostrarFotoFinal(true);
    }

    void AlAbrirFoto(AlObservar foto)
    {
        if (!EnSuFase || !NotaLeida) return;
        if (!fotosVistas.Add(foto)) return;

        if (foto != observadorFinal) alEncontrarFoto?.Invoke();

        // Encontradas todas las demás: aparece la foto final
        if (!fotoFinalVisible && TodasLasDemasVistas)
        {
            MostrarFotoFinal(true);
            UtilBucle.Subtitulo(mensajeFotoFinal, 3f);
            alAparecerFotoFinal?.Invoke();
        }
    }

    void Update()
    {
        if (!EnSuFase || !NotaLeida || MensajeRevelado || observadorFinal == null) return;
        if (!TodasLasDemasVistas) return; // la foto final siempre cuenta la última
        if (!observadorFinal.Abierto || observadorFinal.GiroMaximo < giroNecesario) return;

        // Se ha dado la vuelta a la foto: se lee el reverso
        MensajeRevelado = true;
        if (AudioRecuerdos.Actual) AudioRecuerdos.Actual.Narrar(2);
        else UtilBucle.Reproducir(vozMadre);
        UtilBucle.Subtitulo(mensajeMadre, duracionMensaje);
    }

    void AlCerrarFotoFinal(AlObservar foto)
    {
        // La observación se confirma al cerrar la vista 3D
        if (!EnSuFase || !MensajeRevelado || Resuelto) return;

        Resuelto = true;
        GestorBucle.Instancia.MarcarRecuerdoResuelto();
        alResolver?.Invoke();
    }
}
